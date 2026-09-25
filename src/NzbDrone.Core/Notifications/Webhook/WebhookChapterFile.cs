using System;
using System.Collections.Generic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookChapterFile
    {
        public WebhookChapterFile()
        {
        }

        public WebhookChapterFile(ChapterFile chapterFile)
        {
            Id = chapterFile.Id;
            RelativePath = chapterFile.RelativePath;
            Path = System.IO.Path.Combine(chapterFile.Series.Value.Path, chapterFile.RelativePath);
            Quality = chapterFile.Quality.Quality.Name;
            QualityVersion = chapterFile.Quality.Revision.Version;
            ReleaseGroup = chapterFile.ReleaseGroup;
            SceneName = chapterFile.SceneName;
            Size = chapterFile.Size;
            DateAdded = chapterFile.DateAdded;
            Languages = chapterFile.Languages;

            if (chapterFile.MediaInfo != null)
            {
                MediaInfo = new WebhookChapterFileMediaInfo(chapterFile);
            }
        }

        public int Id { get; set; }
        public string RelativePath { get; set; }
        public string Path { get; set; }
        public string Quality { get; set; }
        public int QualityVersion { get; set; }
        public string ReleaseGroup { get; set; }
        public string SceneName { get; set; }
        public long Size { get; set; }
        public DateTime DateAdded { get; set; }
        public List<Language> Languages { get; set; }
        public WebhookChapterFileMediaInfo MediaInfo { get; set; }
        public string SourcePath { get; set; }
        public string RecycleBinPath { get; set; }
    }
}
