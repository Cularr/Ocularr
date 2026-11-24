using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentValidation;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MediaFiles.ChapterImport.Specifications;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.RootFolders;

namespace NzbDrone.Core.MediaFiles
{
    public interface IUnsortedFolderScanner
    {
        void ScanAll();
        void ScanRootFolder(string rootFolderPath);
        List<UnsortedItem> GetLeftovers(string rootFolderPath);
        void ImportFiles(Series series, string rootFolderPath, IEnumerable<string> relativeFiles);
    }

    public class UnsortedFolderScanner : IUnsortedFolderScanner
    {
        private static readonly TimeSpan RecentWrite = TimeSpan.FromMinutes(5);

        private readonly IRootFolderService _rootFolderService;
        private readonly IDiskProvider _diskProvider;
        private readonly IDiskScanService _diskScanService;
        private readonly ISeriesIdentificationService _seriesIdentificationService;
        private readonly IUnsortedFilesImportService _unsortedFilesImportService;
        private readonly IRemoteSeriesCandidateService _remoteSeriesCandidateService;
        private readonly IFolderPresampleService _folderPresampleService;
        private readonly IComicPdfReader _comicPdfReader;
        private readonly ISeriesService _seriesService;
        private readonly IAddSeriesService _addSeriesService;
        private readonly IQualityProfileService _qualityProfileService;
        private readonly IConfigService _configService;
        private readonly Logger _logger;

        public UnsortedFolderScanner(IRootFolderService rootFolderService,
                                     IDiskProvider diskProvider,
                                     IDiskScanService diskScanService,
                                     ISeriesIdentificationService seriesIdentificationService,
                                     IUnsortedFilesImportService unsortedFilesImportService,
                                     IRemoteSeriesCandidateService remoteSeriesCandidateService,
                                     IFolderPresampleService folderPresampleService,
                                     IComicPdfReader comicPdfReader,
                                     ISeriesService seriesService,
                                     IAddSeriesService addSeriesService,
                                     IQualityProfileService qualityProfileService,
                                     IConfigService configService,
                                     Logger logger)
        {
            _rootFolderService = rootFolderService;
            _diskProvider = diskProvider;
            _diskScanService = diskScanService;
            _seriesIdentificationService = seriesIdentificationService;
            _unsortedFilesImportService = unsortedFilesImportService;
            _remoteSeriesCandidateService = remoteSeriesCandidateService;
            _folderPresampleService = folderPresampleService;
            _comicPdfReader = comicPdfReader;
            _seriesService = seriesService;
            _addSeriesService = addSeriesService;
            _qualityProfileService = qualityProfileService;
            _configService = configService;
            _logger = logger;
        }

        public void ScanAll()
        {
            foreach (var rootFolder in _rootFolderService.All())
            {
                ScanRoot(rootFolder.Path, rootFolder);
            }
        }

        public void ScanRootFolder(string rootFolderPath)
        {
            ScanRoot(rootFolderPath, null);
        }

        public List<UnsortedItem> GetLeftovers(string rootFolderPath)
        {
            var unsorted = FindUnsortedFolder(rootFolderPath);

            if (unsorted == null)
            {
                return new List<UnsortedItem>();
            }

            var files = _diskScanService.FilterPaths(unsorted, _diskScanService.GetMediaFiles(unsorted)).ToList();

            if (files.Count == 0)
            {
                return new List<UnsortedItem>();
            }

            var groups = _seriesIdentificationService.Identify(files, new IdentificationConfig());

            _folderPresampleService.RememberGroups(unsorted, groups);

            return groups.Select(g => ToItem(rootFolderPath, unsorted, g)).ToList();
        }

        public void ImportFiles(Series series, string rootFolderPath, IEnumerable<string> relativeFiles)
        {
            var paths = new List<string>();

            foreach (var relativeFile in relativeFiles)
            {
                var path = ReservedFolders.ResolveUnsorted(rootFolderPath, relativeFile);

                if (path == null)
                {
                    _logger.Warn("Not importing {0}: it is not inside the unsorted folder of {1}", relativeFile, rootFolderPath);
                    continue;
                }

                paths.Add(path);
            }

            if (paths.Count > 0)
            {
                _unsortedFilesImportService.ProcessFiles(paths, ImportMode.Move, series, null);
            }
        }

        private static UnsortedItem ToItem(string rootFolderPath, string unsorted, LocalSeriesGroup group)
        {
            var paths = group.Files.Select(f => f.Path).OrderBy(p => p, StringComparer.Ordinal).ToList();
            var common = paths.Select(Path.GetDirectoryName).Distinct().Count() == 1 ? Path.GetDirectoryName(paths[0]) : unsorted;
            var name = MostCommon(group.Files.Where(f => f.HasTagSeries).Select(f => f.SeriesTitle)) ??
                       MostCommon(group.Files.Select(f => f.ParsedTitle)) ??
                       MostCommon(group.Files.Select(f => f.FolderTitle)) ??
                       Path.GetFileNameWithoutExtension(paths[0]);

            return new UnsortedItem
            {
                Name = name,
                Path = unsorted,
                RelativePath = rootFolderPath.GetRelativePath(common),
                GroupKey = group.Key,
                Files = paths.Select(rootFolderPath.GetRelativePath).ToList(),
                FileCount = paths.Count,
                Reason = group.Decision == IdentificationDecision.Automatic ? null : group.Reason
            };
        }

