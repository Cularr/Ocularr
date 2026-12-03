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
using NzbDrone.Core.MediaFiles.MediaInfo;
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
        private readonly ISeriesExternalLinkService _seriesExternalLinkService;
        private readonly Logger _logger;

        public CustomScript(IConfigFileProvider configFileProvider,
            IConfigService configService,
            IDiskProvider diskProvider,
            IProcessProvider processProvider,
            ITagRepository tagRepository,
            ILocalizationService localizationService,
            ISeriesExternalLinkService seriesExternalLinkService,
            Logger logger)
        {
            _configFileProvider = configFileProvider;
            _configService = configService;
            _diskProvider = diskProvider;
            _processProvider = processProvider;
            _tagRepository = tagRepository;
            _localizationService = localizationService;
            _seriesExternalLinkService = seriesExternalLinkService;
            _logger = logger;
        }

        public override string Name => _localizationService.GetLocalizedString("NotificationsCustomScriptSettingsName");

        public override string Link => "https://wiki.servarr.com/sonarr/settings#connections";

        public override ProviderMessage Message => new ProviderMessage(_localizationService.GetLocalizedString("NotificationsCustomScriptSettingsProviderMessage", new Dictionary<string, object> { { "eventTypeTest", "Test" } }), ProviderMessageType.Warning);

        public override void OnGrab(GrabMessage message)
        {
            var series = message.Series;
            var remoteWork = message.Chapter;
            var releaseGroup = remoteWork.ParsedWorkInfo.ReleaseGroup;
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "Grab");
            AddSeriesVariables(environmentVariables, series);

            environmentVariables.Add("Ocularr_Release_WorkCount", remoteWork.Works.Count.ToString());
            environmentVariables.Add("Ocularr_Release_VolumeNumber", remoteWork.Works.First().VolumeNumber.ToString());
            environmentVariables.Add("Ocularr_Release_WorkNumbers", string.Join(",", remoteWork.Works.Select(e => e.Number)));
            environmentVariables.Add("Ocularr_Release_AbsoluteChapterNumbers", string.Join(",", remoteWork.Works.Select(e => e.AbsoluteNumber)));
            environmentVariables.Add("Ocularr_Release_WorkReleaseDates", string.Join(",", remoteWork.Works.Select(e => e.ReleaseDate)));
            environmentVariables.Add("Ocularr_Release_WorkReleaseDatesUtc", string.Join(",", remoteWork.Works.Select(e => e.ReleaseDateUtc)));
            environmentVariables.Add("Ocularr_Release_WorkTitles", string.Join("|", remoteWork.Works.Select(e => e.Title)));
            environmentVariables.Add("Ocularr_Release_WorkOverviews", string.Join("|", remoteWork.Works.Select(e => e.Overview)));
            environmentVariables.Add("Ocularr_Release_Title", remoteWork.Release.Title);
            environmentVariables.Add("Ocularr_Release_Indexer", remoteWork.Release.Indexer ?? string.Empty);
            environmentVariables.Add("Ocularr_Release_Size", remoteWork.Release.Size.ToString());
            environmentVariables.Add("Ocularr_Release_Quality", remoteWork.ParsedWorkInfo.Quality.Quality.Name);
            environmentVariables.Add("Ocularr_Release_QualityVersion", remoteWork.ParsedWorkInfo.Quality.Revision.Version.ToString());
            environmentVariables.Add("Ocularr_Release_ReleaseGroup", releaseGroup ?? string.Empty);
            environmentVariables.Add("Ocularr_Release_IndexerFlags", remoteWork.Release.IndexerFlags.ToString());
            environmentVariables.Add("Ocularr_Download_Client", message.DownloadClientName ?? string.Empty);
            environmentVariables.Add("Ocularr_Download_Client_Type", message.DownloadClientType ?? string.Empty);
            environmentVariables.Add("Ocularr_Download_Id", message.DownloadId ?? string.Empty);
            environmentVariables.Add("Ocularr_Release_CustomFormat", string.Join("|", remoteWork.CustomFormats));
            environmentVariables.Add("Ocularr_Release_CustomFormatScore", remoteWork.CustomFormatScore.ToString());
            environmentVariables.Add("Ocularr_Release_ReleaseType", remoteWork.ParsedWorkInfo.ReleaseType.ToString());

            ExecuteScript(environmentVariables);
        }

        public override void OnDownload(DownloadMessage message)
        {
            var series = message.Series;
            var workFile = message.WorkFile;
            var sourcePath = message.SourcePath;
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "Download");
            AddSeriesVariables(environmentVariables, series);

            environmentVariables.Add("Ocularr_IsUpgrade", message.OldFiles.Any().ToString());
            environmentVariables.Add("Ocularr_WorkFile_Id", workFile.Id.ToString());
            environmentVariables.Add("Ocularr_WorkFile_WorkCount", workFile.Works.Value.Count.ToString());
            environmentVariables.Add("Ocularr_WorkFile_RelativePath", workFile.RelativePath);
            environmentVariables.Add("Ocularr_WorkFile_Path", Path.Combine(series.Path, workFile.RelativePath));
            environmentVariables.Add("Ocularr_WorkFile_WorkIds", string.Join(",", workFile.Works.Value.Select(e => e.Id)));
            environmentVariables.Add("Ocularr_WorkFile_VolumeNumber", workFile.VolumeNumber.ToString());
            environmentVariables.Add("Ocularr_WorkFile_WorkNumbers", string.Join(",", workFile.Works.Value.Select(e => e.Number)));
            environmentVariables.Add("Ocularr_WorkFile_WorkReleaseDates", string.Join(",", workFile.Works.Value.Select(e => e.ReleaseDate)));
            environmentVariables.Add("Ocularr_WorkFile_WorkReleaseDatesUtc", string.Join(",", workFile.Works.Value.Select(e => e.ReleaseDateUtc)));
            environmentVariables.Add("Ocularr_WorkFile_WorkTitles", string.Join("|", workFile.Works.Value.Select(e => e.Title)));
            environmentVariables.Add("Ocularr_WorkFile_WorkOverviews", string.Join("|", workFile.Works.Value.Select(e => e.Overview)));
            environmentVariables.Add("Ocularr_WorkFile_Quality", workFile.Quality.Quality.Name);
            environmentVariables.Add("Ocularr_WorkFile_QualityVersion", workFile.Quality.Revision.Version.ToString());
            environmentVariables.Add("Ocularr_WorkFile_ReleaseGroup", workFile.ReleaseGroup ?? string.Empty);
            environmentVariables.Add("Ocularr_WorkFile_SceneName", workFile.SceneName ?? string.Empty);
            environmentVariables.Add("Ocularr_WorkFile_SourcePath", sourcePath);
            environmentVariables.Add("Ocularr_WorkFile_SourceFolder", Path.GetDirectoryName(sourcePath));
            environmentVariables.Add("Ocularr_Download_Client", message.DownloadClientInfo?.Name ?? string.Empty);
            environmentVariables.Add("Ocularr_Download_Client_Type", message.DownloadClientInfo?.Type ?? string.Empty);
            environmentVariables.Add("Ocularr_Download_Id", message.DownloadId ?? string.Empty);

            // Comic-specific media info environment variables
            environmentVariables.Add("Ocularr_WorkFile_ComicInfo_Container", ComicInfoFormatter.FormatContainerFormat(workFile.MediaInfo));
            environmentVariables.Add("Ocularr_WorkFile_ComicInfo_ImageFormat", ComicInfoFormatter.FormatImageFormat(workFile.MediaInfo));
            environmentVariables.Add("Ocularr_WorkFile_ComicInfo_PageCount", workFile.MediaInfo.PageCount.ToString());
            environmentVariables.Add("Ocularr_WorkFile_ComicInfo_Language", workFile.MediaInfo.LanguageISO ?? string.Empty);
            environmentVariables.Add("Ocularr_WorkFile_ComicInfo_ImageHeight", workFile.MediaInfo.ImageHeight.ToString());
            environmentVariables.Add("Ocularr_WorkFile_ComicInfo_ImageWidth", workFile.MediaInfo.ImageWidth.ToString());
            environmentVariables.Add("Ocularr_WorkFile_ComicInfo_ColorProfile", ComicInfoFormatter.FormatColorProfile(workFile.MediaInfo));
            environmentVariables.Add("Ocularr_WorkFile_ComicInfo_Translation", ComicInfoFormatter.FormatTranslation(workFile.MediaInfo));
            environmentVariables.Add("Ocularr_WorkFile_ComicInfo_Publisher", workFile.MediaInfo.Publisher ?? string.Empty);
            environmentVariables.Add("Ocularr_WorkFile_ComicInfo_Writers", workFile.MediaInfo.Writers ?? string.Empty);
            environmentVariables.Add("Ocularr_WorkFile_ComicInfo_Colorists", workFile.MediaInfo.Colorists ?? string.Empty);
            environmentVariables.Add("Ocularr_WorkFile_ComicInfo_Pencillers", workFile.MediaInfo.Pencillers ?? string.Empty);
            environmentVariables.Add("Ocularr_WorkFile_ComicInfo_Inkers", workFile.MediaInfo.Inkers ?? string.Empty);
            environmentVariables.Add("Ocularr_WorkFile_ComicInfo_Letterers", workFile.MediaInfo.Letterers ?? string.Empty);
            environmentVariables.Add("Ocularr_WorkFile_ComicInfo_CoverArtists", workFile.MediaInfo.CoverArtists ?? string.Empty);
            environmentVariables.Add("Ocularr_WorkFile_ComicInfo_Translators", workFile.MediaInfo.Translators ?? string.Empty);
            environmentVariables.Add("Ocularr_WorkFile_ComicInfo_ContentRating", workFile.MediaInfo.ContentRating ?? string.Empty);
            environmentVariables.Add("Ocularr_WorkFile_ComicInfo_StoryArc", workFile.MediaInfo.StoryArc ?? string.Empty);
            environmentVariables.Add("Ocularr_WorkFile_ComicInfo_IsRightToLeft", workFile.MediaInfo.IsRightToLeft.ToString());
            environmentVariables.Add("Ocularr_WorkFile_ComicInfo_IsUpscaled", workFile.MediaInfo.IsUpscaled.ToString());
            environmentVariables.Add("Ocularr_WorkFile_ComicInfo_IsWebtoon", workFile.MediaInfo.IsWebtoon.ToString());
            environmentVariables.Add("Ocularr_WorkFile_ComicInfo_IsCoverToCover", workFile.MediaInfo.IsCoverToCover.ToString());
            environmentVariables.Add("Ocularr_WorkFile_ComicInfo_QualitySource", workFile.MediaInfo.QualitySource.ToString());
            environmentVariables.Add("Ocularr_WorkFile_CustomFormat", string.Join("|", message.ChapterInfo.CustomFormats));
            environmentVariables.Add("Ocularr_WorkFile_CustomFormatScore", message.ChapterInfo.CustomFormatScore.ToString());
            environmentVariables.Add("Ocularr_Release_Indexer", message.Release?.Indexer);
            environmentVariables.Add("Ocularr_Release_Size", message.Release?.Size.ToString());
            environmentVariables.Add("Ocularr_Release_Title", message.Release?.Title);
            environmentVariables.Add("Ocularr_Release_ReleaseType", message.Release?.ReleaseType.ToString() ?? string.Empty);

            if (message.OldFiles.Any())
            {
                environmentVariables.Add("Ocularr_DeletedRelativePaths", string.Join("|", message.OldFiles.Select(e => e.WorkFile.RelativePath)));
                environmentVariables.Add("Ocularr_DeletedPaths", string.Join("|", message.OldFiles.Select(e => Path.Combine(series.Path, e.WorkFile.RelativePath))));
                environmentVariables.Add("Ocularr_DeletedDateAdded", string.Join("|", message.OldFiles.Select(e => e.WorkFile.DateAdded)));
                environmentVariables.Add("Ocularr_DeletedRecycleBinPaths", string.Join("|", message.OldFiles.Select(e => e.RecycleBinPath ?? string.Empty)));
            }

            ExecuteScript(environmentVariables);
        }

        public override void OnImportComplete(ImportCompleteMessage message)
        {
            var series = message.Series;
            var chapters = message.Works;
            var workFiles = message.WorkFiles;
            var sourcePath = message.SourcePath;
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "Download");
            AddSeriesVariables(environmentVariables, series);

            environmentVariables.Add("Ocularr_WorkFile_Ids", string.Join("|", workFiles.Select(f => f.Id)));
            environmentVariables.Add("Ocularr_WorkFile_Count", message.WorkFiles.Count.ToString());
            environmentVariables.Add("Ocularr_WorkFile_RelativePaths", string.Join("|", workFiles.Select(f => f.RelativePath)));
            environmentVariables.Add("Ocularr_WorkFile_Paths", string.Join("|", workFiles.Select(f => Path.Combine(series.Path, f.RelativePath))));
            environmentVariables.Add("Ocularr_WorkFile_WorkIds", string.Join(",", chapters.Select(e => e.Id)));
            environmentVariables.Add("Ocularr_WorkFile_VolumeNumber", chapters.First().VolumeNumber.ToString());
            environmentVariables.Add("Ocularr_WorkFile_WorkNumbers", string.Join(",", chapters.Select(e => e.Number)));
            environmentVariables.Add("Ocularr_WorkFile_WorkReleaseDates", string.Join(",", chapters.Select(e => e.ReleaseDate)));
            environmentVariables.Add("Ocularr_WorkFile_WorkReleaseDatesUtc", string.Join(",", chapters.Select(e => e.ReleaseDateUtc)));
            environmentVariables.Add("Ocularr_WorkFile_WorkTitles", string.Join("|", chapters.Select(e => e.Title)));
            environmentVariables.Add("Ocularr_WorkFile_WorkOverviews", string.Join("|", chapters.Select(e => e.Overview)));
            environmentVariables.Add("Ocularr_WorkFile_Qualities", string.Join("|", workFiles.Select(f => f.Quality.Quality.Name)));
            environmentVariables.Add("Ocularr_WorkFile_QualityVersions", string.Join("|", workFiles.Select(f => f.Quality.Revision.Version)));
            environmentVariables.Add("Ocularr_WorkFile_ReleaseGroups", string.Join("|", workFiles.Select(f => f.ReleaseGroup)));
            environmentVariables.Add("Ocularr_WorkFile_SceneNames", string.Join("|", workFiles.Select(f => f.SceneName)));
            environmentVariables.Add("Ocularr_Download_Client", message.DownloadClientInfo?.Name ?? string.Empty);
            environmentVariables.Add("Ocularr_Download_Client_Type", message.DownloadClientInfo?.Type ?? string.Empty);
            environmentVariables.Add("Ocularr_Download_Id", message.DownloadId ?? string.Empty);
            environmentVariables.Add("Ocularr_Release_Group", message.ReleaseGroup ?? string.Empty);
            environmentVariables.Add("Ocularr_Release_Quality", message.ReleaseQuality.Quality.Name);
            environmentVariables.Add("Ocularr_Release_QualityVersion", message.ReleaseQuality.Revision.Version.ToString());
            environmentVariables.Add("Ocularr_Release_Indexer", message.Release?.Indexer ?? string.Empty);
            environmentVariables.Add("Ocularr_Release_Size", message.Release?.Size.ToString() ?? string.Empty);
            environmentVariables.Add("Ocularr_Release_Title", message.Release?.Title ?? string.Empty);

            // Prefer the release type from the release, otherwise use the first imported file (useful for untracked manual imports)
            environmentVariables.Add("Ocularr_Release_ReleaseType", message.Release == null ? message.WorkFiles.First().ReleaseType.ToString() : message.Release.ReleaseType.ToString());
            environmentVariables.Add("Ocularr_SourcePath", sourcePath);
            environmentVariables.Add("Ocularr_SourceFolder", Path.GetDirectoryName(sourcePath));
            environmentVariables.Add("Ocularr_DestinationPath", message.DestinationPath);
            environmentVariables.Add("Ocularr_DestinationFolder", Path.GetDirectoryName(message.DestinationPath));

            ExecuteScript(environmentVariables);
        }

        public override void OnRename(Series series, List<RenamedWorkFile> renamedFiles)
        {
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "Rename");
            AddSeriesVariables(environmentVariables, series);

            environmentVariables.Add("Ocularr_WorkFile_Ids", string.Join(",", renamedFiles.Select(e => e.WorkFile.Id)));
            environmentVariables.Add("Ocularr_WorkFile_RelativePaths", string.Join("|", renamedFiles.Select(e => e.WorkFile.RelativePath)));
            environmentVariables.Add("Ocularr_WorkFile_Paths", string.Join("|", renamedFiles.Select(e => Path.Combine(series.Path, e.WorkFile.RelativePath))));
            environmentVariables.Add("Ocularr_WorkFile_PreviousRelativePaths", string.Join("|", renamedFiles.Select(e => e.PreviousRelativePath)));
            environmentVariables.Add("Ocularr_WorkFile_PreviousPaths", string.Join("|", renamedFiles.Select(e => e.PreviousPath)));

            ExecuteScript(environmentVariables);
        }

        public override void OnWorkFileDelete(ChapterDeleteMessage deleteMessage)
        {
            var series = deleteMessage.Series;
            var workFile = deleteMessage.WorkFile;

            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "WorkFileDelete");
            AddSeriesVariables(environmentVariables, series);
            environmentVariables.Add("Ocularr_WorkFile_DeleteReason", deleteMessage.Reason.ToString());

            environmentVariables.Add("Ocularr_WorkFile_Id", workFile.Id.ToString());
            environmentVariables.Add("Ocularr_WorkFile_WorkCount", workFile.Works.Value.Count.ToString());
            environmentVariables.Add("Ocularr_WorkFile_RelativePath", workFile.RelativePath);
            environmentVariables.Add("Ocularr_WorkFile_Path", Path.Combine(series.Path, workFile.RelativePath));
            environmentVariables.Add("Ocularr_WorkFile_WorkIds", string.Join(",", workFile.Works.Value.Select(e => e.Id)));
            environmentVariables.Add("Ocularr_WorkFile_VolumeNumber", workFile.VolumeNumber.ToString());
            environmentVariables.Add("Ocularr_WorkFile_WorkNumbers", string.Join(",", workFile.Works.Value.Select(e => e.Number)));
            environmentVariables.Add("Ocularr_WorkFile_WorkReleaseDates", string.Join(",", workFile.Works.Value.Select(e => e.ReleaseDate)));
            environmentVariables.Add("Ocularr_WorkFile_WorkReleaseDatesUtc", string.Join(",", workFile.Works.Value.Select(e => e.ReleaseDateUtc)));
            environmentVariables.Add("Ocularr_WorkFile_WorkTitles", string.Join("|", workFile.Works.Value.Select(e => e.Title)));
            environmentVariables.Add("Ocularr_WorkFile_WorkOverviews", string.Join("|", workFile.Works.Value.Select(e => e.Overview)));
            environmentVariables.Add("Ocularr_WorkFile_Quality", workFile.Quality.Quality.Name);
            environmentVariables.Add("Ocularr_WorkFile_QualityVersion", workFile.Quality.Revision.Version.ToString());
            environmentVariables.Add("Ocularr_WorkFile_ReleaseGroup", workFile.ReleaseGroup ?? string.Empty);
            environmentVariables.Add("Ocularr_WorkFile_SceneName", workFile.SceneName ?? string.Empty);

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
            environmentVariables.Add("Ocularr_Series_DeletedFiles", deleteMessage.DeletedFiles.ToString());

            ExecuteScript(environmentVariables);
        }

        public override void OnHealthIssue(HealthCheck.HealthCheck healthCheck)
        {
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "HealthIssue");

            environmentVariables.Add("Ocularr_Health_Issue_Level", Enum.GetName(typeof(HealthCheckResult), healthCheck.Type));
            environmentVariables.Add("Ocularr_Health_Issue_Message", healthCheck.Message);
            environmentVariables.Add("Ocularr_Health_Issue_Type", healthCheck.Source.Name);
            environmentVariables.Add("Ocularr_Health_Issue_Wiki", healthCheck.WikiUrl.ToString() ?? string.Empty);

            ExecuteScript(environmentVariables);
        }

        public override void OnHealthRestored(HealthCheck.HealthCheck previousCheck)
        {
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "HealthRestored");

            environmentVariables.Add("Ocularr_Health_Restored_Level", Enum.GetName(typeof(HealthCheckResult), previousCheck.Type));
            environmentVariables.Add("Ocularr_Health_Restored_Message", previousCheck.Message);
            environmentVariables.Add("Ocularr_Health_Restored_Type", previousCheck.Source.Name);
            environmentVariables.Add("Ocularr_Health_Restored_Wiki", previousCheck.WikiUrl.ToString() ?? string.Empty);

            ExecuteScript(environmentVariables);
        }

        public override void OnApplicationUpdate(ApplicationUpdateMessage updateMessage)
        {
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "ApplicationUpdate");

            environmentVariables.Add("Ocularr_Update_Message", updateMessage.Message);
            environmentVariables.Add("Ocularr_Update_NewVersion", updateMessage.NewVersion.ToString());
            environmentVariables.Add("Ocularr_Update_PreviousVersion", updateMessage.PreviousVersion.ToString());

            ExecuteScript(environmentVariables);
        }

        public override void OnManualInteractionRequired(ManualInteractionRequiredMessage message)
        {
            var series = message.Series;
            var environmentVariables = new StringDictionary();

            AddInstanceVariables(environmentVariables, "ManualInteractionRequired");

            AddSeriesVariables(environmentVariables, series);

            environmentVariables.Add("Ocularr_Download_Client", message.DownloadClientInfo?.Name ?? string.Empty);
            environmentVariables.Add("Ocularr_Download_Client_Type", message.DownloadClientInfo?.Type ?? string.Empty);
            environmentVariables.Add("Ocularr_Download_Id", message.DownloadId ?? string.Empty);
            environmentVariables.Add("Ocularr_Download_Size", message.TrackedDownload.DownloadItem?.TotalSize.ToString() ?? string.Empty);
            environmentVariables.Add("Ocularr_Download_Title", message.TrackedDownload.DownloadItem?.Title ?? string.Empty);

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
                    environmentVariables.Add("Ocularr_EventType", "Test");
                    environmentVariables.Add("Ocularr_InstanceName", _configFileProvider.InstanceName);
                    environmentVariables.Add("Ocularr_ApplicationUrl", _configService.ApplicationUrl);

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
            environmentVariables.Add("Ocularr_EventType", eventType);
            environmentVariables.Add("Ocularr_InstanceName", _configFileProvider.InstanceName);
            environmentVariables.Add("Ocularr_ApplicationUrl", _configService.ApplicationUrl);
        }

        private void AddSeriesVariables(StringDictionary environmentVariables, Series series)
        {
            if (series == null)
            {
                return;
            }

            environmentVariables.Add("Ocularr_Series_Id", series.Id.ToString());
            environmentVariables.Add("Ocularr_Series_Title", series.Title);
            environmentVariables.Add("Ocularr_Series_TitleSlug", series.TitleSlug);
            environmentVariables.Add("Ocularr_Series_Path", series.Path);
            environmentVariables.Add("Ocularr_Series_GutterId", series.ForeignSeriesId.ToString());

            foreach (var link in _seriesExternalLinkService.GetBySeriesId(series.Id).GroupBy(l => l.Name).Select(g => g.First()))
            {
                environmentVariables.Add($"Ocularr_Series_{link.Name}Id", link.ExternalId);
            }

            environmentVariables.Add("Ocularr_Series_Type", series.SeriesType.ToString());
            environmentVariables.Add("Ocularr_Series_Ordering", series.Ordering.ToString());
            environmentVariables.Add("Ocularr_Series_Year", series.Year.ToString());
            environmentVariables.Add("Ocularr_Series_OriginalCountry", series.OriginalCountry);
            environmentVariables.Add("Ocularr_Series_OriginalLanguage", IsoLanguages.Get(series.OriginalLanguage).ThreeLetterCode);
            environmentVariables.Add("Ocularr_Series_Genres", string.Join("|", series.Genres));
            environmentVariables.Add("Ocularr_Series_Tags", string.Join("|", GetTagLabels(series)));
        }
    }
}
