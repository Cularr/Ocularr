using System.Collections.Generic;
using System.Linq;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles
{
    public static class ComicTagEditionExtensions
    {
        public static WorkCollection GetFileEdition(this SeriesWorks seriesWorks, IEnumerable<Work> works, int? selectedCollectionId)
        {
            return works.Where(w => w.Kind == WorkKind.Volume)
                        .SelectMany(seriesWorks.GetCollections)
                        .OrderBy(c => c.Id == selectedCollectionId ? 0 : 1)
                        .ThenBy(c => c.Id)
                        .FirstOrDefault();
        }

        public static bool IsForeignCopy(this WorkCollection edition, string languageIso)
        {
            var fileLanguage = languageIso.ParseLanguageIso().FirstOrDefault();
            var editionLanguage = edition?.GetLanguage();

            return fileLanguage != null && fileLanguage != Language.Unknown && editionLanguage != null && editionLanguage != Language.Unknown && fileLanguage != editionLanguage;
        }

        public static int CountVolumesInEdition(this SeriesWorks seriesWorks, WorkCollection edition)
        {
            var memberIds = seriesWorks.Members.Where(m => m.CollectionId == edition.Id).Select(m => m.WorkId).ToHashSet();

            return seriesWorks.Works.Where(w => memberIds.Contains(w.Id) && w.Kind == WorkKind.Volume && w.CountType == WorkCountType.Main).DistinctBy(w => w.Id).Count();
        }
    }
}
