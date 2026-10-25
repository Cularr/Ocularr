using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentValidation.Results;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Localization;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Notifications.CalibreWebAutomated
{
    public class CalibreWebAutomated : NotificationBase<CalibreWebAutomatedSettings>
    {
        private const string PartialExtension = ".part";

        private readonly IDiskProvider _diskProvider;
        private readonly IRootFolderService _rootFolderService;
        private readonly ILocalizationService _localizationService;
        private readonly Logger _logger;

        public CalibreWebAutomated(IDiskProvider diskProvider, IRootFolderService rootFolderService, ILocalizationService localizationService, Logger logger)
        {
            _diskProvider = diskProvider;
            _rootFolderService = rootFolderService;
            _localizationService = localizationService;
            _logger = logger;
        }

        public override string Name => "Calibre-Web Automated";

        public override string Link => "https://github.com/crocodilestick/Calibre-Web-Automated";

        public override void OnDownload(DownloadMessage message)
        {
            var sourcePath = Path.Combine(message.Series.Path, message.WorkFile.RelativePath);

            if (!_diskProvider.FileExists(sourcePath))
            {
                if (_diskProvider.FolderExists(sourcePath))
                {
                    _logger.Debug("Not exporting '{0}' to Calibre-Web Automated, it is a folder", sourcePath);
                    return;
                }

                throw new FileNotFoundException("Imported file not found", sourcePath);
            }

            var targetPath = GetTargetPath(Path.GetFileName(sourcePath));
            var partialPath = targetPath + PartialExtension;

            try
            {
                using (var sourceStream = _diskProvider.OpenReadStream(sourcePath))
                {
                    _diskProvider.SaveStream(sourceStream, partialPath);
                }

                _diskProvider.MoveFile(partialPath, targetPath);
            }
            catch
            {
                if (_diskProvider.FileExists(partialPath))
                {
                    _diskProvider.DeleteFile(partialPath);
                }

                throw;
            }

            _logger.Debug("Exported '{0}' to Calibre-Web Automated ingest folder as '{1}'", sourcePath, targetPath);
        }

        public override ValidationResult Test()
        {
            var failures = new List<ValidationFailure>();

            if (!_diskProvider.FolderExists(Settings.IngestFolder))
            {
                failures.Add(new NzbDroneValidationFailure(nameof(Settings.IngestFolder), _localizationService.GetLocalizedString("NotificationsCalibreWebAutomatedValidationFolderMissing")));
            }
            else if (!_diskProvider.FolderWritable(Settings.IngestFolder))
            {
                failures.Add(new NzbDroneValidationFailure(nameof(Settings.IngestFolder), _localizationService.GetLocalizedString("NotificationsCalibreWebAutomatedValidationFolderNotWritable")));
            }
            else if (_rootFolderService.All().Any(r => r.Path.PathEquals(Settings.IngestFolder) || r.Path.IsParentPath(Settings.IngestFolder) || Settings.IngestFolder.IsParentPath(r.Path)))
            {
                failures.Add(new NzbDroneValidationFailure(nameof(Settings.IngestFolder), _localizationService.GetLocalizedString("NotificationsCalibreWebAutomatedValidationRootFolder")));
            }

            return new NzbDroneValidationResult(failures);
        }

        private string GetTargetPath(string fileName)
        {
            var targetPath = Path.Combine(Settings.IngestFolder, fileName);

            for (var i = 1; _diskProvider.FileExists(targetPath) || _diskProvider.FileExists(targetPath + PartialExtension); i++)
            {
                targetPath = Path.Combine(Settings.IngestFolder, $"{Path.GetFileNameWithoutExtension(fileName)} ({i}){Path.GetExtension(fileName)}");
            }

            return targetPath;
        }
    }
}
