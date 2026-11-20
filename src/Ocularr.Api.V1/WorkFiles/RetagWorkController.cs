using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.MediaFiles;
using Ocularr.Http;

namespace Ocularr.Api.V1.WorkFiles;

[V1ApiController("retag")]
public class RetagWorkController : Controller
{
    private readonly IComicTagService _comicTagService;

    public RetagWorkController(IComicTagService comicTagService)
    {
        _comicTagService = comicTagService;
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<List<RetagWorkResource>> GetChapters(int seriesId, int? volumeWorkId = null, int? volumeNumber = null, int? workFileId = null)
    {
        var previews = workFileId.HasValue ? _comicTagService.GetRetagPreview(seriesId, workFileId.Value)
            : volumeWorkId.HasValue ? _comicTagService.GetRetagPreviews(seriesId, volumeWorkId.Value)
            : volumeNumber.HasValue ? _comicTagService.GetYearRetagPreviews(seriesId, volumeNumber.Value)
            : _comicTagService.GetRetagPreviewsBySeries(seriesId);

        return TypedResults.Ok(previews.Where(x => x.Changes.Any()).ToResource());
    }
}
