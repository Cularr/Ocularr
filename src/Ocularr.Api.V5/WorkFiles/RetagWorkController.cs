using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.MediaFiles;
using Ocularr.Http;

namespace Ocularr.Api.V5.WorkFiles;

[V5ApiController("retag")]
public class RetagWorkController : Controller
{
    private readonly IComicTagService _comicTagService;

    public RetagWorkController(IComicTagService comicTagService)
    {
        _comicTagService = comicTagService;
    }

    [HttpGet]
    public List<RetagWorkResource> GetChapters(int seriesId) =>
        [.. _comicTagService.GetRetagPreviewsBySeries(seriesId)
            .Where(x => x.Changes.Any())
            .Select(x => x.ToResource())
            .Where(x => x != null)];
}
