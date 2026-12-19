using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.Profiles.Editions;
using Ocularr.Http;
using Ocularr.Http.REST;
using Ocularr.Http.REST.Attributes;

namespace Ocularr.Api.V1.Profiles.Edition;

[V1ApiController]
public class EditionProfileController : RestController<EditionProfileResource>
{
    private readonly IEditionProfileService _editionProfileService;

    public EditionProfileController(IEditionProfileService editionProfileService)
    {
        _editionProfileService = editionProfileService;

        SharedValidator.RuleFor(d => d.Name).NotEmpty();
        SharedValidator.RuleFor(d => d).SetValidator(new EditionProfileResourceValidator());
    }

    [RestPostById]
    [Consumes("application/json")]
    public Results<Created<EditionProfileResource>, NotFound> Create([FromBody] EditionProfileResource resource)
    {
        var model = _editionProfileService.Add(resource.ToModel());

        return TypedCreated(model.Id);
    }

    [RestDeleteById]
    public NoContent DeleteProfile(int id)
    {
        _editionProfileService.Delete(id);

        return TypedResults.NoContent();
    }

    [RestPutById]
    [Consumes("application/json")]
    public Results<Accepted<EditionProfileResource>, NotFound> Update([FromBody] EditionProfileResource resource)
    {
        var model = resource.ToModel();
        _editionProfileService.Update(model);

        return TypedAccepted(model.Id);
    }

    protected override EditionProfileResource GetResourceById(int id)
    {
        return _editionProfileService.Get(id).ToResource()!;
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<List<EditionProfileResource>> GetAll()
    {
        return TypedResults.Ok(_editionProfileService.All().ToResource());
    }
}
