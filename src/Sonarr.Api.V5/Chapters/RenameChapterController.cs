using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.MediaFiles;
using Sonarr.Http;
using Sonarr.Http.REST;

namespace Sonarr.Api.V5.Chapters;

[V5ApiController("rename")]
public class RenameChapterController : Controller
{
    private readonly IRenameChapterFileService _renameChapterFileService;

    public RenameChapterController(IRenameChapterFileService renameChapterFileService)
    {
        _renameChapterFileService = renameChapterFileService;
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<List<RenameChapterResource>> GetChapters(int seriesId, int? volumeNumber)
    {
        if (volumeNumber.HasValue)
        {
            return TypedResults.Ok(_renameChapterFileService.GetRenamePreviews(seriesId, volumeNumber.Value).ToResource());
        }

        return TypedResults.Ok(_renameChapterFileService.GetRenamePreviews(seriesId).ToResource());
    }

    [HttpGet("bulk")]
    [Produces("application/json")]
    public Results<Ok<List<RenameChapterResource>>, BadRequest> GetChapters([FromQuery] List<int> seriesIds)
    {
        if (seriesIds is { Count: 0 })
        {
            throw new BadRequestException("seriesIds must be provided");
        }

        if (seriesIds.Any(seriesId => seriesId <= 0))
        {
            throw new BadRequestException("seriesIds must be positive integers");
        }

        return TypedResults.Ok(_renameChapterFileService.GetRenamePreviews(seriesIds).ToResource());
    }
}
