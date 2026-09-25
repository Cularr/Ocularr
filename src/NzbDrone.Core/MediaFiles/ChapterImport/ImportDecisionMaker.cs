using System;
using System.Collections.Generic;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles.ChapterImport
{
    public interface IMakeImportDecision
    {
        List<ImportDecision> GetImportDecisions(List<string> videoFiles, Series series);
        List<ImportDecision> GetImportDecisions(List<string> videoFiles, Series series, bool filterExistingFiles);
        List<ImportDecision> GetImportDecisions(List<string> videoFiles, Series series, DownloadClientItem downloadClientItem, ParsedChapterInfo downloadClientItemInfo, ParsedChapterInfo folderInfo, bool sceneSource);
        List<ImportDecision> GetImportDecisions(List<string> videoFiles, Series series, DownloadClientItem downloadClientItem, ParsedChapterInfo downloadClientItemInfo, ParsedChapterInfo folderInfo, bool sceneSource, bool filterExistingFiles);
        ImportDecision GetDecision(LocalChapter localChapter, DownloadClientItem downloadClientItem);
    }

    public class ImportDecisionMaker : IMakeImportDecision
    {
        private readonly IEnumerable<IImportDecisionEngineSpecification> _specifications;
        private readonly IMediaFileService _mediaFileService;
        private readonly IAggregationService _aggregationService;
        private readonly IDiskProvider _diskProvider;
        private readonly IDetectSample _detectSample;
        private readonly ITrackedDownloadService _trackedDownloadService;
        private readonly ILocalChapterCustomFormatCalculationService _formatCalculator;
        private readonly Logger _logger;

        public ImportDecisionMaker(IEnumerable<IImportDecisionEngineSpecification> specifications,
                                   IMediaFileService mediaFileService,
                                   IAggregationService aggregationService,
                                   IDiskProvider diskProvider,
                                   IDetectSample detectSample,
                                   ITrackedDownloadService trackedDownloadService,
                                   ILocalChapterCustomFormatCalculationService formatCalculator,
                                   Logger logger)
        {
            _specifications = specifications;
            _mediaFileService = mediaFileService;
            _aggregationService = aggregationService;
            _diskProvider = diskProvider;
            _detectSample = detectSample;
            _trackedDownloadService = trackedDownloadService;
            _formatCalculator = formatCalculator;
            _logger = logger;
        }

        public List<ImportDecision> GetImportDecisions(List<string> videoFiles, Series series)
        {
            return GetImportDecisions(videoFiles, series, false);
        }

        public List<ImportDecision> GetImportDecisions(List<string> videoFiles, Series series, bool filterExistingFiles)
        {
            return GetImportDecisions(videoFiles, series, null, null, null, false, filterExistingFiles);
        }

        public List<ImportDecision> GetImportDecisions(List<string> videoFiles, Series series, DownloadClientItem downloadClientItem, ParsedChapterInfo downloadClientItemInfo, ParsedChapterInfo folderInfo, bool sceneSource)
        {
            return GetImportDecisions(videoFiles, series, downloadClientItem, downloadClientItemInfo, folderInfo, sceneSource, true);
        }

        public List<ImportDecision> GetImportDecisions(List<string> videoFiles, Series series, DownloadClientItem downloadClientItem, ParsedChapterInfo downloadClientItemInfo, ParsedChapterInfo folderInfo, bool sceneSource, bool filterExistingFiles)
        {
            var newFiles = filterExistingFiles ? _mediaFileService.FilterExistingFiles(videoFiles.ToList(), series) : videoFiles.ToList();

            _logger.Debug("Analyzing {0}/{1} files.", newFiles.Count, videoFiles.Count);

            // If not importing from a scene source (series folder for example), then assume all files are not samples
            // to avoid using media info on every file needlessly (especially if Analyse Media Files is disabled).
            var nonSampleVideoFileCount = sceneSource ? GetNonSampleVideoFileCount(newFiles, series, downloadClientItemInfo, folderInfo) : videoFiles.Count;

            var decisions = new List<ImportDecision>();

            foreach (var file in newFiles)
            {
                var localChapter = new LocalChapter
                {
                    Series = series,
                    DownloadClientChapterInfo = downloadClientItemInfo,
                    DownloadItem = downloadClientItem,
                    FolderChapterInfo = folderInfo,
                    Path = file,
                    SceneSource = sceneSource,
                    ExistingFile = series.Path.IsParentPath(file),
                    OtherVideoFiles = nonSampleVideoFileCount > 1
                };

                decisions.AddIfNotNull(GetDecision(localChapter, downloadClientItem, nonSampleVideoFileCount > 1));
            }

            return decisions;
        }

        public ImportDecision GetDecision(LocalChapter localChapter, DownloadClientItem downloadClientItem)
        {
            var reasons = _specifications.Select(c => EvaluateSpec(c, localChapter, downloadClientItem))
                                         .Where(c => c != null);

            return new ImportDecision(localChapter, reasons.ToArray());
        }

        private ImportDecision GetDecision(LocalChapter localChapter, DownloadClientItem downloadClientItem, bool otherFiles)
        {
            ImportDecision decision = null;

            try
            {
                var fileChapterInfo = Parser.Parser.ParsePath(localChapter.Path);

                localChapter.FileChapterInfo = fileChapterInfo;
                localChapter.Size = _diskProvider.GetFileSize(localChapter.Path);
                localChapter.ReleaseType = localChapter.DownloadClientChapterInfo?.ReleaseType ??
                                           localChapter.FolderChapterInfo?.ReleaseType ??
                                           localChapter.FileChapterInfo?.ReleaseType ??
                                           ReleaseType.Unknown;

                _aggregationService.Augment(localChapter, downloadClientItem);

                if (localChapter.Chapters.Empty())
                {
                    if (IsPartialVolume(localChapter))
                    {
                        decision = new ImportDecision(localChapter, new ImportRejection(ImportRejectionReason.PartialVolume, "Partial volume packs are not supported"));
                    }
                    else if (IsVolumeExtra(localChapter))
                    {
                        decision = new ImportDecision(localChapter, new ImportRejection(ImportRejectionReason.VolumeExtra, "Extras are not supported"));
                    }
                    else
                    {
                        decision = new ImportDecision(localChapter, new ImportRejection(ImportRejectionReason.InvalidVolumeOrChapter, "Invalid volume or chapter"));
                    }
                }
                else
                {
                    if (downloadClientItem?.DownloadId.IsNotNullOrWhiteSpace() == true)
                    {
                        var trackedDownload = _trackedDownloadService.Find(downloadClientItem.DownloadId);

                        if (trackedDownload?.RemoteChapter?.Release?.IndexerFlags != null)
                        {
                            localChapter.IndexerFlags = trackedDownload.RemoteChapter.Release.IndexerFlags;
                        }
                    }

                    _formatCalculator.UpdateChapterCustomFormats(localChapter);

                    decision = GetDecision(localChapter, downloadClientItem);
                }
            }
            catch (AugmentingFailedException)
            {
                decision = new ImportDecision(localChapter, new ImportRejection(ImportRejectionReason.UnableToParse, "Unable to parse file"));
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Couldn't import file. {0}", localChapter.Path);

                decision = new ImportDecision(localChapter, new ImportRejection(ImportRejectionReason.Error, "Unexpected error processing file"));
            }

            if (decision == null)
            {
                _logger.Error("Unable to make a decision on {0}", localChapter.Path);
            }
            else if (decision.Rejections.Any())
            {
                _logger.Debug("File rejected for the following reasons: {0}", string.Join(", ", decision.Rejections));
            }
            else
            {
                _logger.Debug("File accepted");
            }

            return decision;
        }

        private ImportRejection EvaluateSpec(IImportDecisionEngineSpecification spec, LocalChapter localChapter, DownloadClientItem downloadClientItem)
        {
            try
            {
                var result = spec.IsSatisfiedBy(localChapter, downloadClientItem);

                if (!result.Accepted)
                {
                    return new ImportRejection(result.Reason, result.Message);
                }
            }
            catch (Exception e)
            {
                // e.Data.Add("report", remoteChapter.Report.ToJson());
                // e.Data.Add("parsed", remoteChapter.ParsedChapterInfo.ToJson());
                _logger.Error(e, "Couldn't evaluate decision on {0}", localChapter.Path);
                return new ImportRejection(ImportRejectionReason.DecisionError, $"{spec.GetType().Name}: {e.Message}");
            }

            return null;
        }

        private int GetNonSampleVideoFileCount(List<string> videoFiles, Series series, ParsedChapterInfo downloadClientItemInfo, ParsedChapterInfo folderInfo)
        {
            var isPossibleSpecialChapter = downloadClientItemInfo?.IsPossibleSpecialChapter ?? false;

            // If we might already have a special, don't try to get it from the folder info.
            isPossibleSpecialChapter = isPossibleSpecialChapter || (folderInfo?.IsPossibleSpecialChapter ?? false);

            return videoFiles.Count(file =>
            {
                var sample = _detectSample.IsSample(series, file, isPossibleSpecialChapter);

                if (sample == DetectSampleResult.Sample)
                {
                    return false;
                }

                return true;
            });
        }

        private bool IsPartialVolume(LocalChapter localChapter)
        {
            var downloadClientChapterInfo = localChapter.DownloadClientChapterInfo;
            var folderChapterInfo = localChapter.FolderChapterInfo;
            var fileChapterInfo = localChapter.FileChapterInfo;

            if (downloadClientChapterInfo != null && downloadClientChapterInfo.IsPartialVolume)
            {
                return true;
            }

            if (folderChapterInfo != null && folderChapterInfo.IsPartialVolume)
            {
                return true;
            }

            if (fileChapterInfo != null && fileChapterInfo.IsPartialVolume)
            {
                return true;
            }

            return false;
        }

        private bool IsVolumeExtra(LocalChapter localChapter)
        {
            var downloadClientChapterInfo = localChapter.DownloadClientChapterInfo;
            var folderChapterInfo = localChapter.FolderChapterInfo;
            var fileChapterInfo = localChapter.FileChapterInfo;

            if (downloadClientChapterInfo != null && downloadClientChapterInfo.IsVolumeExtra)
            {
                return true;
            }

            if (folderChapterInfo != null && folderChapterInfo.IsVolumeExtra)
            {
                return true;
            }

            if (fileChapterInfo != null && fileChapterInfo.IsVolumeExtra)
            {
                return true;
            }

            return false;
        }
    }
}
