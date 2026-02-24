using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.MediaFiles;
using Sonarr.Http;

namespace Sonarr.Api.V5.ChapterFiles;

[V5ApiController("retag")]
public class RetagChapterController : Controller
{
    private readonly IComicTagService _comicTagService;

    public RetagChapterController(IComicTagService comicTagService)
    {
        _comicTagService = comicTagService;
    }

    [HttpGet]
    public List<RetagChapterResource> GetChapters(int seriesId) =>
        [.. _comicTagService.GetRetagPreviewsBySeries(seriesId)
            .Where(x => x.Changes.Any())
            .Select(x => x.ToResource())
            .Where(x => x != null)];
}
