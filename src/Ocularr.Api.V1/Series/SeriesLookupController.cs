using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.ImportLists.Exclusions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.SeriesStats;
using Ocularr.Http;
using Ocularr.Http.REST;

namespace Ocularr.Api.V1.Series;

[V1ApiController("series/lookup")]
public class SeriesLookupController : Controller
{
    private readonly ISearchForNewSeries _searchProxy;
    private readonly IBuildFileNames _fileNameBuilder;
    private readonly IMapCoversToLocal _coverMapper;
    private readonly IImportListExclusionService _importListExclusionService;
    private readonly IConfigService _configService;
    private readonly IRootFolderService _rootFolderService;
    private readonly ILibraryIdReader _libraryIdReader;
    private readonly IExternalLinkResolver _externalLinkResolver;
    private readonly ISeriesTranslationService _seriesTranslationService;
    private readonly IExternalLinkService _externalLinkService;

    public SeriesLookupController(ISearchForNewSeries searchProxy,
                                  IBuildFileNames fileNameBuilder,
                                  IMapCoversToLocal coverMapper,
                                  IImportListExclusionService importListExclusionService,
                                  IConfigService configService,
                                  IRootFolderService rootFolderService,
                                  ILibraryIdReader libraryIdReader,
                                  IExternalLinkResolver externalLinkResolver,
                                  ISeriesTranslationService seriesTranslationService,
                                  IExternalLinkService externalLinkService)
    {
        _searchProxy = searchProxy;
        _fileNameBuilder = fileNameBuilder;
        _coverMapper = coverMapper;
        _importListExclusionService = importListExclusionService;
        _configService = configService;
        _rootFolderService = rootFolderService;
        _libraryIdReader = libraryIdReader;
        _externalLinkResolver = externalLinkResolver;
        _seriesTranslationService = seriesTranslationService;
        _externalLinkService = externalLinkService;
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<IEnumerable<SeriesResource>> Search([FromQuery] string term, [FromQuery] int? language = null, [FromQuery] string? path = null, [FromQuery] string[]? contentRatings = null)
    {
        var languageId = language ?? _configService.PreferredMetadataLanguage;
        var searchLanguage = Language.All.FirstOrDefault(l => l.Id == languageId);

        if (searchLanguage == null || IsoLanguages.Get(searchLanguage) == null)
        {
            throw new BadRequestException($"Invalid language: {languageId}");
        }

        var ratings = contentRatings is { Length: > 0 } ? contentRatings : ContentRatingLevels.UpTo(_configService.MaxContentRating)?.ToArray();
        var results = _searchProxy.SearchForNewSeries(term, searchLanguage, ratings);
        var storedIdMatch = FindByStoredIds(path, searchLanguage);

        if (storedIdMatch != null)
        {
            results = results.Where(s => s.ForeignSeriesId != storedIdMatch.ForeignSeriesId).Prepend(storedIdMatch).ToList();
        }

        return TypedResults.Ok(MapToResource(results));
    }

    private NzbDrone.Core.Comic.Series? FindByStoredIds(string? path, Language language)
    {
        if (path.IsNullOrWhiteSpace() || !path.IsPathValid(PathValidationType.CurrentOs) || !_rootFolderService.All().Any(r => r.Path.IsParentPath(path)))
        {
            return null;
        }

        var matches = _libraryIdReader.Read(path)
            .Select(link =>
            {
                try
                {
                    return _externalLinkResolver.Resolve(link, language);
                }
                catch (Exception)
                {
                    return null;
                }
            })
            .Where(s => s != null && s.SeriesType != SeriesType.Novel)
            .DistinctBy(s => s!.ForeignSeriesId)
            .ToList();

        return matches.Count == 1 ? matches[0] : null;
    }

    private IEnumerable<SeriesResource> MapToResource(IEnumerable<NzbDrone.Core.Comic.Series> series)
    {
        foreach (var currentSeries in series)
        {
            var resource = currentSeries.ToResource();
            var translations = currentSeries.Translations;

            if (currentSeries.Id > 0)
            {
                translations = _seriesTranslationService.GetTranslations(currentSeries.Id);
                resource.Translations = translations.ToResource();
                resource.ExternalLinks = _externalLinkService.GetBySeriesId(currentSeries.Id);
            }

            _coverMapper.ConvertToLocalUrls(resource.Id, resource.Images, resource.Added);

            var poster = currentSeries.Images.FirstOrDefault(c => c.CoverType == MediaCoverTypes.Poster);

            if (poster != null)
            {
                resource.RemotePoster = poster.RemoteUrl;
            }

            resource.Folder = currentSeries.MainTitle.IsNotNullOrWhiteSpace() ? _fileNameBuilder.GetSeriesFolder(currentSeries, currentSeries.MainTitle) : _fileNameBuilder.GetSeriesFolder(currentSeries);
            resource.Folders = [];
            resource.Statistics = new SeriesStatistics().ToResource(resource.Volumes);
            resource.IsExcluded = _importListExclusionService.FindByForeignSeriesId(currentSeries.ForeignSeriesId) is not null;

            foreach (var translation in translations.Where(t => t.Title.IsNotNullOrWhiteSpace()))
            {
                resource.Folders.Add(new SeriesFolderResource
                {
                    Language = translation.Language,
                    Folder = _fileNameBuilder.GetSeriesFolder(currentSeries, translation.Title)
                });
            }

            yield return resource;
        }
    }
}
