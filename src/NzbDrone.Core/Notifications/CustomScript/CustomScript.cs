using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.IO;
using System.Linq;
using FluentValidation.Results;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Processes;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.HealthCheck;
using NzbDrone.Core.Localization;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Tags;
using NzbDrone.Core.ThingiProvider;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Notifications.CustomScript
{
    public class CustomScript : NotificationBase<CustomScriptSettings>
    {
        private readonly IConfigFileProvider _configFileProvider;
        private readonly IConfigService _configService;
        private readonly IDiskProvider _diskProvider;
        private readonly IProcessProvider _processProvider;
        private readonly ITagRepository _tagRepository;
        private readonly ILocalizationService _localizationService;
        private readonly IExternalLinkService _externalLinkService;
        private readonly Logger _logger;

        public CustomScript(IConfigFileProvider configFileProvider,
            IConfigService configService,
            IDiskProvider diskProvider,
            IProcessProvider processProvider,
            ITagRepository tagRepository,
            ILocalizationService localizationService,
            IExternalLinkService externalLinkService,
            Logger logger)
        {
            _configFileProvider = configFileProvider;
            _configService = configService;
            _diskProvider = diskProvider;
            _processProvider = processProvider;
            _tagRepository = tagRepository;
            _localizationService = localizationService;
            _externalLinkService = externalLinkService;
            _logger = logger;
        }

        public override string Name => _localizationService.GetLocalizedString("NotificationsCustomScriptSettingsName");

        public override string Link => "https://wiki.servarr.com/sonarr/settings#connections";

        public override ProviderMessage Message => new ProviderMessage(_localizationService.GetLocalizedString("NotificationsCustomScriptSettingsProviderMessage", new Dictionary<string, object> { { "eventTypeTest", "Test" } }), ProviderMessageType.Warning);

        public override void OnGrab(GrabMessage message)
        {
            var series = message.Series;
            var remoteChapter = message.Chapter;
            var releaseGroup = remoteChapter.ParsedChapterInfo.ReleaseGroup;
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "Grab");
            AddSeriesVariables(environmentVariables, series);

            environmentVariables.Add("Sonarr_Release_ChapterCount", remoteChapter.Chapters.Count.ToString());
            environmentVariables.Add("Sonarr_Release_VolumeNumber", remoteChapter.Chapters.First().VolumeNumber.ToString());
            environmentVariables.Add("Sonarr_Release_ChapterNumbers", string.Join(",", remoteChapter.Chapters.Select(e => e.ChapterNumber)));
            environmentVariables.Add("Sonarr_Release_AbsoluteChapterNumbers", string.Join(",", remoteChapter.Chapters.Select(e => e.AbsoluteChapterNumber)));
            environmentVariables.Add("Sonarr_Release_ChapterReleaseDates", string.Join(",", remoteChapter.Chapters.Select(e => e.ReleaseDate)));
            environmentVariables.Add("Sonarr_Release_ChapterReleaseDatesUtc", string.Join(",", remoteChapter.Chapters.Select(e => e.ReleaseDateUtc)));
            environmentVariables.Add("Sonarr_Release_ChapterTitles", string.Join("|", remoteChapter.Chapters.Select(e => e.Title)));
            environmentVariables.Add("Sonarr_Release_ChapterOverviews", string.Join("|", remoteChapter.Chapters.Select(e => e.Overview)));
            environmentVariables.Add("Sonarr_Release_FinaleTypes", string.Join("|", remoteChapter.Chapters.Select(e => e.FinaleType)));
            environmentVariables.Add("Sonarr_Release_Title", remoteChapter.Release.Title);
            environmentVariables.Add("Sonarr_Release_Indexer", remoteChapter.Release.Indexer ?? string.Empty);
            environmentVariables.Add("Sonarr_Release_Size", remoteChapter.Release.Size.ToString());
            environmentVariables.Add("Sonarr_Release_Quality", remoteChapter.ParsedChapterInfo.Quality.Quality.Name);
            environmentVariables.Add("Sonarr_Release_QualityVersion", remoteChapter.ParsedChapterInfo.Quality.Revision.Version.ToString());
            environmentVariables.Add("Sonarr_Release_ReleaseGroup", releaseGroup ?? string.Empty);
            environmentVariables.Add("Sonarr_Release_IndexerFlags", remoteChapter.Release.IndexerFlags.ToString());
            environmentVariables.Add("Sonarr_Download_Client", message.DownloadClientName ?? string.Empty);
            environmentVariables.Add("Sonarr_Download_Client_Type", message.DownloadClientType ?? string.Empty);
            environmentVariables.Add("Sonarr_Download_Id", message.DownloadId ?? string.Empty);
            environmentVariables.Add("Sonarr_Release_CustomFormat", string.Join("|", remoteChapter.CustomFormats));
            environmentVariables.Add("Sonarr_Release_CustomFormatScore", remoteChapter.CustomFormatScore.ToString());
            environmentVariables.Add("Sonarr_Release_ReleaseType", remoteChapter.ParsedChapterInfo.ReleaseType.ToString());

            ExecuteScript(environmentVariables);
        }

        public override void OnDownload(DownloadMessage message)
        {
            var series = message.Series;
            var chapterFile = message.ChapterFile;
            var sourcePath = message.SourcePath;
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "Download");
            AddSeriesVariables(environmentVariables, series);

            environmentVariables.Add("Sonarr_IsUpgrade", message.OldFiles.Any().ToString());
            environmentVariables.Add("Sonarr_ChapterFile_Id", chapterFile.Id.ToString());
            environmentVariables.Add("Sonarr_ChapterFile_ChapterCount", chapterFile.Chapters.Value.Count.ToString());
            environmentVariables.Add("Sonarr_ChapterFile_RelativePath", chapterFile.RelativePath);
            environmentVariables.Add("Sonarr_ChapterFile_Path", Path.Combine(series.Path, chapterFile.RelativePath));
            environmentVariables.Add("Sonarr_ChapterFile_ChapterIds", string.Join(",", chapterFile.Chapters.Value.Select(e => e.Id)));
            environmentVariables.Add("Sonarr_ChapterFile_VolumeNumber", chapterFile.VolumeNumber.ToString());
            environmentVariables.Add("Sonarr_ChapterFile_ChapterNumbers", string.Join(",", chapterFile.Chapters.Value.Select(e => e.ChapterNumber)));
            environmentVariables.Add("Sonarr_ChapterFile_ChapterReleaseDates", string.Join(",", chapterFile.Chapters.Value.Select(e => e.ReleaseDate)));
            environmentVariables.Add("Sonarr_ChapterFile_ChapterReleaseDatesUtc", string.Join(",", chapterFile.Chapters.Value.Select(e => e.ReleaseDateUtc)));
            environmentVariables.Add("Sonarr_ChapterFile_ChapterTitles", string.Join("|", chapterFile.Chapters.Value.Select(e => e.Title)));
            environmentVariables.Add("Sonarr_ChapterFile_ChapterOverviews", string.Join("|", chapterFile.Chapters.Value.Select(e => e.Overview)));
            environmentVariables.Add("Sonarr_ChapterFile_FinaleTypes", string.Join("|", chapterFile.Chapters.Value.Select(e => e.FinaleType)));
            environmentVariables.Add("Sonarr_ChapterFile_Quality", chapterFile.Quality.Quality.Name);
            environmentVariables.Add("Sonarr_ChapterFile_QualityVersion", chapterFile.Quality.Revision.Version.ToString());
            environmentVariables.Add("Sonarr_ChapterFile_ReleaseGroup", chapterFile.ReleaseGroup ?? string.Empty);
            environmentVariables.Add("Sonarr_ChapterFile_SceneName", chapterFile.SceneName ?? string.Empty);
            environmentVariables.Add("Sonarr_ChapterFile_SourcePath", sourcePath);
            environmentVariables.Add("Sonarr_ChapterFile_SourceFolder", Path.GetDirectoryName(sourcePath));
            environmentVariables.Add("Sonarr_Download_Client", message.DownloadClientInfo?.Name ?? string.Empty);
            environmentVariables.Add("Sonarr_Download_Client_Type", message.DownloadClientInfo?.Type ?? string.Empty);
            environmentVariables.Add("Sonarr_Download_Id", message.DownloadId ?? string.Empty);

            // Comic-specific media info environment variables
            environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_Container", ComicInfoFormatter.FormatContainerFormat(chapterFile.MediaInfo));
            environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_ImageFormat", ComicInfoFormatter.FormatImageFormat(chapterFile.MediaInfo));
            environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_PageCount", chapterFile.MediaInfo.PageCount.ToString());
            environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_Language", chapterFile.MediaInfo.LanguageISO ?? string.Empty);
            environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_ImageHeight", chapterFile.MediaInfo.ImageHeight.ToString());
            environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_ImageWidth", chapterFile.MediaInfo.ImageWidth.ToString());
            environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_ColorProfile", ComicInfoFormatter.FormatColorProfile(chapterFile.MediaInfo));
            environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_Publisher", chapterFile.MediaInfo.Publisher ?? string.Empty);
            environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_Writers", chapterFile.MediaInfo.Writers ?? string.Empty);
            environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_Colorists", chapterFile.MediaInfo.Colorists ?? string.Empty);
            environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_Pencillers", chapterFile.MediaInfo.Pencillers ?? string.Empty);
            environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_Inkers", chapterFile.MediaInfo.Inkers ?? string.Empty);
            environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_Letterers", chapterFile.MediaInfo.Letterers ?? string.Empty);
            environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_CoverArtists", chapterFile.MediaInfo.CoverArtists ?? string.Empty);
            environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_Translators", chapterFile.MediaInfo.Translators ?? string.Empty);
            environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_ContentRating", chapterFile.MediaInfo.ContentRating ?? string.Empty);
            environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_StoryArc", chapterFile.MediaInfo.StoryArc ?? string.Empty);
            environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_IsRightToLeft", chapterFile.MediaInfo.IsRightToLeft.ToString());
            environmentVariables.Add("Sonarr_ChapterFile_ComicInfo_QualitySource", chapterFile.MediaInfo.QualitySource.ToString());
            environmentVariables.Add("Sonarr_ChapterFile_CustomFormat", string.Join("|", message.ChapterInfo.CustomFormats));
            environmentVariables.Add("Sonarr_ChapterFile_CustomFormatScore", message.ChapterInfo.CustomFormatScore.ToString());
            environmentVariables.Add("Sonarr_Release_Indexer", message.Release?.Indexer);
            environmentVariables.Add("Sonarr_Release_Size", message.Release?.Size.ToString());
            environmentVariables.Add("Sonarr_Release_Title", message.Release?.Title);
            environmentVariables.Add("Sonarr_Release_ReleaseType", message.Release?.ReleaseType.ToString() ?? string.Empty);

            if (message.OldFiles.Any())
            {
                environmentVariables.Add("Sonarr_DeletedRelativePaths", string.Join("|", message.OldFiles.Select(e => e.ChapterFile.RelativePath)));
                environmentVariables.Add("Sonarr_DeletedPaths", string.Join("|", message.OldFiles.Select(e => Path.Combine(series.Path, e.ChapterFile.RelativePath))));
                environmentVariables.Add("Sonarr_DeletedDateAdded", string.Join("|", message.OldFiles.Select(e => e.ChapterFile.DateAdded)));
                environmentVariables.Add("Sonarr_DeletedRecycleBinPaths", string.Join("|", message.OldFiles.Select(e => e.RecycleBinPath ?? string.Empty)));
            }

            ExecuteScript(environmentVariables);
        }

        public override void OnImportComplete(ImportCompleteMessage message)
        {
            var series = message.Series;
            var chapters = message.Chapters;
            var chapterFiles = message.ChapterFiles;
            var sourcePath = message.SourcePath;
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "Download");
            AddSeriesVariables(environmentVariables, series);

            environmentVariables.Add("Sonarr_ChapterFile_Ids", string.Join("|", chapterFiles.Select(f => f.Id)));
            environmentVariables.Add("Sonarr_ChapterFile_Count", message.ChapterFiles.Count.ToString());
            environmentVariables.Add("Sonarr_ChapterFile_RelativePaths", string.Join("|", chapterFiles.Select(f => f.RelativePath)));
            environmentVariables.Add("Sonarr_ChapterFile_Paths", string.Join("|", chapterFiles.Select(f => Path.Combine(series.Path, f.RelativePath))));
            environmentVariables.Add("Sonarr_ChapterFile_ChapterIds", string.Join(",", chapters.Select(e => e.Id)));
            environmentVariables.Add("Sonarr_ChapterFile_VolumeNumber", chapters.First().VolumeNumber.ToString());
            environmentVariables.Add("Sonarr_ChapterFile_ChapterNumbers", string.Join(",", chapters.Select(e => e.ChapterNumber)));
            environmentVariables.Add("Sonarr_ChapterFile_ChapterReleaseDates", string.Join(",", chapters.Select(e => e.ReleaseDate)));
            environmentVariables.Add("Sonarr_ChapterFile_ChapterReleaseDatesUtc", string.Join(",", chapters.Select(e => e.ReleaseDateUtc)));
            environmentVariables.Add("Sonarr_ChapterFile_ChapterTitles", string.Join("|", chapters.Select(e => e.Title)));
            environmentVariables.Add("Sonarr_ChapterFile_ChapterOverviews", string.Join("|", chapters.Select(e => e.Overview)));
            environmentVariables.Add("Sonarr_ChapterFile_FinaleTypes", string.Join("|", chapters.Select(e => e.FinaleType)));
            environmentVariables.Add("Sonarr_ChapterFile_Qualities", string.Join("|", chapterFiles.Select(f => f.Quality.Quality.Name)));
            environmentVariables.Add("Sonarr_ChapterFile_QualityVersions", string.Join("|", chapterFiles.Select(f => f.Quality.Revision.Version)));
            environmentVariables.Add("Sonarr_ChapterFile_ReleaseGroups", string.Join("|", chapterFiles.Select(f => f.ReleaseGroup)));
            environmentVariables.Add("Sonarr_ChapterFile_SceneNames", string.Join("|", chapterFiles.Select(f => f.SceneName)));
            environmentVariables.Add("Sonarr_Download_Client", message.DownloadClientInfo?.Name ?? string.Empty);
            environmentVariables.Add("Sonarr_Download_Client_Type", message.DownloadClientInfo?.Type ?? string.Empty);
            environmentVariables.Add("Sonarr_Download_Id", message.DownloadId ?? string.Empty);
            environmentVariables.Add("Sonarr_Release_Group", message.ReleaseGroup ?? string.Empty);
            environmentVariables.Add("Sonarr_Release_Quality", message.ReleaseQuality.Quality.Name);
            environmentVariables.Add("Sonarr_Release_QualityVersion", message.ReleaseQuality.Revision.Version.ToString());
            environmentVariables.Add("Sonarr_Release_Indexer", message.Release?.Indexer ?? string.Empty);
            environmentVariables.Add("Sonarr_Release_Size", message.Release?.Size.ToString() ?? string.Empty);
            environmentVariables.Add("Sonarr_Release_Title", message.Release?.Title ?? string.Empty);

            // Prefer the release type from the release, otherwise use the first imported file (useful for untracked manual imports)
            environmentVariables.Add("Sonarr_Release_ReleaseType", message.Release == null ? message.ChapterFiles.First().ReleaseType.ToString() : message.Release.ReleaseType.ToString());
            environmentVariables.Add("Sonarr_SourcePath", sourcePath);
            environmentVariables.Add("Sonarr_SourceFolder", Path.GetDirectoryName(sourcePath));
            environmentVariables.Add("Sonarr_DestinationPath", message.DestinationPath);
            environmentVariables.Add("Sonarr_DestinationFolder", Path.GetDirectoryName(message.DestinationPath));

            ExecuteScript(environmentVariables);
        }

        public override void OnRename(Series series, List<RenamedChapterFile> renamedFiles)
        {
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "Rename");
            AddSeriesVariables(environmentVariables, series);

            environmentVariables.Add("Sonarr_ChapterFile_Ids", string.Join(",", renamedFiles.Select(e => e.ChapterFile.Id)));
            environmentVariables.Add("Sonarr_ChapterFile_RelativePaths", string.Join("|", renamedFiles.Select(e => e.ChapterFile.RelativePath)));
            environmentVariables.Add("Sonarr_ChapterFile_Paths", string.Join("|", renamedFiles.Select(e => Path.Combine(series.Path, e.ChapterFile.RelativePath))));
            environmentVariables.Add("Sonarr_ChapterFile_PreviousRelativePaths", string.Join("|", renamedFiles.Select(e => e.PreviousRelativePath)));
            environmentVariables.Add("Sonarr_ChapterFile_PreviousPaths", string.Join("|", renamedFiles.Select(e => e.PreviousPath)));

            ExecuteScript(environmentVariables);
        }

        public override void OnChapterFileDelete(ChapterDeleteMessage deleteMessage)
        {
            var series = deleteMessage.Series;
            var chapterFile = deleteMessage.ChapterFile;

            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "ChapterFileDelete");
            AddSeriesVariables(environmentVariables, series);
            environmentVariables.Add("Sonarr_ChapterFile_DeleteReason", deleteMessage.Reason.ToString());

            environmentVariables.Add("Sonarr_ChapterFile_Id", chapterFile.Id.ToString());
            environmentVariables.Add("Sonarr_ChapterFile_ChapterCount", chapterFile.Chapters.Value.Count.ToString());
            environmentVariables.Add("Sonarr_ChapterFile_RelativePath", chapterFile.RelativePath);
            environmentVariables.Add("Sonarr_ChapterFile_Path", Path.Combine(series.Path, chapterFile.RelativePath));
            environmentVariables.Add("Sonarr_ChapterFile_ChapterIds", string.Join(",", chapterFile.Chapters.Value.Select(e => e.Id)));
            environmentVariables.Add("Sonarr_ChapterFile_VolumeNumber", chapterFile.VolumeNumber.ToString());
            environmentVariables.Add("Sonarr_ChapterFile_ChapterNumbers", string.Join(",", chapterFile.Chapters.Value.Select(e => e.ChapterNumber)));
            environmentVariables.Add("Sonarr_ChapterFile_ChapterReleaseDates", string.Join(",", chapterFile.Chapters.Value.Select(e => e.ReleaseDate)));
            environmentVariables.Add("Sonarr_ChapterFile_ChapterReleaseDatesUtc", string.Join(",", chapterFile.Chapters.Value.Select(e => e.ReleaseDateUtc)));
            environmentVariables.Add("Sonarr_ChapterFile_ChapterTitles", string.Join("|", chapterFile.Chapters.Value.Select(e => e.Title)));
            environmentVariables.Add("Sonarr_ChapterFile_ChapterOverviews", string.Join("|", chapterFile.Chapters.Value.Select(e => e.Overview)));
            environmentVariables.Add("Sonarr_ChapterFile_Quality", chapterFile.Quality.Quality.Name);
            environmentVariables.Add("Sonarr_ChapterFile_QualityVersion", chapterFile.Quality.Revision.Version.ToString());
            environmentVariables.Add("Sonarr_ChapterFile_ReleaseGroup", chapterFile.ReleaseGroup ?? string.Empty);
            environmentVariables.Add("Sonarr_ChapterFile_SceneName", chapterFile.SceneName ?? string.Empty);

            ExecuteScript(environmentVariables);
        }

        public override void OnSeriesAdd(SeriesAddMessage message)
        {
            var series = message.Series;
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "SeriesAdd");
            AddSeriesVariables(environmentVariables, series);

            ExecuteScript(environmentVariables);
        }

        public override void OnSeriesDelete(SeriesDeleteMessage deleteMessage)
        {
            var series = deleteMessage.Series;
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "SeriesDelete");
            AddSeriesVariables(environmentVariables, series);
            environmentVariables.Add("Sonarr_Series_DeletedFiles", deleteMessage.DeletedFiles.ToString());

            ExecuteScript(environmentVariables);
        }

        public override void OnHealthIssue(HealthCheck.HealthCheck healthCheck)
        {
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "HealthIssue");

            environmentVariables.Add("Sonarr_Health_Issue_Level", Enum.GetName(typeof(HealthCheckResult), healthCheck.Type));
            environmentVariables.Add("Sonarr_Health_Issue_Message", healthCheck.Message);
            environmentVariables.Add("Sonarr_Health_Issue_Type", healthCheck.Source.Name);
            environmentVariables.Add("Sonarr_Health_Issue_Wiki", healthCheck.WikiUrl.ToString() ?? string.Empty);

            ExecuteScript(environmentVariables);
        }

        public override void OnHealthRestored(HealthCheck.HealthCheck previousCheck)
        {
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "HealthRestored");

            environmentVariables.Add("Sonarr_Health_Restored_Level", Enum.GetName(typeof(HealthCheckResult), previousCheck.Type));
            environmentVariables.Add("Sonarr_Health_Restored_Message", previousCheck.Message);
            environmentVariables.Add("Sonarr_Health_Restored_Type", previousCheck.Source.Name);
            environmentVariables.Add("Sonarr_Health_Restored_Wiki", previousCheck.WikiUrl.ToString() ?? string.Empty);

            ExecuteScript(environmentVariables);
        }

        public override void OnApplicationUpdate(ApplicationUpdateMessage updateMessage)
        {
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "ApplicationUpdate");

            environmentVariables.Add("Sonarr_Update_Message", updateMessage.Message);
            environmentVariables.Add("Sonarr_Update_NewVersion", updateMessage.NewVersion.ToString());
            environmentVariables.Add("Sonarr_Update_PreviousVersion", updateMessage.PreviousVersion.ToString());

            ExecuteScript(environmentVariables);
        }

        public override void OnManualInteractionRequired(ManualInteractionRequiredMessage message)
        {
            var series = message.Series;
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "ManualInteractionRequired");
            AddSeriesVariables(environmentVariables, series);

            environmentVariables.Add("Sonarr_Download_Client", message.DownloadClientInfo?.Name ?? string.Empty);
            environmentVariables.Add("Sonarr_Download_Client_Type", message.DownloadClientInfo?.Type ?? string.Empty);
            environmentVariables.Add("Sonarr_Download_Id", message.DownloadId ?? string.Empty);
            environmentVariables.Add("Sonarr_Download_Size", message.TrackedDownload.DownloadItem.TotalSize.ToString());
            environmentVariables.Add("Sonarr_Download_Title", message.TrackedDownload.DownloadItem.Title);

            ExecuteScript(environmentVariables);
        }

        public override ValidationResult Test()
        {
            var failures = new List<ValidationFailure>();

            if (!_diskProvider.FileExists(Settings.Path))
            {
                failures.Add(new NzbDroneValidationFailure("Path", _localizationService.GetLocalizedString("NotificationsCustomScriptValidationFileDoesNotExist")));
            }

            if (failures.Empty())
            {
                try
                {
                    var environmentVariables = new StringDictionary();
                    environmentVariables.Add("Sonarr_EventType", "Test");
                    environmentVariables.Add("Sonarr_InstanceName", _configFileProvider.InstanceName);
                    environmentVariables.Add("Sonarr_ApplicationUrl", _configService.ApplicationUrl);

                    var processOutput = ExecuteScript(environmentVariables);

                    if (processOutput.ExitCode != 0)
                    {
                        failures.Add(new NzbDroneValidationFailure(string.Empty, $"Script exited with code: {processOutput.ExitCode}"));
                    }
                }
                catch (Exception ex)
                {
                    _logger.Error(ex);
                    failures.Add(new NzbDroneValidationFailure(string.Empty, ex.Message));
                }
            }

            return new ValidationResult(failures);
        }

        private ProcessOutput ExecuteScript(StringDictionary environmentVariables)
        {
            _logger.Debug("Executing external script: {0}", Settings.Path);

            var processOutput = _processProvider.StartAndCapture(Settings.Path, Settings.Arguments, environmentVariables);

            _logger.Debug("Executed external script: {0} - Status: {1}", Settings.Path, processOutput.ExitCode);
            _logger.Debug("Script Output: \r\n{0}", string.Join("\r\n", processOutput.Lines));

            return processOutput;
        }

        private bool ValidatePathParent(string possibleParent, string path)
        {
            return possibleParent.IsParentPath(path);
        }

        private List<string> GetTagLabels(Series series)
        {
            if (series == null)
            {
                return new List<string>();
            }

            return _tagRepository.GetTags(series.Tags)
                .Select(s => s.Label)
                .Where(l => l.IsNotNullOrWhiteSpace())
                .OrderBy(l => l)
                .ToList();
        }

        private void AddInstanceVariables(StringDictionary environmentVariables, string eventType)
        {
            environmentVariables.Add("Sonarr_EventType", eventType);
            environmentVariables.Add("Sonarr_InstanceName", _configFileProvider.InstanceName);
            environmentVariables.Add("Sonarr_ApplicationUrl", _configService.ApplicationUrl);
        }

        private void AddSeriesVariables(StringDictionary environmentVariables, Series series)
        {
            environmentVariables.Add("Sonarr_Series_Id", series.Id.ToString());
            environmentVariables.Add("Sonarr_Series_Title", series.Title);
            environmentVariables.Add("Sonarr_Series_TitleSlug", series.TitleSlug);
            environmentVariables.Add("Sonarr_Series_Path", series.Path);
            environmentVariables.Add("Sonarr_Series_BakaId", series.BakaId.ToString());

            foreach (var link in _externalLinkService.GetBySeriesId(series.Id))
            {
                environmentVariables.Add($"Sonarr_Series_{link.Name}Id", link.ExternalId);
            }

            environmentVariables.Add("Sonarr_Series_Ordering", series.Ordering.ToString());
            environmentVariables.Add("Sonarr_Series_Year", series.Year.ToString());
            environmentVariables.Add("Sonarr_Series_OriginalCountry", series.OriginalCountry);
            environmentVariables.Add("Sonarr_Series_OriginalLanguage", IsoLanguages.Get(series.OriginalLanguage).ThreeLetterCode);
            environmentVariables.Add("Sonarr_Series_Genres", string.Join("|", series.Genres));
            environmentVariables.Add("Sonarr_Series_Tags", string.Join("|", GetTagLabels(series)));
        }
    }
}
