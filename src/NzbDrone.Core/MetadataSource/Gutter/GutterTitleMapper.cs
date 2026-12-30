using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.AlternativeTitles;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MetadataSource.Gutter.Resource;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MetadataSource.Gutter
{
    public interface IGutterTitleMapper
    {
        List<AlternativeTitle> MapAlternativeTitles(SeriesResource resource, Language originalLanguage);
        List<SeriesTranslation> MapTranslations(SeriesResource resource, Language originalLanguage);
        string MapMainTitle(SeriesResource resource);
        string MapOriginalTitle(SeriesResource resource, Language originalLanguage);
        List<WorkTitle> MapWorkTitles(List<WorkTitleResource> titles);
    }

    public class GutterTitleMapper : IGutterTitleMapper
    {
        private static readonly CommentLanguage[] AlternativeTitleLanguages =
        {
            new CommentLanguage("Japanese (Romanized)", Language.Japanese),
            new CommentLanguage("Korean (Romanized)", Language.Korean),
            new CommentLanguage("Chinese (Romanized)", Language.Chinese),
            new CommentLanguage("Russian (Romanized)", Language.Russian),
            new CommentLanguage("中文 (繁體)", Language.Chinese),
            new CommentLanguage("Português (Brasil)", Language.PortugueseBrazil),
            new CommentLanguage("Español (Latinoamérica)", Language.SpanishLatino),
            new CommentLanguage("English", Language.English),
            new CommentLanguage("Japanese", Language.Japanese),
            new CommentLanguage("한국어", Language.Korean),
            new CommentLanguage("中文", Language.Chinese),
            new CommentLanguage("Русский", Language.Russian),
            new CommentLanguage("Українська", Language.Ukrainian),
            new CommentLanguage("Português", Language.Portuguese),
            new CommentLanguage("Español", Language.Spanish),
            new CommentLanguage("Deutsch", Language.German),
            new CommentLanguage("Français", Language.French),
            new CommentLanguage("Tiếng Việt", Language.Vietnamese),
            new CommentLanguage("ไทย", Language.Thai),
            new CommentLanguage("Italiano", Language.Italian),
            new CommentLanguage("العربية", Language.Arabic),
            new CommentLanguage("हिन्दी", Language.Hindi),
            new CommentLanguage("Bahasa Indonesia", Language.Indonesian),
            new CommentLanguage("Türkçe", Language.Turkish),
            new CommentLanguage("Polski", Language.Polish),
            new CommentLanguage("Bahasa Melayu", Language.Malay)
        };

        private static readonly string[] MainTitleLanguages = { "en", "ja-Latn", "ja", "ko-Latn" };

        public List<AlternativeTitle> MapAlternativeTitles(SeriesResource resource, Language originalLanguage)
        {
            return (resource.Titles ?? new List<TitleResource>())
                .Where(t => t.Title.IsNotNullOrWhiteSpace())
                .Select(t => new AlternativeTitle(t.Title.Trim(), MapAlternativeTitleType(t), MapAlternativeTitleLanguage(t, originalLanguage), t.Note))
                .ToList();
        }

        public List<SeriesTranslation> MapTranslations(SeriesResource resource, Language originalLanguage)
        {
            var titles = GetTranslationTitles(resource, originalLanguage);

            return titles
                .GroupBy(t => t.Language)
                .Select(g =>
                {
                    var primary = g.FirstOrDefault(t => t.Title.Primary).Title;

                    return new SeriesTranslation
                    {
                        Language = g.Key,
                        Title = primary?.Title.Trim(),
                        CleanTitle = primary?.Title.CleanSeriesTitle(),
                        Overview = g.Select(t => t.Title.Overview).FirstOrDefault(o => o.IsNotNullOrWhiteSpace()) ?? (primary == null ? null : resource.Overview)
                    };
                })
                .Where(t => t.Title != null || t.Overview != null)
                .ToList();
        }

        public string MapOriginalTitle(SeriesResource resource, Language originalLanguage)
        {
            return GetTranslationTitles(resource, originalLanguage)
                .Where(t => t.Language == originalLanguage)
                .OrderBy(t => t.Title.Kind == (int)AlternativeTitleType.Native ? 0 : 1)
                .ThenBy(t => t.Title.Primary ? 0 : 1)
                .Select(t => t.Title.Title.Trim())
                .FirstOrDefault();
        }

        public string MapMainTitle(SeriesResource resource)
        {
            var titles = (resource.Titles ?? new List<TitleResource>()).Where(t => t.Title.IsNotNullOrWhiteSpace()).ToList();
            var primary = titles.Where(t => t.Primary).ToList();
            var original = resource.OriginalLanguage.IsNotNullOrWhiteSpace() ? resource.OriginalLanguage.Split('-')[0] : null;
            var languages = original == null ? MainTitleLanguages : MainTitleLanguages.Take(1).Concat(new[] { $"{original}-Latn", original }).Concat(MainTitleLanguages.Skip(1));

            var title = languages.Select(l => primary.FirstOrDefault(t => string.Equals(t.Language, l, StringComparison.OrdinalIgnoreCase))).FirstOrDefault(t => t != null) ??
                        primary.FirstOrDefault() ??
                        titles.FirstOrDefault(t => t.Kind != (int)AlternativeTitleType.Abbreviation) ??
                        titles.FirstOrDefault();

            return title?.Title.Trim();
        }

        public List<WorkTitle> MapWorkTitles(List<WorkTitleResource> titles)
        {
            return (titles ?? new List<WorkTitleResource>())
                .Where(t => t.Title.IsNotNullOrWhiteSpace())
                .Select(MapWorkTitle)
                .Where(t => t.Language != null)
                .DistinctBy(t => t.Language)
                .ToList();
        }

        internal static AlternativeTitleType MapAlternativeTitleType(TitleResource title)
        {
            if (IsRomanized(title.Language) ||
                FindCommentLanguage(title.Note).Comment?.EndsWith("(Romanized)", StringComparison.Ordinal) == true)
            {
                return AlternativeTitleType.Romanized;
            }

            return Enum.IsDefined(typeof(AlternativeTitleType), title.Kind) ? (AlternativeTitleType)title.Kind : AlternativeTitleType.Translation;
        }

        internal static Language MapAlternativeTitleLanguage(TitleResource title, Language originalLanguage)
        {
            var language = FindLanguage(title.Language);

            if (language != null)
            {
                return language;
            }

            if (title.Note == "Romanized")
            {
                return originalLanguage;
            }

            return FindCommentLanguage(title.Note).Language ?? Language.Unknown;
        }

        private static List<TranslationTitle> GetTranslationTitles(SeriesResource resource, Language originalLanguage)
        {
            return (resource.Titles ?? new List<TitleResource>())
                .Where(t => t.Title.IsNotNullOrWhiteSpace() &&
                            MapAlternativeTitleType(t) is not AlternativeTitleType.Romanized and not AlternativeTitleType.Abbreviation &&
                            t.Language?.EndsWith("-Hant", StringComparison.OrdinalIgnoreCase) != true)
                .Select(t => new TranslationTitle(t, MapAlternativeTitleLanguage(t, originalLanguage)))
                .Where(t => t.Language != Language.Unknown)
                .ToList();
        }

        private static WorkTitle MapWorkTitle(WorkTitleResource title)
        {
            var languages = (title.AlsoIn ?? new List<string>())
                .Prepend(title.Language)
                .Where(l => !IsRomanized(l) && l?.EndsWith("-Hant", StringComparison.OrdinalIgnoreCase) != true)
                .Select(FindLanguage)
                .Where(l => l != null && l != Language.Unknown)
                .Distinct()
                .ToList();

            return new WorkTitle
            {
                Language = languages.FirstOrDefault(),
                Title = title.Title.Trim(),
                AlsoIn = languages.Count > 1 ? languages.Skip(1).ToList() : null
            };
        }

        private static bool IsRomanized(string code) => code?.EndsWith("-Latn", StringComparison.OrdinalIgnoreCase) == true;

        private static Language FindLanguage(string code)
        {
            if (code.IsNullOrWhiteSpace())
            {
                return null;
            }

            code = code.ToLowerInvariant();

            return (IsoLanguages.Find(code) ?? IsoLanguages.Find(code.Split('-')[0]))?.Language;
        }

        private static CommentLanguage FindCommentLanguage(string comment)
        {
            if (comment.IsNullOrWhiteSpace())
            {
                return default;
            }

            return AlternativeTitleLanguages.FirstOrDefault(l => comment.StartsWith(l.Comment, StringComparison.Ordinal));
        }

        private readonly record struct CommentLanguage(string Comment, Language Language);

        private readonly record struct TranslationTitle(TitleResource Title, Language Language);
    }
}
