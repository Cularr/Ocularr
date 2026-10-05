using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.Qualities;
using Ocularr.Http.REST;

namespace Ocularr.Api.V5.Settings;

public class MediaManagementSettingsResource : RestResource
{
    public bool AutoUnmonitorPreviouslyDownloadedChapters { get; set; }
    public string? RecycleBin { get; set; }
    public int? RecycleBinCleanupDays { get; set; }
    public ProperDownloadTypes DownloadPropersAndRepacks { get; set; }
    public bool CreateEmptySeriesFolders { get; set; }
    public bool DeleteEmptyFolders { get; set; }
    public FileDateType FileDate { get; set; }
    public RescanAfterRefreshType RescanAfterRefresh { get; set; }

    public bool SetPermissionsLinux { get; set; }
    public string? ChmodFolder { get; set; }
    public string? ChownGroup { get; set; }

    public ChapterTitleRequiredType ChapterTitleRequired { get; set; }
    public bool SkipFreeSpaceCheckWhenGrabbing { get; set; }
    public bool SkipFreeSpaceCheckWhenImporting { get; set; }
    public int? MinimumFreeSpaceWhenImporting { get; set; }
    public bool CopyUsingHardlinks { get; set; }
    public bool UseScriptImport { get; set; }
    public string? ScriptImportPath { get; set; }
    public bool ImportExtraFiles { get; set; }
    public string? ExtraFileExtensions { get; set; }
    public bool EnableMediaInfo { get; set; }
    public WriteComicTagsType WriteComicTags { get; set; }
    public WriteComicTagsFormat WriteComicTagsFormat { get; set; }
    public bool ScrubComicTags { get; set; }
    public bool ConvertToCbz { get; set; }
    public string? UserRejectedExtensions { get; set; }
    public VolumePackUpgradeType VolumePackUpgrade { get; set; }
    public double? VolumePackUpgradeThreshold { get; set; }
}

public static class MediaManagementConfigResourceMapper
{
    public static MediaManagementSettingsResource ToResource(IConfigService model)
    {
        return new MediaManagementSettingsResource
        {
            AutoUnmonitorPreviouslyDownloadedChapters = model.AutoUnmonitorPreviouslyDownloadedChapters,
            RecycleBin = model.RecycleBin,
            RecycleBinCleanupDays = model.RecycleBinCleanupDays,
            DownloadPropersAndRepacks = model.DownloadPropersAndRepacks,
            CreateEmptySeriesFolders = model.CreateEmptySeriesFolders,
            DeleteEmptyFolders = model.DeleteEmptyFolders,
            FileDate = model.FileDate,
            RescanAfterRefresh = model.RescanAfterRefresh,

            SetPermissionsLinux = model.SetPermissionsLinux,
            ChmodFolder = model.ChmodFolder,
            ChownGroup = model.ChownGroup,

            ChapterTitleRequired = model.ChapterTitleRequired,
            SkipFreeSpaceCheckWhenImporting = model.SkipFreeSpaceCheckWhenImporting,
            SkipFreeSpaceCheckWhenGrabbing = model.SkipFreeSpaceCheckWhenGrabbing,
            MinimumFreeSpaceWhenImporting = model.MinimumFreeSpaceWhenImporting,
            CopyUsingHardlinks = model.CopyUsingHardlinks,
            UseScriptImport = model.UseScriptImport,
            ScriptImportPath = model.ScriptImportPath,
            ImportExtraFiles = model.ImportExtraFiles,
            ExtraFileExtensions = model.ExtraFileExtensions,
            EnableMediaInfo = model.EnableMediaInfo,
            WriteComicTags = model.WriteComicTags,
            WriteComicTagsFormat = model.WriteComicTagsFormat,
            ScrubComicTags = model.ScrubComicTags,
            ConvertToCbz = model.ConvertToCbz,
            UserRejectedExtensions = model.UserRejectedExtensions,
            VolumePackUpgrade = model.VolumePackUpgrade,
            VolumePackUpgradeThreshold = model.VolumePackUpgradeThreshold
        };
    }
}
