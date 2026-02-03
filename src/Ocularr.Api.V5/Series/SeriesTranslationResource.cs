using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;

namespace Ocularr.Api.V5.Series
{
    public class SeriesTranslationResource
    {
        public Language? Language { get; set; }
        public string? Title { get; set; }
        public string? Overview { get; set; }
    }

    public static class SeriesTranslationResourceMapper
    {
        public static SeriesTranslationResource ToResource(this SeriesTranslation model)
        {
            return new SeriesTranslationResource
            {
                Language = model.Language,
                Title = model.Title,
                Overview = model.Overview
            };
        }

        public static SeriesTranslation ToModel(this SeriesTranslationResource resource)
        {
            return new SeriesTranslation
            {
                Language = resource.Language,
                Title = resource.Title,
                Overview = resource.Overview
            };
        }

        public static List<SeriesTranslationResource> ToResource(this IEnumerable<SeriesTranslation> models)
        {
            return models.Select(ToResource).ToList();
        }

        public static List<SeriesTranslation> ToModel(this IEnumerable<SeriesTranslationResource> resources)
        {
            return resources.Select(ToModel).ToList();
        }

        public static void PopulateTranslations(this List<SeriesResource> resources, List<SeriesTranslation> translations)
        {
            var translationsBySeries = translations
                .GroupBy(t => t.SeriesId)
                .ToDictionary(g => g.Key, g => g.ToList());

            foreach (var resource in resources)
            {
                if (translationsBySeries.TryGetValue(resource.Id, out var seriesTranslations))
                {
                    resource.Translations = seriesTranslations
                        .Select(t => new SeriesTranslationResource
                        {
                            Language = t.Language,
                            Title = t.Title
                        })
                        .ToList();
                }
            }
        }
    }
}
