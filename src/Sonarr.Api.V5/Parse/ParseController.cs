using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Download.Aggregation;
using NzbDrone.Core.Parser;
using Sonarr.Api.V5.CustomFormats;
using Sonarr.Api.V5.Chapters;
using Sonarr.Api.V5.Series;
using Sonarr.Http;

namespace Sonarr.Api.V5.Parse;

[V5ApiController]
public class ParseController : Controller
{
    private readonly IParsingService _parsingService;
    private readonly IRemoteChapterAggregationService _aggregationService;
    private readonly ICustomFormatCalculationService _formatCalculator;

    public ParseController(IParsingService parsingService,
                           IRemoteChapterAggregationService aggregationService,
                           ICustomFormatCalculationService formatCalculator)
    {
        _parsingService = parsingService;
        _aggregationService = aggregationService;
        _formatCalculator = formatCalculator;
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<ParseResource> Parse(string? title, string? path)
    {
        if (title.IsNullOrWhiteSpace())
        {
            return TypedResults.Ok(new ParseResource
            {
                Title = title
            });
        }

        var parsedChapterInfo = path.IsNotNullOrWhiteSpace() ? Parser.ParsePath(path) : Parser.ParseTitle(title);

        // Try to parse a volume title if previous parsing failed and we're not dealing with a path.
        if (parsedChapterInfo == null && path.IsNullOrWhiteSpace())
        {
            parsedChapterInfo = Parser.ParseVolumeTitle(title);
        }

        if (parsedChapterInfo == null)
        {
            return TypedResults.Ok(new ParseResource
            {
                Title = title
            });
        }

        var remoteChapter = _parsingService.Map(parsedChapterInfo, 0, 0, null);

        if (remoteChapter != null)
        {
            _aggregationService.Augment(remoteChapter);

            remoteChapter.CustomFormats = _formatCalculator.ParseCustomFormat(remoteChapter, 0);
            remoteChapter.CustomFormatScore = remoteChapter.Series?.QualityProfile?.Value.CalculateCustomFormatScore(remoteChapter.CustomFormats) ?? 0;

            return TypedResults.Ok(new ParseResource
            {
                Title = title,
                ParsedChapterInfo = remoteChapter.ParsedChapterInfo,
                Series = remoteChapter.Series?.ToResource(),
                Chapters = remoteChapter.Chapters.ToResource(),
                Languages = remoteChapter.Languages,
                CustomFormats = remoteChapter.CustomFormats?.ToResource(false),
                CustomFormatScore = remoteChapter.CustomFormatScore
            });
        }
        else
        {
            return TypedResults.Ok(new ParseResource
            {
                Title = title,
                ParsedChapterInfo = parsedChapterInfo
            });
        }
    }
}
