using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;

namespace NzbDrone.Core.Notifications.Webhook
{
    public class WebhookChapterFileMediaInfo
    {
        public WebhookChapterFileMediaInfo()
        {
        }

        public WebhookChapterFileMediaInfo(ChapterFile chapterFile)
        {
            AudioChannels = MediaInfoFormatter.FormatAudioChannels(chapterFile.MediaInfo.PrimaryAudioStream);
            AudioCodec = MediaInfoFormatter.FormatAudioCodec(chapterFile.MediaInfo.PrimaryAudioStream, chapterFile.SceneName);
            AudioLanguages = chapterFile.MediaInfo.AudioStreams?.Select(l => l.Language).Distinct().ToList();
            Height = chapterFile.MediaInfo.Height;
            Width = chapterFile.MediaInfo.Width;
            Subtitles = chapterFile.MediaInfo.SubtitleStreams?.Select(l => l.Language).Distinct().ToList();
            VideoCodec = MediaInfoFormatter.FormatVideoCodec(chapterFile.MediaInfo, chapterFile.SceneName);
            VideoDynamicRange = MediaInfoFormatter.FormatVideoDynamicRange(chapterFile.MediaInfo);
            VideoDynamicRangeType = MediaInfoFormatter.FormatVideoDynamicRangeType(chapterFile.MediaInfo);
        }

        public decimal AudioChannels { get; set; }
        public string AudioCodec { get; set; }
        public List<string> AudioLanguages { get; set; }
        public int Height { get; set; }
        public int Width { get; set; }
        public List<string> Subtitles { get; set; }
        public string VideoCodec { get; set; }
        public string VideoDynamicRange { get; set; }
        public string VideoDynamicRangeType { get; set; }
    }
}
