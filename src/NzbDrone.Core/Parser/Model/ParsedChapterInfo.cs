using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.Parser.Model
{
    public class ParsedChapterInfo
    {
        public string ReleaseTitle { get; set; }
        public string SeriesTitle { get; set; }
        public SeriesTitleInfo SeriesTitleInfo { get; set; }
        public QualityModel Quality { get; set; }
        public int[] VolumeNumbers { get; set; } = [];

        // TODO: Remove this once `VolumeNumbers` replaces `VolumeNumber`
        [JsonPropertyOrder(-1)]
        public int? VolumeNumber
        {
            get => VolumeNumbers.Length > 0 ? VolumeNumbers[0] : null;
            set => VolumeNumbers = value.HasValue ? [value.Value] : [];
        }

        public int[] ChapterNumbers { get; set; }
        public int[] AbsoluteChapterNumbers { get; set; }
        public decimal[] SpecialAbsoluteChapterNumbers { get; set; }
        public string ReleaseDate { get; set; }
        public List<Language> Languages { get; set; }
        public bool FullVolume { get; set; }
        public bool IsPartialVolume { get; set; }
        public bool IsMultiVolume => VolumeNumbers.Length > 1;
        public bool IsVolumeExtra { get; set; }
        public bool IsVolumeTitle { get; set; }
        public bool IsSplitChapter { get; set; }
        public bool IsMiniSeries { get; set; }
        public bool Special { get; set; }
        public string ReleaseGroup { get; set; }
        public string ReleaseHash { get; set; }
        public int VolumePart { get; set; }
        public string ReleaseTokens { get; set; }
        public int? DailyPart { get; set; }

        public ParsedChapterInfo()
        {
            ChapterNumbers = Array.Empty<int>();
            AbsoluteChapterNumbers = Array.Empty<int>();
            SpecialAbsoluteChapterNumbers = Array.Empty<decimal>();
            Languages = new List<Language>();
        }

        public bool IsDaily
        {
            get
            {
                return !string.IsNullOrWhiteSpace(ReleaseDate);
            }

            private set
            {
            }
        }

        public bool IsAbsoluteNumbering
        {
            get
            {
                return AbsoluteChapterNumbers.Any();
            }

            private set
            {
            }
        }

        public bool IsPossibleSpecialChapter
        {
            get
            {
                return ((ReleaseDate.IsNullOrWhiteSpace() &&
                       SeriesTitle.IsNullOrWhiteSpace() &&
                       (ChapterNumbers.Length == 0 || VolumeNumber == 0)) || (!SeriesTitle.IsNullOrWhiteSpace() && Special)) ||
                       (ChapterNumbers.Length == 1 && ChapterNumbers[0] == 0);
            }

            private set
            {
            }
        }

        public bool IsPossibleSceneVolumeSpecial
        {
            get
            {
                return VolumeNumber.HasValue && VolumeNumber != 0 && ChapterNumbers.Length == 1 && ChapterNumbers[0] == 0;
            }

            private set
            {
            }
        }

        public ReleaseType ReleaseType
        {
            get
            {
                if (ChapterNumbers.Length > 1 || AbsoluteChapterNumbers.Length > 1)
                {
                    return Model.ReleaseType.MultiChapter;
                }

                if (ChapterNumbers.Length == 1 || AbsoluteChapterNumbers.Length == 1)
                {
                    return Model.ReleaseType.SingleChapter;
                }

                if (FullVolume)
                {
                    return Model.ReleaseType.VolumePack;
                }

                return Model.ReleaseType.Unknown;
            }
        }

        public override string ToString()
        {
            var chapterString = "[Unknown Chapter]";

            if (IsDaily && ChapterNumbers.Empty())
            {
                chapterString = string.Format("{0}", ReleaseDate);
            }
            else if (FullVolume)
            {
                if (IsMultiVolume)
                {
                    chapterString = string.Format("Volume {0:00}-{1:00}", VolumeNumbers.First(), VolumeNumbers.Last());
                }
                else
                {
                    chapterString = VolumeNumber.HasValue ? string.Format("Volume {0:00}", VolumeNumber) : "[Unknown Volume]";
                }
            }
            else if (ChapterNumbers != null && ChapterNumbers.Any())
            {
                chapterString = string.Format("S{0:00}E{1}", VolumeNumber, string.Join("-", ChapterNumbers.Select(c => c.ToString("00"))));
            }
            else if (AbsoluteChapterNumbers != null && AbsoluteChapterNumbers.Any())
            {
                chapterString = string.Format("{0}", string.Join("-", AbsoluteChapterNumbers.Select(c => c.ToString("000"))));
            }
            else if (Special)
            {
                if (VolumeNumber.HasValue && VolumeNumber != 0)
                {
                    chapterString = string.Format("[Unknown Volume {0:00} Special]", VolumeNumber);
                }
                else
                {
                    chapterString = "[Unknown Special]";
                }
            }

            return string.Format("{0} - {1} {2}", SeriesTitle, chapterString, Quality);
        }
    }
}