        private static string MostCommon(IEnumerable<string> values)
        {
            return values.Where(v => v.IsNotNullOrWhiteSpace()).GroupBy(v => v).OrderByDescending(g => g.Count()).FirstOrDefault()?.Key;
        }

        private void ScanRoot(string rootFolderPath, RootFolder remoteRootFolder)
        {
            try
            {
                var unsorted = FindUnsortedFolder(rootFolderPath);

                if (unsorted != null)
                {
                    Scan(unsorted, remoteRootFolder);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.Warn(ex, "Unable to read unsorted folder in {0}", rootFolderPath);
            }
        }

        private string FindUnsortedFolder(string rootFolderPath)
        {
            if (rootFolderPath.IsNullOrWhiteSpace() || !_diskProvider.FolderExists(rootFolderPath))
            {
                return null;
            }

            return _diskProvider.GetDirectories(rootFolderPath).FirstOrDefault(d => string.Equals(Path.GetFileName(d), ReservedFolders.Unsorted, StringComparison.OrdinalIgnoreCase));
        }

        private void Scan(string unsorted, RootFolder remoteRootFolder)
        {
            var all = _diskScanService.FilterPaths(unsorted, _diskScanService.GetMediaFiles(unsorted)).ToList();
            var files = all.Where(f => !IsRecent(f) && !_diskProvider.IsMediaLocked(f)).ToList();

            if (files.Count == 0)
            {
                return;
            }

            _logger.Debug("Reading {0} items in {1}", files.Count, unsorted);

            using var keptOpen = _comicPdfReader.KeepOpen();

            foreach (var group in _seriesIdentificationService.Identify(files, new IdentificationConfig()))
            {
                if (group.Decision != IdentificationDecision.Automatic && remoteRootFolder != null)
                {
                    IdentifyRemote(unsorted, group, remoteRootFolder);
                    continue;
                }

                if (group.Decision != IdentificationDecision.Automatic)
                {
                    _logger.Debug("Leaving {0} in {1}: {2}", group, unsorted, group.Reason);
                    continue;
                }

                Import(unsorted, group);
            }
        }

        private void IdentifyRemote(string unsorted, LocalSeriesGroup group, RootFolder rootFolder)
        {
            var folder = Path.GetDirectoryName(group.Files[0].Path);
            var folderName = folder.PathEquals(unsorted) ? null : Path.GetFileName(folder);
            var language = Language.All.FirstOrDefault(l => l.Id == _configService.PreferredMetadataLanguage) ?? Language.English;

            _remoteSeriesCandidateService.Identify(group, language, folderName);

            var series = group.Candidate?.Series;

            if (group.Decision != IdentificationDecision.Automatic || series == null || series.SeriesType == SeriesType.Novel)
            {
                _logger.Debug("Leaving {0} in {1}: {2}", group, unsorted, group.Reason);
                return;
            }

            var existing = _seriesService.FindByForeignSeriesId(series.ForeignSeriesId);

            if (existing != null)
            {
                group.Candidate = new CandidateSeries(existing) { MappedWorks = group.Candidate.MappedWorks };
                Import(unsorted, group);
                return;
            }

            if (rootFolder.DefaultQualityProfileId == 0 || !_qualityProfileService.Exists(rootFolder.DefaultQualityProfileId))
            {
                _logger.Debug("Not adding {0} from {1}: root folder has no default quality profile", series, unsorted);
                return;
            }

            series.RootFolderPath = rootFolder.Path;
            series.QualityProfileId = rootFolder.DefaultQualityProfileId;
            series.Monitored = rootFolder.DefaultMonitorOption != MonitorTypes.None;
            series.MonitorNewItems = rootFolder.DefaultNewItemMonitorOption;
            series.Tags = rootFolder.DefaultTags;
            series.Language = language;
            series.AddOptions = new AddSeriesOptions
            {
                SearchForMissingChapters = false,
                SearchForCutoffUnmetChapters = false,
                Monitor = rootFolder.DefaultMonitorOption,
                UnsortedFiles = Eligible(group).Select(rootFolder.Path.GetRelativePath).ToList()
            };

            try
            {
                _logger.Info("Adding {0} found in {1}", series, unsorted);
                _addSeriesService.AddSeries(series);
            }
            catch (ValidationException ex)
            {
                _logger.Warn(ex, "Unable to add {0} found in {1}", series, unsorted);
            }
        }

        private void Import(string unsorted, LocalSeriesGroup group)
        {
            var eligible = Eligible(group).ToList();

            if (eligible.Count > 0)
            {
                _logger.Info("Importing {0} files from {1} into {2}", eligible.Count, unsorted, group.Candidate.Series);
                _unsortedFilesImportService.ProcessFiles(eligible, ImportMode.Move, group.Candidate.Series, new[] { group }.ToEvidence());
            }
        }

        private static IEnumerable<string> Eligible(LocalSeriesGroup group)
        {
            return group.Files.Select(f => f.Path).Where(p => CloseSeriesMatchSpecification.Evaluate(group, p).Accepted);
        }

        private bool IsRecent(string path)
        {
            var written = _diskProvider.FolderExists(path) ? _diskProvider.FolderGetLastWrite(path) : _diskProvider.FileGetLastWrite(path);

            return DateTime.UtcNow - written < RecentWrite;
        }
    }
}
