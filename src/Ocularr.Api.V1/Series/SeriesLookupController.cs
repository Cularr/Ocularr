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
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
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
    private readonly IFolderPresampleService _folderPresampleService;
    private readonly ISeriesTranslationService _seriesTranslationService;
    private readonly ISeriesExternalLinkService _seriesExternalLinkService;
    private readonly INamingConfigService _namingConfigService;

    public SeriesLookupController(ISearchForNewSeries searchProxy,
                                  IBuildFileNames fileNameBuilder,
                                  IMapCoversToLocal coverMapper,
                                  IImportListExclusionService importListExclusionService,
                                  IConfigService configService,
                                  IRootFolderService rootFolderService,
                                  IFolderPresampleService folderPresampleService,
                                  ISeriesTranslationService seriesTranslationService,
                                  ISeriesExternalLinkService seriesExternalLinkService,
                                  INamingConfigService namingConfigService)
    {
        _searchProxy = searchProxy;
        _fileNameBuilder = fileNameBuilder;
        _coverMapper = coverMapper;
        _importListExclusionService = importListExclusionService;
        _configService = configService;
        _rootFolderService = rootFolderService;
        _folderPresampleService = folderPresampleService;
        _seriesTranslationService = seriesTranslationService;
        _seriesExternalLinkService = seriesExternalLinkService;
        _namingConfigService = namingConfigService;
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<IEnumerable<SeriesResource>> Search([FromQuery] string term, [FromQuery] int? language = null, [FromQuery] string? path = null, [FromQuery] string[]? contentRatings = null, [FromQuery] string? groupKey = null)
    {
        var languageId = language ?? _configService.PreferredMetadataLanguage;
        var searchLanguage = Language.All.FirstOrDefault(l => l.Id == languageId);

        if (searchLanguage == null || IsoLanguages.Get(searchLanguage) == null)
        {
            throw new BadRequestException($"Invalid language: {languageId}");
        }

        var ratings = contentRatings is { Length: > 0 } ? contentRatings : ContentRatingLevels.UpTo(_configService.MaxContentRating)?.ToArray();
        var results = _searchProxy.SearchForNewSeries(term, searchLanguage, ratings);
        var guess = Presample(path, groupKey, searchLanguage);
        var guessed = guess?.Candidate?.Series;

        if (guessed != null)
        {
            results = results.Where(s => s.ForeignSeriesId != guessed.ForeignSeriesId).Prepend(guessed).ToList();
        }

        var resources = MapToResource(results).ToList();

        if (guess != null && resources.Count > 0 && (guessed != null || guess.Mixed))
        {
            resources[0].MatchDecision = guess.Decision;
            resources[0].MatchDistance = guessed == null ? null : guess.Distance?.NormalizedDistance();
            resources[0].MatchReasons = guess.Mixed ? new List<string> { "folder holds several series" } : guess.Reasons;
        }

        return TypedResults.Ok<IEnumerable<SeriesResource>>(resources);
    }

    private LocalSeriesGroup? Presample(string? path, string? groupKey, Language language)
    {
        if (path.IsNullOrWhiteSpace() || !path.IsPathValid(PathValidationType.CurrentOs) || !_rootFolderService.All().Any(r => r.Path.IsParentPath(path)))
        {
            return null;
        }

        if (groupKey.IsNotNullOrWhiteSpace())
        {
            return ReservedFolders.IsInside(path, ReservedFolders.Unsorted) ? _folderPresampleService.PresampleGroup(path, groupKey, language) : null;
        }

        return _folderPresampleService.Presample(path, language);
    }

    private IEnumerable<SeriesResource> MapToResource(IEnumerable<NzbDrone.Core.Comic.Series> series)
    {
        var suggestionConfigs = SuggestionConfigs();

        foreach (var currentSeries in series)
        {
            var resource = currentSeries.ToResource();
            var translations = currentSeries.Translations;

            if (currentSeries.Id > 0)
            {
                translations = _seriesTranslationService.GetTranslations(currentSeries.Id);
                resource.Translations = translations.ToResource();
                resource.ExternalLinks = _seriesExternalLinkService.GetBySeriesId(currentSeries.Id);
            }

            _coverMapper.ConvertToLocalUrls(resource.Id, resource.Images, resource.Added);

            var poster = currentSeries.Images.FirstOrDefault(c => c.CoverType == MediaCoverTypes.Poster);

            if (poster != null)
            {
                resource.RemotePoster = poster.RemoteUrl;
            }

            resource.Folder = currentSeries.MainTitle.IsNotNullOrWhiteSpace() ? _fileNameBuilder.GetSeriesFolder(currentSeries, currentSeries.MainTitle) : _fileNameBuilder.GetSeriesFolder(currentSeries);
            resource.FolderOptions = FolderOptions(currentSeries, currentSeries.MainTitle.IsNotNullOrWhiteSpace() ? currentSeries.MainTitle : currentSeries.Title, resource.Folder, suggestionConfigs);
            resource.Folders = [];
            resource.Statistics = new SeriesStatistics().ToResource(resource.Volumes);
            resource.IsExcluded = _importListExclusionService.FindByForeignSeriesId(currentSeries.ForeignSeriesId) is not null;

            foreach (var translation in translations.Where(t => t.Title.IsNotNullOrWhiteSpace()))
            {
                var folder = _fileNameBuilder.GetSeriesFolder(currentSeries, translation.Title);

                resource.Folders.Add(new SeriesFolderResource
                {
                    Language = translation.Language,
                    Folder = folder,
                    FolderOptions = FolderOptions(currentSeries, translation.Title, folder, suggestionConfigs)
                });
            }

            yield return resource;
        }
    }

    private List<NamingConfig> SuggestionConfigs()
    {
        var config = _namingConfigService.GetConfig();

        if (config == null)
        {
            return [];
        }

        return new[] { "{Series Title}", "{Series TitleYear}" }.Select(format =>
        {
            var suggestion = config.JsonClone();
            suggestion.SeriesFolderFormat = format;

            return suggestion;
        }).ToList();
    }

    private List<string> FolderOptions(NzbDrone.Core.Comic.Series series, string title, string folder, List<NamingConfig> configs)
    {
        return configs.Select(c => _fileNameBuilder.GetSeriesFolder(series, title, c)).Prepend(folder).Distinct().ToList();
    }
}
