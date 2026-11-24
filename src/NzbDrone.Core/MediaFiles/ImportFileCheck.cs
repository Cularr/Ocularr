using System.IO;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.MediaFiles
{
    public interface IImportFileCheck
    {
        ImportResult Check(FileInfo fileInfo, DownloadClientItem downloadClientItem);
        ImportResult LockedResult(string mediaFile);
    }

    public class ImportFileCheck : IImportFileCheck
    {
        private readonly IDiskProvider _diskProvider;
        private readonly IConfigService _configService;
        private readonly IComicPdfReader _comicPdfReader;
        private readonly Logger _logger;

        public ImportFileCheck(IDiskProvider diskProvider, IConfigService configService, IComicPdfReader comicPdfReader, Logger logger)
        {
            _diskProvider = diskProvider;
            _configService = configService;
            _comicPdfReader = comicPdfReader;
            _logger = logger;
        }

        public ImportResult Check(FileInfo fileInfo, DownloadClientItem downloadClientItem)
        {
            if (Path.GetFileNameWithoutExtension(fileInfo.Name).StartsWith("._"))
            {
                _logger.Debug("[{0}] starts with '._', skipping", fileInfo.FullName);

                return new ImportResult(new ImportDecision(new LocalWork { Path = fileInfo.FullName }, new ImportRejection(ImportRejectionReason.InvalidFilePath, "Invalid media file, filename starts with '._'")), "Invalid media file, filename starts with '._'");
            }

            var extension = Path.GetExtension(fileInfo.Name);

            if (FileExtensions.DangerousExtensions.Contains(extension))
            {
                return new ImportResult(new ImportDecision(new LocalWork { Path = fileInfo.FullName },
                        new ImportRejection(ImportRejectionReason.DangerousFile, $"Caution: Found potentially dangerous file with extension: {extension}")),
                    $"Caution: Found potentially dangerous file with extension: {extension}");
            }

            if (FileExtensions.ExecutableExtensions.Contains(extension))
            {
                return new ImportResult(new ImportDecision(new LocalWork { Path = fileInfo.FullName },
                        new ImportRejection(ImportRejectionReason.ExecutableFile, $"Caution: Found executable file with extension: '{extension}'")),
                    $"Caution: Found executable file with extension: '{extension}'");
            }

            if (FileExtensions.ParseUserRejectedExtensions(_configService.UserRejectedExtensions).Contains(extension))
            {
                return new ImportResult(new ImportDecision(new LocalWork
                        {
                            Path = fileInfo.FullName
                        },
                        new ImportRejection(ImportRejectionReason.UserRejectedExtension, $"Caution: Found file with user defined rejected extension: '{extension}'")),
                    $"Caution: Found executable file with user defined rejected extension: '{extension}'");
            }

            if (extension.IsNullOrWhiteSpace() || !MediaFileExtensions.Extensions.Contains(extension))
            {
                _logger.Debug("[{0}] has an unsupported extension: '{1}'", fileInfo.FullName, extension);

                return new ImportResult(new ImportDecision(new LocalWork { Path = fileInfo.FullName },
                        new ImportRejection(ImportRejectionReason.UnsupportedExtension, $"Invalid video file, unsupported extension: '{extension}'")),
                    $"Invalid media file, unsupported extension: '{extension}'");
            }

            if (downloadClientItem == null && !_comicPdfReader.IsKeptOpen(fileInfo.FullName) && _diskProvider.IsFileLocked(fileInfo.FullName))
            {
                return LockedResult(fileInfo.FullName);
            }

            return null;
        }

        public ImportResult LockedResult(string mediaFile)
        {
            _logger.Debug("[{0}] is currently locked by another process, skipping", mediaFile);
            return new ImportResult(new ImportDecision(new LocalWork { Path = mediaFile }, new ImportRejection(ImportRejectionReason.FileLocked, "Locked file, try again later")), "Locked file, try again later");
        }
    }
}
