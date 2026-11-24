using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles.ChapterImport
{
    public interface IMakeImportDecision
    {
        List<ImportDecision> GetImportDecisions(List<string> mediaFiles, Series series);
        List<ImportDecision> GetImportDecisions(List<string> mediaFiles, Series series, bool filterExistingFiles);
        List<ImportDecision> GetImportDecisions(List<string> mediaFiles, Series series, DownloadClientItem downloadClientItem, ParsedWorkInfo downloadClientItemInfo, ParsedWorkInfo folderInfo, bool sceneSource);
        List<ImportDecision> GetImportDecisions(List<string> mediaFiles, Series series, DownloadClientItem downloadClientItem, ParsedWorkInfo downloadClientItemInfo, ParsedWorkInfo folderInfo, bool sceneSource, bool filterExistingFiles);
        List<ImportDecision> GetImportDecisions(List<string> mediaFiles, Series series, DownloadClientItem downloadClientItem, ParsedWorkInfo downloadClientItemInfo, ParsedWorkInfo folderInfo, bool sceneSource, bool filterExistingFiles, IReadOnlyDictionary<string, LocalWorkEvidence> evidence);
        ImportDecision GetDecision(LocalWork localWork, DownloadClientItem downloadClientItem);
    }

    public class ImportDecisionMaker : IMakeImportDecision
    {
        private readonly IEnumerable<IImportDecisionEngineSpecification> _specifications;
        private readonly IMediaFileService _mediaFileService;
        private readonly IAggregationService _aggregationService;
        private readonly IDiskProvider _diskProvider;
        private readonly IDetectSample _detectSample;
        private readonly ITrackedDownloadService _trackedDownloadService;
        private readonly ILocalWorkCustomFormatCalculationService _formatCalculator;
        private readonly ISplitChapterGroupingService _splitChapterGroupingService;
        private readonly IWorkService _workService;
        private readonly IEvidenceReader _evidenceReader;
        private readonly Logger _logger;

        public ImportDecisionMaker(IEnumerable<IImportDecisionEngineSpecification> specifications,
                                   IMediaFileService mediaFileService,
                                   IAggregationService aggregationService,
                                   IDiskProvider diskProvider,
                                   IDetectSample detectSample,
                                   ITrackedDownloadService trackedDownloadService,
                                   ILocalWorkCustomFormatCalculationService formatCalculator,
                                   ISplitChapterGroupingService splitChapterGroupingService,
                                   IWorkService workService,
                                   IEvidenceReader evidenceReader,
                                   Logger logger)
        {
            _specifications = specifications;
            _mediaFileService = mediaFileService;
            _aggregationService = aggregationService;
            _diskProvider = diskProvider;
            _detectSample = detectSample;
            _trackedDownloadService = trackedDownloadService;
            _formatCalculator = formatCalculator;
            _splitChapterGroupingService = splitChapterGroupingService;
            _workService = workService;
            _evidenceReader = evidenceReader;
            _logger = logger;
        }

        public List<ImportDecision> GetImportDecisions(List<string> mediaFiles, Series series)
        {
            return GetImportDecisions(mediaFiles, series, false);
        }

        public List<ImportDecision> GetImportDecisions(List<string> mediaFiles, Series series, bool filterExistingFiles)
        {
            return GetImportDecisions(mediaFiles, series, null, null, null, false, filterExistingFiles);
        }

        public List<ImportDecision> GetImportDecisions(List<string> mediaFiles, Series series, DownloadClientItem downloadClientItem, ParsedWorkInfo downloadClientItemInfo, ParsedWorkInfo folderInfo, bool sceneSource)
        {
            return GetImportDecisions(mediaFiles, series, downloadClientItem, downloadClientItemInfo, folderInfo, sceneSource, true);
        }

        public List<ImportDecision> GetImportDecisions(List<string> mediaFiles, Series series, DownloadClientItem downloadClientItem, ParsedWorkInfo downloadClientItemInfo, ParsedWorkInfo folderInfo, bool sceneSource, bool filterExistingFiles)
        {
            return GetImportDecisions(mediaFiles, series, downloadClientItem, downloadClientItemInfo, folderInfo, sceneSource, filterExistingFiles, null);
        }

        public List<ImportDecision> GetImportDecisions(List<string> mediaFiles, Series series, DownloadClientItem downloadClientItem, ParsedWorkInfo downloadClientItemInfo, ParsedWorkInfo folderInfo, bool sceneSource, bool filterExistingFiles, IReadOnlyDictionary<string, LocalWorkEvidence> evidence)
        {
            var newFiles = filterExistingFiles ? _mediaFileService.FilterExistingFiles(mediaFiles.ToList(), series) : mediaFiles.ToList();

            _logger.Debug("Analyzing {0}/{1} files.", newFiles.Count, mediaFiles.Count);

            // If not importing from a scene source (series folder for example), then assume all files are not samples
            // to avoid using media info on every file needlessly (especially if Analyse Media Files is disabled).
            var nonSampleMediaFileCount = sceneSource ? GetNonSampleMediaFileCount(newFiles, series, downloadClientItemInfo, folderInfo) : mediaFiles.Count;

            var decisions = new List<ImportDecision>();
            var seriesWorks = newFiles.Any() ? _workService.GetSeriesWorks(series.Id) : null;

            foreach (var file in newFiles)
            {
                var localWork = new LocalWork
                {
                    Series = series,
                    SeriesWorks = seriesWorks,
                    DownloadClientChapterInfo = downloadClientItemInfo,
                    DownloadItem = downloadClientItem,
                    FolderChapterInfo = folderInfo,
                    Path = file,
                    SceneSource = sceneSource,
                    ExistingFile = series.Path.IsParentPath(file),
                    OtherMediaFiles = nonSampleMediaFileCount > 1,
                    Evidence = evidence != null && evidence.TryGetValue(file, out var fileEvidence) && _evidenceReader.IsCurrent(fileEvidence) ? fileEvidence : null
                };

                decisions.AddIfNotNull(GetDecision(localWork, downloadClientItem, nonSampleMediaFileCount > 1));
            }

            return _splitChapterGroupingService.AllowCompleteSets(decisions);
        }

        public ImportDecision GetDecision(LocalWork localWork, DownloadClientItem downloadClientItem)
        {
            var reasons = _specifications.Select(c => EvaluateSpec(c, localWork, downloadClientItem))
                                         .Where(c => c != null);

            return new ImportDecision(localWork, reasons.ToArray());
        }

        private static ImportDecision RejectPasswordProtected(LocalWork localWork)
        {
            return new ImportDecision(localWork, new ImportRejection(ImportRejectionReason.PasswordProtected, "File is password protected"));
        }

        private ImportDecision GetDecision(LocalWork localWork, DownloadClientItem downloadClientItem, bool otherFiles)
        {
            ImportDecision decision = null;

            try
            {
                var fileChapterInfo = _diskProvider.ParsePath(localWork.Path);

                if (fileChapterInfo == null && localWork.DownloadClientChapterInfo == null && localWork.FolderChapterInfo == null && localWork.Series.SeriesType == SeriesType.OneShot)
                {
                    fileChapterInfo = Parser.Parser.ParseVolumeTitle(Path.GetFileName(localWork.Path));
                }

                localWork.FileChapterInfo = fileChapterInfo;
                localWork.Size = _diskProvider.GetMediaSize(localWork.Path);
                localWork.ReleaseType = localWork.DownloadClientChapterInfo?.ReleaseType ??
                                           localWork.FolderChapterInfo?.ReleaseType ??
                                           localWork.FileChapterInfo?.ReleaseType ??
                                           ReleaseType.Unknown;

                _aggregationService.Augment(localWork, downloadClientItem);

                if (localWork.Works.Empty())
                {
                    if (localWork.MediaInfo?.IsEncrypted == true)
                    {
                        decision = RejectPasswordProtected(localWork);
                    }
                    else if (IsPartialVolume(localWork))
                    {
                        decision = new ImportDecision(localWork, new ImportRejection(ImportRejectionReason.PartialVolume, "Partial volume packs are not supported"));
                    }
                    else if (IsVolumeExtra(localWork))
                    {
                        decision = new ImportDecision(localWork, new ImportRejection(ImportRejectionReason.VolumeExtra, "Extras are not supported"));
                    }
                    else
                    {
                        decision = new ImportDecision(localWork, new ImportRejection(ImportRejectionReason.InvalidVolumeOrChapter, "Invalid volume or chapter"));
                    }
                }
                else
                {
                    if (downloadClientItem?.DownloadId.IsNotNullOrWhiteSpace() == true)
                    {
                        var trackedDownload = _trackedDownloadService.Find(downloadClientItem.DownloadId);

                        if (trackedDownload?.RemoteWork?.Release?.IndexerFlags != null)
                        {
                            localWork.IndexerFlags = trackedDownload.RemoteWork.Release.IndexerFlags;
                        }
                    }

                    _formatCalculator.UpdateChapterCustomFormats(localWork);

                    decision = GetDecision(localWork, downloadClientItem);
                }
            }
            catch (AugmentingFailedException)
            {
                decision = localWork.MediaInfo?.IsEncrypted == true
                    ? RejectPasswordProtected(localWork)
                    : new ImportDecision(localWork, new ImportRejection(ImportRejectionReason.UnableToParse, "Unable to parse file"));
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Couldn't import file. {0}", localWork.Path);

                decision = new ImportDecision(localWork, new ImportRejection(ImportRejectionReason.Error, "Unexpected error processing file"));
            }

            if (decision == null)
            {
                _logger.Error("Unable to make a decision on {0}", localWork.Path);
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

        private ImportRejection EvaluateSpec(IImportDecisionEngineSpecification spec, LocalWork localWork, DownloadClientItem downloadClientItem)
        {
            try
            {
                var result = spec.IsSatisfiedBy(localWork, downloadClientItem);

                if (!result.Accepted)
                {
                    return new ImportRejection(result.Reason, result.Message);
                }
            }
            catch (Exception e)
            {
                // e.Data.Add("report", remoteWork.Report.ToJson());
                // e.Data.Add("parsed", remoteWork.ParsedWorkInfo.ToJson());
                _logger.Error(e, "Couldn't evaluate decision on {0}", localWork.Path);
                return new ImportRejection(ImportRejectionReason.DecisionError, $"{spec.GetType().Name}: {e.Message}");
            }

            return null;
        }

        private int GetNonSampleMediaFileCount(List<string> mediaFiles, Series series, ParsedWorkInfo downloadClientItemInfo, ParsedWorkInfo folderInfo)
        {
            var isPossibleSpecialChapter = downloadClientItemInfo is { IsPossibleSpecialChapter: true } or { NumberedSpecial: true };

            // If we might already have a special, don't try to get it from the folder info.
            isPossibleSpecialChapter = isPossibleSpecialChapter || folderInfo is { IsPossibleSpecialChapter: true } or { NumberedSpecial: true };

            return mediaFiles.Count(file =>
            {
                var sample = _detectSample.IsSample(series, file, isPossibleSpecialChapter || (Parser.Parser.ParsePath(file)?.NumberedSpecial ?? false));

                if (sample == DetectSampleResult.Sample)
                {
                    return false;
                }

                return true;
            });
        }

        private bool IsPartialVolume(LocalWork localWork)
        {
            var downloadClientChapterInfo = localWork.DownloadClientChapterInfo;
            var folderChapterInfo = localWork.FolderChapterInfo;
            var fileChapterInfo = localWork.FileChapterInfo;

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

        private bool IsVolumeExtra(LocalWork localWork)
        {
            var downloadClientChapterInfo = localWork.DownloadClientChapterInfo;
            var folderChapterInfo = localWork.FolderChapterInfo;
            var fileChapterInfo = localWork.FileChapterInfo;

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
