using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Languages;

namespace NzbDrone.Core.Works
{
    public class WorkTitle
    {
        public Language Language { get; set; }
        public string Title { get; set; }
        public List<Language> AlsoIn { get; set; }

        public bool IsSameAs(WorkTitle other) => Language == other.Language && Title == other.Title && (AlsoIn ?? []).SequenceEqual(other.AlsoIn ?? []);
    }
}
