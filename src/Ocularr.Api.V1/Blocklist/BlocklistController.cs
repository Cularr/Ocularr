using System.Linq.Expressions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.Blocklisting;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Indexers;
using Ocularr.Http;
using Ocularr.Http.Extensions;
using Ocularr.Http.REST.Attributes;

namespace Ocularr.Api.V1.Blocklist;

[V1ApiController]
public class BlocklistController : Controller
{
    private readonly IBlocklistService _blocklistService;
    private readonly ICustomFormatCalculationService _formatCalculator;

    public BlocklistController(IBlocklistService blocklistService,
                               ICustomFormatCalculationService formatCalculator)
    {
        _blocklistService = blocklistService;
        _formatCalculator = formatCalculator;
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<PagingResource<BlocklistResource>> GetBlocklist([FromQuery] PagingRequestResource paging, [FromQuery] int[]? seriesIds = null, [FromQuery] DownloadProtocol[]? protocols = null)
    {
        var pagingResource = new PagingResource<BlocklistResource>(paging);
        var pagingSpec = pagingResource.MapToPagingSpec<BlocklistResource, NzbDrone.Core.Blocklisting.Blocklist>(
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "date",
                "indexer",
                "quality",
                "series.sortTitle",
                "sourceTitle"
            },
            "date",
            SortDirection.Descending);

        if (seriesIds?.Any() == true)
        {
            pagingSpec.FilterExpressions.Add(b => seriesIds.Contains(b.SeriesId));
        }

        if (protocols?.Any() == true)
        {
            pagingSpec.FilterExpressions.Add(AnyProtocol(protocols));
        }

        return TypedResults.Ok(pagingSpec.ApplyToPage(b => _blocklistService.Paged(pagingSpec), b => BlocklistResourceMapper.MapToResource(b, _formatCalculator)));
    }

    [RestDeleteById]
    public NoContent DeleteBlocklist(int id)
    {
        _blocklistService.Delete(id);

        return TypedResults.NoContent();
    }

    [HttpDelete("bulk")]
    [Consumes("application/json")]
    [Produces("application/json")]
    public NoContent Remove([FromBody] BlocklistBulkResource resource)
    {
        _blocklistService.Delete(resource.Ids);

        return TypedResults.NoContent();
    }

    private static Expression<Func<NzbDrone.Core.Blocklisting.Blocklist, bool>> AnyProtocol(IEnumerable<DownloadProtocol> protocols)
    {
        var blocklist = Expression.Parameter(typeof(NzbDrone.Core.Blocklisting.Blocklist), "b");
        var protocol = Expression.Property(blocklist, nameof(NzbDrone.Core.Blocklisting.Blocklist.Protocol));
        var body = protocols.Distinct()
            .Select(p => (Expression)Expression.Equal(protocol, Expression.Constant(p)))
            .Aggregate(Expression.OrElse);

        return Expression.Lambda<Func<NzbDrone.Core.Blocklisting.Blocklist, bool>>(body, blocklist);
    }
}
