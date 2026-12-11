using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Download;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Parser.Model
{
    public class LocalWork
    {
        public string Path { get; set; }
        public long Size { get; set; }
        public ParsedWorkInfo FileChapterInfo { get; set; }
        public ParsedWorkInfo DownloadClientChapterInfo { get; set; }
        public ParsedWorkInfo ChapterPartInfo => (FileChapterInfo ?? FolderChapterInfo ?? DownloadClientChapterInfo) is { } info && !info.IsTakenByWork(Works) ? info : null;
        public DownloadClientItem DownloadItem { get; set; }
        public ParsedWorkInfo FolderChapterInfo { get; set; }
        public Series Series { get; set; }
        public List<Work> Works { get; set; } = [];
        public SeriesWorks SeriesWorks { get; set; }
        public List<DeletedWorkFile> OldFiles { get; set; }
        public List<WorkFile> ReplacedCopies { get; set; } = [];
        public QualityModel Quality { get; set; }
        public List<Language> Languages { get; set; } = [];
        public bool LanguageDetected { get; set; }
        public Language FallbackLanguage { get; set; }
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
        public int? CompleteChapterPartSetTotal { get; set; }
        public List<string> PossibleExtraFiles { get; set; }
        public LocalWorkEvidence Evidence { get; set; }
        public LocalSeriesGroup SeriesMatch { get; set; }

        public int VolumeNumber
        {
            get
            {
                var volumes = Works.Select(c => c.VolumeNumber ?? 0).Distinct().ToList();

                if (volumes.Empty())
                {
                    throw new InvalidVolumeException("Expected one volume, but found none");
                }

                return volumes.Min();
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

        public WorkFile ToWorkFile()
        {
            var workFile = new WorkFile
            {
                DateAdded = DateTime.UtcNow,
                SeriesId = Series.Id,
                Path = Path.CleanFilePath(),
                Quality = Quality,
                MediaInfo = MediaInfo,
                Series = Series,
                VolumeNumber = VolumeNumber,
                Works = Works,
                ReleaseGroup = ReleaseGroup,
                ReleaseHash = ReleaseHash,
                Languages = Languages,
                LanguageDetected = LanguageDetected,
                IndexerFlags = IndexerFlags,
                ConsumerData = Evidence?.ConsumerData,
                ReleaseType = ReleaseType,
                SceneName = SceneName,
                OriginalFilePath = GetOriginalFilePath()
            };

            if (Series.Path.IsParentPath(workFile.Path))
            {
                workFile.RelativePath = Series.Path.GetRelativePath(Path.CleanFilePath());
            }

            if (workFile.ReleaseType == ReleaseType.Unknown)
            {
                workFile.ReleaseType = DownloadClientChapterInfo?.ReleaseType ??
                                          FolderChapterInfo?.ReleaseType ??
                                          FileChapterInfo?.ReleaseType ??
                                          ReleaseType.Unknown;
            }

            return workFile;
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
