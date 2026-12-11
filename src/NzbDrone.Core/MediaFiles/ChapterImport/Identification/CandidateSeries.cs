using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Identification
{
    public class CandidateSeries
    {
        public CandidateSeries(Series series)
        {
            Series = series;
            Titles = new[] { series.Title, series.OriginalTitle, series.MainTitle }
                .Concat(series.Translations?.Select(t => t.Title) ?? Enumerable.Empty<string>())
                .Concat(series.AlternativeTitles?.Select(t => t.Title) ?? Enumerable.Empty<string>())
                .Where(t => t.IsNotNullOrWhiteSpace())
                .Distinct()
                .ToList();
            Links = series.ExternalLinks?.ToList() ?? new List<ExternalLink>();
            Languages = new List<Language> { series.OriginalLanguage };
        }

        public Series Series { get; }
        public List<string> Titles { get; set; }
        public List<ExternalLink> Links { get; set; }
        public List<Language> Languages { get; set; }
        public Dictionary<string, List<Work>> MappedWorks { get; set; }
        public bool IsbnMatch { get; set; }
        public bool Excluded { get; set; }
        public bool FromLibrary => Series.Id > 0;

        public override string ToString()
        {
            return Series.ToString();
        }
    }
}
