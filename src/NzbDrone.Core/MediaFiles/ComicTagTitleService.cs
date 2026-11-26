using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.AlternativeTitles;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MediaFiles
{
    public interface IComicTagTitleService
    {
        List<string> Stories(List<Work> works, Lazy<SeriesWorks> seriesWorks, Language language);
        string CollectionTitle(List<Work> works, Language language);
        List<ComicTagName> AlternativeNames(Series series);
    }

    public class ComicTagTitleService : IComicTagTitleService
    {
        private readonly IAlternativeTitleService _alternativeTitleService;
        private readonly ISeriesTranslationService _seriesTranslationService;

        public ComicTagTitleService(IAlternativeTitleService alternativeTitleService, ISeriesTranslationService seriesTranslationService)
        {
            _alternativeTitleService = alternativeTitleService;
            _seriesTranslationService = seriesTranslationService;
        }

        public List<string> Stories(List<Work> works, Lazy<SeriesWorks> seriesWorks, Language language)
        {
            return works.SelectMany(w => w.Kind is WorkKind.Volume or WorkKind.Magazine ? Printed(w, seriesWorks.Value) : [w])
                        .Select(w => w.TitleFor(language))
                        .Where(ParserCommon.IsRealTitle)
                        .ToList();
        }

        public string CollectionTitle(List<Work> works, Language language)
        {
            var title = works.Count == 1 && works[0].Kind == WorkKind.Volume ? works[0].TitleFor(language) : null;

            return ParserCommon.IsRealTitle(title) ? title : null;
        }

        private static IEnumerable<Work> Printed(Work parent, SeriesWorks seriesWorks)
        {
            return seriesWorks.Bindings
                              .Where(b => b.ParentWorkId == parent.Id)
                              .Select(b => seriesWorks.Works.FirstOrDefault(w => w.Id == b.ChildWorkId))
                              .Where(w => w?.Kind is WorkKind.Chapter or WorkKind.PartialChapter)
                              .OrderBy(w => w.Number);
        }

        public List<ComicTagName> AlternativeNames(Series series)
        {
            var translations = _seriesTranslationService.GetTranslations(series.Id).Select(t => new ComicTagName(t.Title, LanguageTag(t.Language, false)));
            var aliases = _alternativeTitleService.GetAllTitlesForSeries(series.Id).Select(t => new ComicTagName(t.Title, LanguageTag(t.Language, t.TitleType == AlternativeTitleType.Romanized)));

            return translations.Concat(aliases)
                         .Where(n => n.Language != null && n.Name.IsNotNullOrWhiteSpace())
                         .DistinctBy(n => new { n.Name, n.Language })
                         .OrderBy(n => n.Language, StringComparer.Ordinal)
                         .ThenBy(n => n.Name, StringComparer.Ordinal)
                         .ToList();
        }

        private static string LanguageTag(Language language, bool romanized)
        {
            var tag = IsoLanguages.GetTag(language);

            return tag != null && romanized ? tag + "-Latn" : tag;
        }
    }
}
