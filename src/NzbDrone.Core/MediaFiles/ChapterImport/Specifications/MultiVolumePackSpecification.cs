using System.IO;
using System.Linq;
using NLog;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Specifications
{
    public class MultiVolumePackSpecification : IImportDecisionEngineSpecification
    {
        private const int MaxFolderDepth = 3;

        private readonly IWorkService _workService;
        private readonly Logger _logger;

        public MultiVolumePackSpecification(IWorkService workService, Logger logger)
        {
            _workService = workService;
            _logger = logger;
        }

        public ImportSpecDecision IsSatisfiedBy(LocalWork localWork, DownloadClientItem downloadClientItem)
        {
            if (localWork.ExistingFile)
            {
                return ImportSpecDecision.Accept();
            }

            var isMultiVolumePack = (localWork.DownloadClientChapterInfo?.IsMultiVolume ?? false) ||
                                    (localWork.FolderChapterInfo?.IsMultiVolume ?? false);

            if (!isMultiVolumePack)
            {
                return ImportSpecDecision.Accept();
            }

            if (!HasOwnVolume(localWork.FileChapterInfo, localWork.Path))
            {
                _logger.Debug("File in multi-volume pack has no volume number of its own, unable to tell which volume it belongs to");

                return ImportSpecDecision.Reject(ImportRejectionReason.MultiVolume, "Unable to determine volume of file in multi-volume pack. Review file name or manually import");
            }

            if (IsChapterOnly(localWork.FileChapterInfo))
            {
                var folderVolume = GetFolderVolume(localWork.Path);

                if (folderVolume.HasValue && !localWork.Works.All(w => w.VolumeNumber == folderVolume || !w.VolumeNumber.HasValue))
                {
                    _logger.Debug("File in multi-volume pack is in a volume {0} folder, but its chapter number maps to a different volume", folderVolume);

                    return ImportSpecDecision.Reject(ImportRejectionReason.MultiVolume, "File is in a volume {0} folder, but its chapter number maps to a different volume. Manually import", folderVolume);
                }

                if (!folderVolume.HasValue && IsNumberInSeveralPackVolumes(localWork))
                {
                    _logger.Debug("Chapter number of file in multi-volume pack exists in more than one volume of the pack");

                    return ImportSpecDecision.Reject(ImportRejectionReason.MultiVolume, "Chapter number exists in more than one volume of the pack. Manually import");
                }
            }

            return ImportSpecDecision.Accept();
        }

        private static bool HasOwnVolume(ParsedWorkInfo fileChapterInfo, string path)
        {
            if (fileChapterInfo == null)
            {
                return false;
            }

            var fileNameInfo = Parser.Parser.ParseTitle(Path.GetFileName(path));

            if ((fileChapterInfo.FullVolume || fileChapterInfo.IsMultiVolume) && fileNameInfo?.FullVolume != true && fileNameInfo?.IsMultiVolume != true)
            {
                return false;
            }

            if (fileChapterInfo.ReleaseDate.IsNotNullOrWhiteSpace())
            {
                return true;
            }

            if (IsChapterOnly(fileChapterInfo))
            {
                return true;
            }

            return fileChapterInfo.VolumeNumbers.Any();
        }

        private static int? GetFolderVolume(string path)
        {
            var folder = Path.GetDirectoryName(path);
            int? volume = null;

            for (var depth = 0; depth < MaxFolderDepth && folder.IsNotNullOrWhiteSpace(); depth++)
            {
                var folderName = Path.GetFileName(folder);

                if (folderName.IsNotNullOrWhiteSpace())
                {
                    if (Parser.Parser.ParseTitle(folderName)?.IsMultiVolume == true || Path.GetFileName(Path.GetDirectoryName(folder)) == ArchivePackExtractor.StagingRoot)
                    {
                        return volume;
                    }

                    volume ??= Parser.Parser.ParseVolumeFolder(folderName);
                }

                folder = Path.GetDirectoryName(folder);
            }

            return null;
        }

        private bool IsNumberInSeveralPackVolumes(LocalWork localWork)
        {
            var packVolumes = (localWork.DownloadClientChapterInfo?.IsMultiVolume == true ? localWork.DownloadClientChapterInfo : localWork.FolderChapterInfo).VolumeNumbers;
            var chapters = (localWork.SeriesWorks ?? _workService.GetSeriesWorks(localWork.Series.Id))?.Works
                .Where(w => w.Kind is WorkKind.Chapter or WorkKind.PartialChapter or WorkKind.Magazine && w.VolumeNumber.HasValue && packVolumes.Contains(w.VolumeNumber.Value))
                .ToList() ?? [];

            return localWork.Works.Any(work => work.EffectiveNumber.HasValue && chapters.Any(w => w.VolumeNumber != work.VolumeNumber && w.MatchesNumber(work.EffectiveNumber.Value)));
        }

        private static bool IsChapterOnly(ParsedWorkInfo fileChapterInfo)
        {
            return fileChapterInfo.IsMiniSeries ||
                   (fileChapterInfo.IsAbsoluteNumbering && fileChapterInfo.ChapterNumbers.Length == 0) ||
                   (fileChapterInfo.VolumeNumbers.Empty() && (fileChapterInfo.ChapterNumbers.Any() || fileChapterInfo.AbsoluteChapterNumbers.Any()));
        }
    }
}
