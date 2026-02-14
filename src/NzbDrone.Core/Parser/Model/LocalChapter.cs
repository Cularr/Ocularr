using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Download;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.Parser.Model
{
    public class LocalChapter
    {
        public string Path { get; set; }
        public long Size { get; set; }
        public ParsedChapterInfo FileChapterInfo { get; set; }
        public ParsedChapterInfo DownloadClientChapterInfo { get; set; }
        public DownloadClientItem DownloadItem { get; set; }
        public ParsedChapterInfo FolderChapterInfo { get; set; }
        public Series Series { get; set; }
        public List<Chapter> Chapters { get; set; } = [];
        public List<DeletedChapterFile> OldFiles { get; set; }
        public QualityModel Quality { get; set; }
        public List<Language> Languages { get; set; } = [];
        public IndexerFlags IndexerFlags { get; set; }
        public ReleaseType ReleaseType { get; set; }
        public ComicMediaInfoModel MediaInfo { get; set; }
        public bool ExistingFile { get; set; }
        public bool SceneSource { get; set; }
        public string ReleaseGroup { get; set; }
        public string ReleaseHash { get; set; }
        public string SceneName { get; set; }
        public bool OtherMediaFiles { get; set; }
        public List<CustomFormat> CustomFormats { get; set; } = [];
        public int CustomFormatScore { get; set; }
        public List<CustomFormat> OriginalFileNameCustomFormats { get; set; } = [];
        public int OriginalFileNameCustomFormatScore { get; set; }
        public GrabbedReleaseInfo Release { get; set; }
        public bool ScriptImported { get; set; }
        public string FileNameBeforeRename { get; set; }
        public string FileNameUsedForCustomFormatCalculation { get; set; }
        public bool ShouldImportExtras { get; set; }
        public List<string> PossibleExtraFiles { get; set; }
        public SubtitleTitleInfo SubtitleInfo { get; set; }

        public int VolumeNumber
        {
            get
            {
                var volumes = Chapters.Select(c => c.VolumeNumber).Distinct().ToList();

                if (volumes.Empty())
                {
                    throw new InvalidVolumeException("Expected one volume, but found none");
                }

                if (volumes.Count > 1)
                {
                    throw new InvalidVolumeException("Expected one volume, but found {0} ({1})", volumes.Count, string.Join(", ", volumes));
                }

                return volumes.Single();
            }
        }

        public bool IsSpecial => VolumeNumber == 0;

        public override string ToString()
        {
            return Path;
        }

        public string GetSceneOrFileName()
        {
            if (SceneName.IsNotNullOrWhiteSpace())
            {
                return SceneName;
            }

            if (Path.IsNotNullOrWhiteSpace())
            {
                return System.IO.Path.GetFileNameWithoutExtension(Path);
            }

            return string.Empty;
        }

        public ChapterFile ToChapterFile()
        {
            var chapterFile = new ChapterFile
            {
                DateAdded = DateTime.UtcNow,
                SeriesId = Series.Id,
                Path = Path.CleanFilePath(),
                Quality = Quality,
                MediaInfo = MediaInfo,
                Series = Series,
                VolumeNumber = VolumeNumber,
                Chapters = Chapters,
                ReleaseGroup = ReleaseGroup,
                ReleaseHash = ReleaseHash,
                Languages = Languages,
                IndexerFlags = IndexerFlags,
                ReleaseType = ReleaseType,
                SceneName = SceneName,
                OriginalFilePath = GetOriginalFilePath()
            };

            if (Series.Path.IsParentPath(chapterFile.Path))
            {
                chapterFile.RelativePath = Series.Path.GetRelativePath(Path.CleanFilePath());
            }

            if (chapterFile.ReleaseType == ReleaseType.Unknown)
            {
                chapterFile.ReleaseType = DownloadClientChapterInfo?.ReleaseType ??
                                          FolderChapterInfo?.ReleaseType ??
                                          FileChapterInfo?.ReleaseType ??
                                          ReleaseType.Unknown;
            }

            return chapterFile;
        }

        private string GetOriginalFilePath()
        {
            if (FolderChapterInfo != null)
            {
                var folderPath = Path.GetAncestorPath(FolderChapterInfo.ReleaseTitle);

                if (folderPath != null)
                {
                    return folderPath.GetParentPath().GetRelativePath(Path);
                }
            }

            var parentPath = Path.GetParentPath();
            var grandparentPath = parentPath.GetParentPath();

            if (grandparentPath != null)
            {
                return grandparentPath.GetRelativePath(Path);
            }

            return System.IO.Path.GetFileName(Path);
        }
    }
}
