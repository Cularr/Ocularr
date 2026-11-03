using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.Profiles.Delay;
using Ocularr.Http;
using Ocularr.Http.REST;
using Ocularr.Http.REST.Attributes;
using Ocularr.Http.Validation;

namespace Ocularr.Api.V1.Profiles.Delay;

[V1ApiController]
public class DelayProfileController : RestController<DelayProfileResource>
{
    private readonly IDelayProfileService _delayProfileService;
    private readonly IDownloadProtocolService _downloadProtocolService;

    public DelayProfileController(IDelayProfileService delayProfileService, IDownloadProtocolService downloadProtocolService, DelayProfileTagInUseValidator tagInUseValidator)
    {
        _delayProfileService = delayProfileService;
        _downloadProtocolService = downloadProtocolService;

        SharedValidator.RuleFor(d => d.Tags).NotEmpty().When(d => d.Id != 1);
        SharedValidator.RuleFor(d => d.Tags).EmptyCollection<DelayProfileResource, int>().When(d => d.Id == 1);
        SharedValidator.RuleFor(d => d.Tags).SetValidator(tagInUseValidator);
        SharedValidator.RuleForEach(d => d.Items).ChildRules(item => item.RuleFor(i => i.Delay).GreaterThanOrEqualTo(0));
        SharedValidator.RuleFor(d => d.Items)
            .Must(items => items.Select(i => i.Protocol).Distinct().Count() == items.Count)
            .WithMessage("Each protocol can only be listed once");
    }

    private DelayProfile Validate(DelayProfile model, DelayProfile? existing = null)
    {
        var failures = new List<ValidationFailure>();
        var known = _downloadProtocolService.All().ToHashSet();

        failures.AddRange(model.Items
            .Where(i => !known.Contains(i.Protocol) && existing?.HasProtocol(i.Protocol) != true)
            .Select(i => new ValidationFailure(nameof(DelayProfileResource.Items), $"Unknown download protocol '{i.Protocol.Id}'")));

        if (!model.Items.Any(i => i.Allowed))
        {
            failures.Add(new ValidationFailure(nameof(DelayProfileResource.Items), "At least one protocol should be enabled"));
        }

        if (failures.Any())
        {
            throw new ValidationException(failures);
        }

        return model;
    }

    [RestPostById]
    [Consumes("application/json")]
    public Results<Created<DelayProfileResource>, NotFound> Create([FromBody] DelayProfileResource resource)
    {
        var model = Validate(resource.ToModel(null, _downloadProtocolService.All()));
        model = _delayProfileService.Add(model);

        return TypedCreated(model.Id);
    }

    [RestDeleteById]
    public NoContent DeleteProfile(int id)
    {
        if (id == 1)
        {
            throw new MethodNotAllowedException("Cannot delete global delay profile");
        }

        _delayProfileService.Delete(id);

        return TypedResults.NoContent();
    }

    [RestPutById]
    [Consumes("application/json")]
    public Results<Accepted<DelayProfileResource>, NotFound> Update([FromBody] DelayProfileResource resource)
    {
        var existing = _delayProfileService.Get(resource.Id);
        var model = Validate(resource.ToModel(existing), existing);
        _delayProfileService.Update(model);

        return TypedAccepted(model.Id);
    }

    protected override DelayProfileResource GetResourceById(int id)
    {
        return _delayProfileService.Get(id).ToResource()!;
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<List<DelayProfileResource>> GetAll()
    {
        return TypedResults.Ok(_delayProfileService.All().ToResource());
    }

    [HttpGet("schema")]
    [Produces("application/json")]
    public Ok<DelayProfileResource> GetTemplates()
    {
        var profile = new DelayProfile
        {
            Items = _downloadProtocolService.All().Select(p => new DelayProfileProtocolItem { Protocol = p, Allowed = true }).ToList()
        };

        return TypedResults.Ok(profile.ToResource());
    }

    [HttpPut("reorder/{id:int}")]
    [Produces("application/json")]
    public Ok<List<DelayProfileResource>> Reorder([FromRoute] int id, [FromQuery] int? after)
    {
        ValidateId(id);

        return TypedResults.Ok(_delayProfileService.Reorder(id, after).ToResource());
    }
}
