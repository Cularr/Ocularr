using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MetadataSource;

namespace NzbDrone.Core.RootFolders
{
    public interface IFolderPresampleService
    {
        LocalSeriesGroup Presample(string folder, Language language);
        LocalSeriesGroup PresampleGroup(string unsortedFolder, string groupKey, Language language);
        void RememberGroups(string unsortedFolder, IEnumerable<LocalSeriesGroup> groups);
        List<LocalSeriesGroup> SplitGroup(string unsortedFolder, LocalSeriesGroup group, Language language);
    }

    public class FolderPresampleService : IFolderPresampleService
    {
        private const int MaxSamples = 5;
        private const int MaxEntries = 2000;
        private const int MaxDepth = 4;
        private static readonly TimeSpan GroupLifetime = TimeSpan.FromHours(1);

        private readonly IDiskProvider _diskProvider;
        private readonly IDiskScanService _diskScanService;
        private readonly IEvidenceReader _evidenceReader;
        private readonly IEvidenceConsumerService _evidenceConsumerService;
        private readonly ILibraryIdReader _libraryIdReader;
        private readonly IRemoteSeriesCandidateService _remoteSeriesCandidateService;
        private readonly ICached<List<string>> _groupCache;
        private readonly ICached<List<LocalSeriesGroup>> _splitCache;
        private readonly Logger _logger;

        public FolderPresampleService(IDiskProvider diskProvider,
                                      IDiskScanService diskScanService,
                                      IEvidenceReader evidenceReader,
                                      IEvidenceConsumerService evidenceConsumerService,
                                      ILibraryIdReader libraryIdReader,
                                      IRemoteSeriesCandidateService remoteSeriesCandidateService,
                                      ICacheManager cacheManager,
                                      Logger logger)
        {
            _diskProvider = diskProvider;
            _diskScanService = diskScanService;
            _evidenceReader = evidenceReader;
            _evidenceConsumerService = evidenceConsumerService;
            _libraryIdReader = libraryIdReader;
            _remoteSeriesCandidateService = remoteSeriesCandidateService;
            _groupCache = cacheManager.GetCache<List<string>>(GetType(), "unsortedGroups");
            _splitCache = cacheManager.GetCache<List<LocalSeriesGroup>>(GetType(), "unsortedSplits");
            _logger = logger;
        }

        public LocalSeriesGroup Presample(string folder, Language language)
        {
            var samples = Sample(List(folder));
            var sidecars = _libraryIdReader.ReadSidecars(folder);

            if (samples.Count == 0 && sidecars.Count == 0)
            {
                _logger.Debug("No comic files or IDs in {0}, not presampling", folder);
                return null;
            }

            var read = _evidenceReader.Read(samples);

            read.ForEach(e => e.FolderLinks = e.FolderLinks.Concat(sidecars).Distinct().ToList());

            var evidence = _evidenceConsumerService.Read(read, EvidencePurpose.Browse);
            var group = new LocalSeriesGroup(folder, evidence) { FolderLinks = evidence.Count == 0 ? sidecars : new List<Comic.ExternalLink>() };

            _remoteSeriesCandidateService.Identify(group, language, Path.GetFileName(folder));
            _logger.Debug("Presampled {0} files of {1}: {2} {3}", samples.Count, folder, group.Decision, group.Candidate);

            return group;
        }

        public LocalSeriesGroup PresampleGroup(string unsortedFolder, string groupKey, Language language)
        {
            var members = _groupCache.Find(GroupCacheKey(unsortedFolder, groupKey));

            if (members == null)
            {
                _logger.Debug("Group {0} in {1} is not listed, not presampling", groupKey, unsortedFolder);
                return null;
            }

            var samples = _evidenceConsumerService.Read(_evidenceReader.Read(Sample(members.OrderBy(p => unsortedFolder.GetRelativePath(p), ComicPageComparer.Instance).ToList())), EvidencePurpose.Browse);

            if (samples.Count == 0)
            {
                return null;
            }

            var group = new LocalSeriesGroup(groupKey, samples);

            _remoteSeriesCandidateService.Identify(group, language, FolderName(unsortedFolder, samples));

            return group;
        }

        public List<LocalSeriesGroup> SplitGroup(string unsortedFolder, LocalSeriesGroup group, Language language)
        {
            var key = $"{GroupCacheKey(unsortedFolder, group.Key)}|{language.Id}|{string.Join("|", group.Files.Select(f => f.Path).OrderBy(p => p, StringComparer.Ordinal))}";

            return _splitCache.Get(key, Split, GroupLifetime);

            List<LocalSeriesGroup> Split()
            {
                Action<LocalSeriesGroup> identify = g => _remoteSeriesCandidateService.Identify(g, language, FolderName(unsortedFolder, g.Files));

                identify(group);

                return SeriesGroupSplitter.Split(group, identify);
            }
        }

        public static string FolderName(string unsortedFolder, IEnumerable<LocalWorkEvidence> files)
        {
            var folders = files.Select(f => Path.GetDirectoryName(f.Path)).Distinct().ToList();

            return folders.Count != 1 || folders[0].PathEquals(unsortedFolder) ? null : Path.GetFileName(folders[0]);
        }

        public void RememberGroups(string unsortedFolder, IEnumerable<LocalSeriesGroup> groups)
        {
            foreach (var group in groups)
            {
                _groupCache.Set(GroupCacheKey(unsortedFolder, group.Key), group.Files.Select(f => f.Path).ToList(), GroupLifetime);
            }
        }

        private static string GroupCacheKey(string unsortedFolder, string groupKey)
        {
            return $"{unsortedFolder.GetCleanPath()}|{groupKey}";
        }

        private void Collect(string folder, List<string> files, int depth)
        {
            files.AddRange(_diskScanService.GetMediaFiles(folder, false));

            foreach (var subfolder in _diskProvider.GetDirectories(folder))
            {
                if (files.Count >= MaxEntries || depth >= MaxDepth)
                {
                    return;
                }

                if (ReservedFolders.IsReserved(Path.GetFileName(subfolder)))
                {
                    continue;
                }

                if (_diskProvider.IsComicFolder(subfolder))
                {
                    files.Add(subfolder);
                    continue;
                }

                Collect(subfolder, files, depth + 1);
            }
        }

        private List<string> List(string folder)
        {
            try
            {
                var files = new List<string>();

                Collect(folder, files, 0);

                return _diskScanService.FilterPaths(folder, files.Take(MaxEntries))
                                       .OrderBy(f => folder.GetRelativePath(f), ComicPageComparer.Instance)
                                       .ToList();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.Debug(ex, "Unable to list {0}", folder);
                return new List<string>();
            }
        }

        private static List<T> Sample<T>(List<T> files)
        {
            if (files.Count <= MaxSamples)
            {
                return files;
            }

            return Enumerable.Range(0, MaxSamples)
                             .Select(i => files[(int)((long)i * (files.Count - 1) / (MaxSamples - 1))])
                             .ToList();
        }
    }
}
