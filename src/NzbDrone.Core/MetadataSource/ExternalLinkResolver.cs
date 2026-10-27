using System;
using System.Linq;
using System.Text.RegularExpressions;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;

namespace NzbDrone.Core.MetadataSource
{
    public interface IExternalLinkResolver
    {
        Series Resolve(ExternalLink link, Language language);
    }

    public class ExternalLinkResolver : IExternalLinkResolver
    {
        private static readonly Regex ExternalIdRegex = new Regex(@"\A[A-Za-z0-9_-]{1,100}\z", RegexOptions.Compiled);

        private readonly IExternalLinkService _externalLinkService;
        private readonly ISearchForNewSeries _seriesSearchService;

        public ExternalLinkResolver(IExternalLinkService externalLinkService, ISearchForNewSeries seriesSearchService)
        {
            _externalLinkService = externalLinkService;
            _seriesSearchService = seriesSearchService;
        }

        public Series Resolve(ExternalLink link, Language language)
        {
            var hasId = link.Name.IsNotNullOrWhiteSpace() && link.ExternalId.IsNotNullOrWhiteSpace();
            var hasUrl = Uri.TryCreate(link.Url, UriKind.Absolute, out var uri);

            if (hasId && FindLibrarySeries(link) is { } knownById)
            {
                return knownById;
            }

            if (hasUrl && _externalLinkService.FindSeriesByUrl(link.Url) is { } knownByUrl)
            {
                return knownByUrl;
            }

            if (hasId && ExternalIdRegex.IsMatch(link.ExternalId))
            {
                return _seriesSearchService.SearchForNewSeriesByExternalId(link.Name.Replace(" ", string.Empty).ToLowerInvariant(), link.ExternalId, language)
                    .FirstOrDefault();
            }

            return hasUrl ? _seriesSearchService.SearchForNewSeriesByExternalLink(uri, language).FirstOrDefault() : null;
        }

        private Series FindLibrarySeries(ExternalLink link)
        {
            var compactName = link.Name.Replace(" ", string.Empty);

            return _externalLinkService.FindSeriesByExternalId(link.Name, link.ExternalId) ??
                   (compactName != link.Name ? _externalLinkService.FindSeriesByExternalId(compactName, link.ExternalId) : null);
        }
    }
}
