using NzbDrone.Core.Datastore;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;

namespace NzbDrone.Core.Comic.AlternativeTitles
{
    public class AlternativeTitle : ModelBase
    {
        public int SeriesId { get; set; }
        public string Title { get; set; }
        public string CleanTitle { get; set; }
        public AlternativeTitleType TitleType { get; set; }
        public Language Language { get; set; }
        public string Comment { get; set; }

        public AlternativeTitle()
        {
        }

        public AlternativeTitle(string title, AlternativeTitleType titleType, Language language, string comment = null)
        {
            Title = title;
            CleanTitle = title.CleanSeriesTitle();
            TitleType = titleType;
            Language = language;
            Comment = comment;
        }

        public override string ToString()
        {
            return $"{Title} [{CleanTitle}]";
        }
    }

    public enum AlternativeTitleType
    {
        Primary = 0,
        Native = 1,
        Romanized = 2,
        Translation = 3,
        Alternative = 4,
        Abbreviation = 5
    }
}
