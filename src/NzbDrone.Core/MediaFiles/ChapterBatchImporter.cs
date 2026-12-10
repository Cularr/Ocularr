using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MediaFiles.ChapterImport.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.RootFolders;

namespace NzbDrone.Core.MediaFiles
{
    public interface IChapterBatchImporter
    {
        List<ImportResult> Import(IEnumerable<ChapterImportBatch> batches, ImportMode importMode, Series series, DownloadClientItem downloadClientItem, LocalSeriesGroup match, IReadOnlyDictionary<string, LocalWorkEvidence> evidence);
    }

    public class ChapterBatchImporter : IChapterBatchImporter
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IDiskScanService _diskScanService;
        private readonly IMakeImportDecision _importDecisionMaker;
        private readonly IImportApprovedChapters _importApprovedChapters;
        private readonly IArchivePackExtractor _archivePackExtractor;
        private readonly IUnsortedUpgradeSpecification _unsortedUpgradeSpecification;
        private readonly ISeriesIdentificationService _seriesIdentificationService;
        private readonly ISplitChapterGroupingService _splitChapterGroupingService;
        private readonly IImportSeriesMatchService _importSeriesMatchService;
        private readonly IDownloadTitleParser _downloadTitleParser;
        private readonly Logger _logger;

        public ChapterBatchImporter(IDiskProvider diskProvider,
                                    IDiskScanService diskScanService,
                                    IMakeImportDecision importDecisionMaker,
                                    IImportApprovedChapters importApprovedChapters,
                                    IArchivePackExtractor archivePackExtractor,
                                    IUnsortedUpgradeSpecification unsortedUpgradeSpecification,
                                    ISeriesIdentificationService seriesIdentificationService,
                                    ISplitChapterGroupingService splitChapterGroupingService,
                                    IImportSeriesMatchService importSeriesMatchService,
                                    IDownloadTitleParser downloadTitleParser,
                                    Logger logger)
        {
            _diskProvider = diskProvider;
            _diskScanService = diskScanService;
            _importDecisionMaker = importDecisionMaker;
            _importApprovedChapters = importApprovedChapters;
            _archivePackExtractor = archivePackExtractor;
            _unsortedUpgradeSpecification = unsortedUpgradeSpecification;
            _seriesIdentificationService = seriesIdentificationService;
            _splitChapterGroupingService = splitChapterGroupingService;
            _importSeriesMatchService = importSeriesMatchService;
            _downloadTitleParser = downloadTitleParser;
            _logger = logger;
        }

        public List<ImportResult> Import(IEnumerable<ChapterImportBatch> batches, ImportMode importMode, Series series, DownloadClientItem downloadClientItem, LocalSeriesGroup match, IReadOnlyDictionary<string, LocalWorkEvidence> evidence)
        {
            var downloadClientItemInfo = _downloadTitleParser.ParseTitle(downloadClientItem);
            var extractions = new List<ArchivePackExtraction>();

            try
            {
                var decisions = new List<ImportDecision>();

                foreach (var (folderInfo, files) in batches)
                {
                    var unpacked = UnpackPacks(files, extractions);
                    var memberGroups = IdentifyPackMembers(unpacked.Except(files).ToList(), match != null || evidence != null, files.Any(f => ReservedFolders.IsInside(f, ReservedFolders.Unsorted)) ? EvidencePurpose.ExistingFile : EvidencePurpose.NewDownload);
                    var packMatch = match == null || memberGroups.Count == 0 ? null : _seriesIdentificationService.MatchNamedSeries(memberGroups, series);
                    var batchEvidence = memberGroups.ToEvidence(evidence);
                    var batch = ApplySeriesMatch(_importDecisionMaker.GetImportDecisions(unpacked, series, downloadClientItem, downloadClientItemInfo, folderInfo, true, true, batchEvidence) ?? [], match, packMatch);

                    decisions.AddRange(files.Any(f => ReservedFolders.IsInside(f, ReservedFolders.Unsorted))
                        ? batch.Select(d => d.LocalWork == null ? d : d.WithRejection(_unsortedUpgradeSpecification.IsSatisfiedBy(d.LocalWork)))
                        : batch);
                }

                var importResults = _importApprovedChapters.Import(_splitChapterGroupingService.AllowCompleteSets(decisions), true, downloadClientItem, importMode);
                DeleteImportedPacks(extractions, importResults, importMode, downloadClientItem);
                importResults.AddRange(extractions.Where(e => !e.Success).Select(UnpackFailedResult));

                return importResults;
            }
            finally
            {
                extractions.ForEach(_archivePackExtractor.Cleanup);
            }
        }

        private List<ImportDecision> ApplySeriesMatch(List<ImportDecision> decisions, LocalSeriesGroup match, LocalSeriesGroup packMatch)
        {
            if (match == null)
            {
                return decisions;
            }

            return decisions.Select(d => _importSeriesMatchService.Apply(new List<ImportDecision> { d }, packMatch != null && packMatch.Files.Any(f => f.Path == d.LocalWork?.Path) ? packMatch : match)[0]).ToList();
        }

        private List<LocalSeriesGroup> IdentifyPackMembers(List<string> members, bool identified, EvidencePurpose purpose)
        {
            if (!identified || members.Count == 0)
            {
                return new List<LocalSeriesGroup>();
            }

            return _seriesIdentificationService.Identify(members, new IdentificationConfig { ForImport = true, Purpose = purpose });
        }

        private List<string> UnpackPacks(IEnumerable<string> mediaFiles, List<ArchivePackExtraction> extractions)
        {
            var files = new List<string>();

            foreach (var mediaFile in mediaFiles)
            {
                if (!_archivePackExtractor.IsPack(mediaFile))
                {
                    files.Add(mediaFile);
                    continue;
                }

                _logger.Debug("Unpacking archive pack {0}", mediaFile);

                var extraction = _archivePackExtractor.Extract(mediaFile);
                extraction.Files = _diskScanService.FilterPaths(extraction.StagingFolder, extraction.Files).ToList();
                extractions.Add(extraction);
                files.AddRange(extraction.Files);
            }

            return files;
        }

        private void DeleteImportedPacks(List<ArchivePackExtraction> extractions, List<ImportResult> importResults, ImportMode importMode, DownloadClientItem downloadClientItem)
        {
            var move = importMode == ImportMode.Move || (importMode == ImportMode.Auto && (downloadClientItem == null || downloadClientItem.CanMoveFiles));

            if (!move)
            {
                return;
            }

            var imported = importResults.Where(r => r.Result == ImportResultType.Imported)
                                        .Select(r => r.ImportDecision.LocalWork.Path)
                                        .ToHashSet();

            foreach (var extraction in extractions.Where(e => e.Success && e.Files.Any() && e.Files.All(imported.Contains)))
            {
                try
                {
                    _diskProvider.DeleteFile(extraction.PackPath);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    _logger.Warn(ex, "Unable to delete imported pack {0}", extraction.PackPath);
                }
            }
        }

        public static ImportResult UnpackFailedResult(ArchivePackExtraction extraction)
        {
            return new ImportResult(new ImportDecision(new LocalWork { Path = extraction.PackPath }, new ImportRejection(extraction.Encrypted ? ImportRejectionReason.PasswordProtected : ImportRejectionReason.UnpackFailed, extraction.Error)), extraction.Error);
        }
    }
}
