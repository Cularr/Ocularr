using System;
using System.Collections.Generic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookWorkFile
    {
        public WebhookWorkFile()
        {
        }

        public WebhookWorkFile(WorkFile workFile)
        {
            Id = workFile.Id;
            RelativePath = workFile.RelativePath;
            Path = System.IO.Path.Combine(workFile.Series.Value.Path, workFile.RelativePath);
            Quality = workFile.Quality.Quality.Name;
            QualityVersion = workFile.Quality.Revision.Version;
            ReleaseGroup = workFile.ReleaseGroup;
            SceneName = workFile.SceneName;
            Size = workFile.Size;
            DateAdded = workFile.DateAdded;
            Languages = workFile.Languages;

            if (workFile.MediaInfo != null)
            {
                MediaInfo = new WebhookWorkFileMediaInfo(workFile);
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
        public WebhookWorkFileMediaInfo MediaInfo { get; set; }
        public string SourcePath { get; set; }
        public string RecycleBinPath { get; set; }
    }
}
