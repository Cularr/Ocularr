using System;
using System.Linq;
using System.Text.RegularExpressions;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.MetadataSource
{
    public interface IExternalLinkResolver
    {
        Series Resolve(ExternalLink link, Language language);
    }

    public class ExternalLinkResolver : IExternalLinkResolver
    {
        private static readonly Regex ExternalIdRegex = new Regex(@"\A[A-Za-z0-9_-]{1,100}\z", RegexOptions.Compiled);

        private readonly ISeriesExternalLinkService _seriesExternalLinkService;
        private readonly ISearchForNewSeries _seriesSearchService;
        private readonly IWorkExternalLinkService _workExternalLinkService;

        public ExternalLinkResolver(ISeriesExternalLinkService seriesExternalLinkService, ISearchForNewSeries seriesSearchService, IWorkExternalLinkService workExternalLinkService)
        {
            _seriesExternalLinkService = seriesExternalLinkService;
            _seriesSearchService = seriesSearchService;
            _workExternalLinkService = workExternalLinkService;
        }

        public Series Resolve(ExternalLink link, Language language)
        {
            var hasId = link.Name.IsNotNullOrWhiteSpace() && link.ExternalId.IsNotNullOrWhiteSpace();
            var hasUrl = Uri.TryCreate(link.Url, UriKind.Absolute, out var uri);

            if (_seriesExternalLinkService.FindSeriesByLink(link) is { } known)
            {
                return known;
            }

            if (_workExternalLinkService.FindSeriesByLink(link).FirstOrDefault() is { } knownWork)
            {
                return knownWork;
            }

            if (hasId && ExternalIdRegex.IsMatch(link.ExternalId))
            {
                return _seriesSearchService.SearchForNewSeriesByExternalId(link.Name.Replace(" ", string.Empty).ToLowerInvariant(), link.ExternalId, language)
                    .FirstOrDefault();
            }

            if (!hasUrl)
            {
                return null;
            }

            return ComicMetadataLinks.IsComicVineIssue(link)
                ? _seriesSearchService.SearchForNewSeriesByWorkLink(uri, language).FirstOrDefault()
                : _seriesSearchService.SearchForNewSeriesByExternalLink(uri, language).FirstOrDefault();
        }
    }
}
