using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser;

namespace NzbDrone.Core.Works
{
    public class Work : ModelBase, IComparable
    {
        public const string RELEASE_DATE_FORMAT = "yyyy-MM-dd";

        private static readonly Regex LabelSeparatorRegex = new(@"(?<=\d)[ ._-]+(?=\p{L})|(?<=\p{L})[ ._-]+(?=\d)", RegexOptions.Compiled);
        private static readonly Regex LabelLeadingZerosRegex = new(@"(?<![\d.])0+(?=\d)", RegexOptions.Compiled);

        public Work()
        {
            Images = new List<MediaCover.MediaCover>();
            Titles = new List<WorkTitle>();
        }

        public int SeriesId { get; set; }
        public Guid ForeignWorkId { get; set; }
        public WorkKind Kind { get; set; }
        public WorkCountType CountType { get; set; }
        public decimal? Number { get; set; }
        public string NumberLabel { get; set; }
        public int? VolumeNumber { get; set; }
        public int? AbsoluteNumber { get; set; }
        public bool InEdition { get; set; } = true;
        public string Title { get; set; }
        public string MainTitle { get; set; }
        public List<WorkTitle> Titles { get; set; }
        public string Overview { get; set; }
        public string ReleaseDate { get; set; }
        public DateTime? ReleaseDateUtc { get; set; }
        public int? PageCount { get; set; }
        public string Isbn { get; set; }
        public List<MediaCover.MediaCover> Images { get; set; }
        public List<ExternalLink> ExternalLinks { get; set; } = new();
        public bool Monitored { get; set; }
        public WorkFileState FileState { get; set; }
        public DateTime? LastSearchTime { get; set; }
        public DateTime Added { get; set; }
        public LazyLoaded<List<WorkFile>> WorkFiles { get; set; }
        public Series Series { get; set; }
        public string SeriesTitle => Series?.Title;

        public IEnumerable<string> AllTitles => new[] { Title, MainTitle }.Concat(Titles?.Select(t => t.Title) ?? []).Where(t => t.IsNotNullOrWhiteSpace()).Distinct();

        public string TitleIn(Language language) => Titles?.FirstOrDefault(t => t.Language == language)?.Title;

        public string PickTitle(Language language, Language originalLanguage) => TitleIn(language) ?? TitleIn(Language.English) ?? TitleIn(originalLanguage) ?? MainTitle;

        public string TitleFor(Language fileLanguage) => fileLanguage != null ? TitleIn(fileLanguage) : Title;

        public bool HasFile => FileState is WorkFileState.Direct or WorkFileState.Indirect;

        public bool HasPartialReleaseDate => ReleaseDate?.Length is 4 or 7;

        public bool HasExactReleaseDate => ReleaseDateUtc.HasValue && !HasPartialReleaseDate;

        public decimal? LabelNumber => NumberLabel.IsNotNullOrWhiteSpace() && decimal.TryParse(ParserCommon.FractionNumberRegex.Replace(NumberLabel.Trim()), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number) ? number : null;

        public decimal? EffectiveNumber => NumberLabel.IsNullOrWhiteSpace() ? Number : LabelNumber;

        public bool HasNumber => Number.HasValue || NumberLabel.IsNotNullOrWhiteSpace();

        public bool MatchesNumber(decimal number) => EffectiveNumber == number;

        public bool MatchesLabel(string label) => NumberLabel.IsNotNullOrWhiteSpace() && label.IsNotNullOrWhiteSpace() && LabelsMatch(NumberLabel, label);

        public static bool LabelsMatch(string label, string other)
        {
            if (label.IsNullOrWhiteSpace() || other.IsNullOrWhiteSpace())
            {
                return label.IsNullOrWhiteSpace() && other.IsNullOrWhiteSpace();
            }

            return NormalizeLabel(label) == NormalizeLabel(other);
        }

        public override string ToString() => $"[{Id}][{Kind} {Number?.ToString() ?? NumberLabel.NullSafe()}]";

        public int CompareTo(object obj)
        {
            var other = (Work)obj;

            if ((VolumeNumber ?? 0) > (other.VolumeNumber ?? 0))
            {
                return 1;
            }

            if ((VolumeNumber ?? 0) < (other.VolumeNumber ?? 0))
            {
                return -1;
            }

            if ((Number ?? 0) > (other.Number ?? 0))
            {
                return 1;
            }

            if ((Number ?? 0) < (other.Number ?? 0))
            {
                return -1;
            }

            return 0;
        }

        private static string NormalizeLabel(string label)
        {
            var normalized = LabelSeparatorRegex.Replace(label.Trim().ToLowerInvariant(), "");

            return LabelLeadingZerosRegex.Replace(normalized, "");
        }
    }
}
