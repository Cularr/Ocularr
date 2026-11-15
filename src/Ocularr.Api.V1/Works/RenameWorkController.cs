using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.MediaFiles;
using Ocularr.Http;
using Ocularr.Http.REST;

namespace Ocularr.Api.V1.Works;

[V1ApiController("rename")]
public class RenameWorkController : Controller
{
    private readonly IRenameWorkFileService _renameWorkFileService;

    public RenameWorkController(IRenameWorkFileService renameWorkFileService)
    {
        _renameWorkFileService = renameWorkFileService;
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<List<RenameWorkResource>> GetWorks(int seriesId, int? volumeWorkId = null, int? volumeNumber = null)
    {
        if (volumeWorkId.HasValue)
        {
            return TypedResults.Ok(_renameWorkFileService.GetRenamePreviews(seriesId, volumeWorkId.Value).ToResource());
        }

        if (volumeNumber.HasValue)
        {
            return TypedResults.Ok(_renameWorkFileService.GetYearRenamePreviews(seriesId, volumeNumber.Value).ToResource());
        }

        return TypedResults.Ok(_renameWorkFileService.GetRenamePreviews(seriesId).ToResource());
    }

    [HttpGet("bulk")]
    [Produces("application/json")]
    public Results<Ok<List<RenameWorkResource>>, BadRequest> GetWorks([FromQuery] List<int> seriesIds)
    {
        if (seriesIds is { Count: 0 })
        {
            throw new BadRequestException("seriesIds must be provided");
        }

        if (seriesIds.Any(seriesId => seriesId <= 0))
        {
            throw new BadRequestException("seriesIds must be positive integers");
        }

        return TypedResults.Ok(_renameWorkFileService.GetRenamePreviews(seriesIds).ToResource());
    }
}
