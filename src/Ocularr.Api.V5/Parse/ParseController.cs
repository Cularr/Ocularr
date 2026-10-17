using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Download.Aggregation;
using NzbDrone.Core.Parser;
using Ocularr.Api.V5.CustomFormats;
using Ocularr.Api.V5.Series;
using Ocularr.Api.V5.Works;
using Ocularr.Http;

namespace Ocularr.Api.V5.Parse;

[V5ApiController]
public class ParseController : Controller
{
    private readonly IParsingService _parsingService;
    private readonly IRemoteWorkAggregationService _aggregationService;
    private readonly ICustomFormatCalculationService _formatCalculator;

    public ParseController(IParsingService parsingService,
                           IRemoteWorkAggregationService aggregationService,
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

        var parsedWorkInfo = path.IsNotNullOrWhiteSpace() ? Parser.ParsePath(path) : Parser.ParseTitle(title);

        // Try to parse a volume title if previous parsing failed and we're not dealing with a path.
        if (parsedWorkInfo == null && path.IsNullOrWhiteSpace())
        {
            parsedWorkInfo = Parser.ParseVolumeTitle(title);
        }

        if (parsedWorkInfo == null)
        {
            return TypedResults.Ok(new ParseResource
            {
                Title = title
            });
        }

        var remoteWork = _parsingService.Map(parsedWorkInfo, Guid.Empty);

        if (remoteWork != null)
        {
            _aggregationService.Augment(remoteWork);

            remoteWork.CustomFormats = _formatCalculator.ParseCustomFormat(remoteWork, 0);
            remoteWork.CustomFormatScore = remoteWork.Series?.QualityProfile?.Value.CalculateCustomFormatScore(remoteWork.CustomFormats) ?? 0;

            return TypedResults.Ok(new ParseResource
            {
                Title = title,
                ParsedWorkInfo = remoteWork.ParsedWorkInfo,
                Series = remoteWork.Series?.ToResource(),
                Works = remoteWork.Works.ToResource(),
                Languages = remoteWork.Languages,
                CustomFormats = remoteWork.CustomFormats?.ToResource(false),
                CustomFormatScore = remoteWork.CustomFormatScore
            });
        }
        else
        {
            return TypedResults.Ok(new ParseResource
            {
                Title = title,
                ParsedWorkInfo = parsedWorkInfo
            });
        }
    }
}
