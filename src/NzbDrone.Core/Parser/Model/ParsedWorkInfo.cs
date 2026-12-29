using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Parser.Model
{
    public class ParsedWorkInfo
    {
        public string ReleaseTitle { get; set; }
        public string SeriesTitle { get; set; }
        public SeriesTitleInfo SeriesTitleInfo { get; set; }
        public QualityModel Quality { get; set; }
        public List<int> VolumeNumbers { get; set; } = [];
        public decimal[] ChapterNumbers { get; set; }
        public decimal[] AbsoluteChapterNumbers { get; set; }
        public decimal[] PackChapterNumbers { get; set; }
        public string IssueLabel { get; set; }
        public int? WorkId { get; set; }
        public List<string> Isbns { get; set; } = [];
        public Language FallbackLanguage { get; set; }
        public string ReleaseDate { get; set; }
        public int? CoverYear { get; set; }
        public List<Language> Languages { get; set; }
        public bool FullVolume { get; set; }
        public bool IsPartialVolume { get; set; }
        public bool IsMultiVolume => VolumeNumbers.Count > 1;
        public bool IsVolumeExtra { get; set; }
        public bool IsVolumeTitle { get; set; }
        public bool CollectedEdition { get; set; }
        public bool ColoredEdition { get; set; }
        public TranslationType TranslationType { get; set; }
        public bool Upscaled { get; set; }
        public bool Webtoon { get; set; }
        public bool CoverToCover { get; set; }
        public bool Edited { get; set; }
        public bool IsChapterPart { get; set; }
        public bool IsDecimalChapterPart { get; set; }
        public int? ChapterPartNumber => IsChapterPart ? ChapterPart : null;
        public bool IsMiniSeries { get; set; }
        public bool Special { get; set; }
        public bool NumberedSpecial { get; set; }
        public string ReleaseGroup { get; set; }
        public string Publisher { get; set; }
        public string ReleaseHash { get; set; }
        public int VolumePart { get; set; }
        public string ReleaseTokens { get; set; }
        public int? DailyPart { get; set; }
        public int? RunNumber { get; set; }

        public int? ChapterPart { get; set; }
        public int? ChapterPartTotal { get; set; }

        public ParsedWorkInfo()
        {
            ChapterNumbers = Array.Empty<decimal>();
            AbsoluteChapterNumbers = Array.Empty<decimal>();
            PackChapterNumbers = Array.Empty<decimal>();
            Languages = new List<Language>();
        }

        public bool IsChronological
        {
            get
            {
                return !string.IsNullOrWhiteSpace(ReleaseDate);
            }

            private set
            {
            }
        }

        public int? IssueYear
        {
            get
            {
                var volumeYear = VolumeNumbers.FirstOrDefault() >= 1000 ? VolumeNumbers.First() : (int?)null;
                var title = SeriesTitleInfo?.Title?.TrimEnd() ?? string.Empty;
                var yearText = SeriesTitleInfo?.Year > 0 ? SeriesTitleInfo.Year.ToString(CultureInfo.InvariantCulture) : null;
                var titleYear = yearText != null && title.Length > yearText.Length && title.EndsWith(yearText, StringComparison.Ordinal) && " ._-".Contains(title[^(yearText.Length + 1)]) ? SeriesTitleInfo.Year : (int?)null;

                return CoverYear ?? volumeYear ?? titleYear;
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
                return !NumberedSpecial && (((ReleaseDate.IsNullOrWhiteSpace() &&
                       SeriesTitle.IsNullOrWhiteSpace() &&
                       (ChapterNumbers.Length == 0 || VolumeNumbers.FirstOrDefault(-1) == 0)) || (!SeriesTitle.IsNullOrWhiteSpace() && Special)) ||
                       (ChapterNumbers.Length == 1 && ChapterNumbers[0] == 0));
            }

            private set
            {
            }
        }

        public bool IsPossibleSceneVolumeSpecial
        {
            get
            {
                return VolumeNumbers.FirstOrDefault() != 0 && ChapterNumbers.Length == 1 && ChapterNumbers[0] == 0;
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

                if (ChapterNumbers.Length == 1 || AbsoluteChapterNumbers.Length == 1 || ((IssueLabel.IsNotNullOrWhiteSpace() || WorkId.HasValue) && !FullVolume))
                {
                    return Model.ReleaseType.SingleChapter;
                }

                if (FullVolume)
                {
                    return IsMultiVolume ? Model.ReleaseType.MultiVolumePack : Model.ReleaseType.VolumePack;
                }

                return Model.ReleaseType.Unknown;
            }
        }

        public bool PackSpans(decimal chapter) => PackChapterNumbers.Any() && chapter >= PackChapterNumbers.First() && chapter <= PackChapterNumbers.Last();

        public List<decimal> GetTagNumbers()
        {
            var numbers = AbsoluteChapterNumbers.Concat(ChapterNumbers ?? []).ToList();
            numbers.AddRange(GetChapterPartNumbers(numbers));

            return numbers;
        }

        public List<decimal> GetMappedNumbers(IEnumerable<decimal> numbers, IReadOnlyCollection<Work> works)
        {
            var list = numbers.ToList();

            if (!IsTakenByWork(works))
            {
                return list;
            }

            var mapped = works.First().Kind == WorkKind.PartialChapter ? list.ToList() : new List<decimal>();
            mapped.AddRange(GetChapterPartNumbers(list));

            return mapped;
        }

        public List<decimal> GetChapterPartNumbers(IEnumerable<decimal> numbers)
        {
            return IsChapterPart && ChapterPart is >= 1 and <= 9 ? numbers.Select(n => n + (ChapterPart.Value / 10m)).ToList() : [];
        }

        public bool IsTakenByWork(IReadOnlyCollection<Work> works)
        {
            return works?.Count == 1 && GetChapterPartNumbers(AbsoluteChapterNumbers.Concat(ChapterNumbers ?? [])).Any(works.First().MatchesNumber);
        }

        public bool IsOtherChapterPart(ParsedWorkInfo other) => ChapterPartNumber != null && other?.ChapterPartNumber != null && ChapterPartNumber != other.ChapterPartNumber;

        public bool IsSameChapterPartSource(ParsedWorkInfo other) =>
            (ReleaseGroup.IsNullOrWhiteSpace() || other.ReleaseGroup.IsNullOrWhiteSpace() || ReleaseGroup.Equals(other.ReleaseGroup, StringComparison.OrdinalIgnoreCase)) &&
            (!ChapterPartTotal.HasValue || !other.ChapterPartTotal.HasValue || ChapterPartTotal == other.ChapterPartTotal);

        public ParsedWorkInfo WithEditionEvidenceOf(ParsedWorkInfo other)
        {
            var takesLanguages = !HasKnownLanguage(Languages) && HasKnownLanguage(other?.Languages);
            var takesQuality = Quality?.SourceDetectionSource != QualityDetectionSource.Name && other?.Quality?.SourceDetectionSource == QualityDetectionSource.Name;

            if (other == null || (other.Isbns.Empty() && other.FallbackLanguage == null && !takesLanguages && !takesQuality))
            {
                return this;
            }

            var copy = (ParsedWorkInfo)MemberwiseClone();
            copy.Isbns = other.Isbns.Any() ? other.Isbns : Isbns;
            copy.FallbackLanguage = other.FallbackLanguage ?? FallbackLanguage;
            copy.Languages = takesLanguages ? other.Languages : Languages;
            copy.Quality = takesQuality ? other.Quality : Quality;

            return copy;
        }

        public override string ToString()
        {
            var chapterString = "[Unknown Chapter]";

            if (IsChronological && ChapterNumbers.Empty())
            {
                chapterString = string.Format("{0}", ReleaseDate);
            }
            else if (FullVolume)
            {
                chapterString = VolumeNumbers.Any() ? VolumeNumbersFormatter.Format(VolumeNumbers, "00") : "[Unknown Volume]";
            }
            else if (ChapterNumbers != null && ChapterNumbers.Any())
            {
                chapterString = string.Format("V{0:00}C{1}", VolumeNumbers.FirstOrDefault(), string.Join("-", ChapterNumbers.Select(c => c.ToString("00"))));
            }
            else if (AbsoluteChapterNumbers != null && AbsoluteChapterNumbers.Any())
            {
                chapterString = string.Format("{0}", string.Join("-", AbsoluteChapterNumbers.Select(c => c.ToString("000"))));
            }
            else if (IssueLabel.IsNotNullOrWhiteSpace())
            {
                chapterString = $"#{IssueLabel}";
            }
            else if (Special)
            {
                if (VolumeNumbers.FirstOrDefault() != 0)
                {
                    chapterString = string.Format("[Unknown Volume {0:00} Special]", VolumeNumbers.First());
                }
                else
                {
                    chapterString = "[Unknown Special]";
                }
            }

            return string.Format("{0} - {1} {2}", SeriesTitle, chapterString, Quality);
        }

        private static bool HasKnownLanguage(List<Language> languages) => languages?.Any(l => l != Language.Unknown) == true;
    }
}
