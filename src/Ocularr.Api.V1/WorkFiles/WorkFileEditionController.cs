using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.MediaFiles;
using Ocularr.Http;

namespace Ocularr.Api.V1.WorkFiles;

[V1ApiController("workfile/edition")]
public class WorkFileEditionController : Controller
{
    private readonly IWorkFileEditionService _workFileEditionService;

    public WorkFileEditionController(IWorkFileEditionService workFileEditionService)
    {
        _workFileEditionService = workFileEditionService;
    }

    [HttpPut]
    [Consumes("application/json")]
    public NoContent MoveToEdition([FromBody] WorkFileEditionResource resource)
    {
        _workFileEditionService.MoveToEdition(resource.WorkFileIds, resource.CollectionId);

        return TypedResults.NoContent();
    }
}
