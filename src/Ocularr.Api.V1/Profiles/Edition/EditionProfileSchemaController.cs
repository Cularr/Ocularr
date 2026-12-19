using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.Profiles.Editions;
using Ocularr.Http;

namespace Ocularr.Api.V1.Profiles.Edition;

[V1ApiController("editionprofile/schema")]
public class EditionProfileSchemaController : Controller
{
    [HttpGet]
    [Produces("application/json")]
    public Ok<EditionProfileResource> GetSchema()
    {
        return TypedResults.Ok(new EditionProfile().ToResource());
    }
}
