using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Validation;
using NzbDrone.Core.Validation.Paths;
using NzbDrone.SignalR;
using Ocularr.Http;
using Ocularr.Http.Extensions;
using Ocularr.Http.REST;
using Ocularr.Http.REST.Attributes;

namespace Ocularr.Api.V1.RootFolders;

[V1ApiController]
public class RootFolderController : RestControllerWithSignalR<RootFolderResource, RootFolder>
{
    private readonly IRootFolderService _rootFolderService;

    public RootFolderController(IRootFolderService rootFolderService,
                            IBroadcastSignalRMessage signalRBroadcaster,
                            RootFolderValidator rootFolderValidator,
                            PathExistsValidator pathExistsValidator,
                            MappedNetworkDriveValidator mappedNetworkDriveValidator,
                            RecycleBinValidator recycleBinValidator,
                            StartupFolderValidator startupFolderValidator,
                            SystemFolderValidator systemFolderValidator,
                            FolderWritableValidator folderWritableValidator,
                            QualityProfileExistsValidator qualityProfileExistsValidator,
                            EditionProfileExistsValidator editionProfileExistsValidator)
    : base(signalRBroadcaster)
    {
        _rootFolderService = rootFolderService;

        SharedValidator.RuleFor(c => c.Path)
            .Cascade(CascadeMode.Stop)
            .IsValidPath()
                       .SetValidator(mappedNetworkDriveValidator)
                       .SetValidator(startupFolderValidator)
                       .SetValidator(recycleBinValidator)
                       .SetValidator(pathExistsValidator)
                       .SetValidator(systemFolderValidator)
                       .SetValidator(folderWritableValidator);

        PostValidator.RuleFor(c => c.Path)
            .SetValidator(rootFolderValidator);

        SharedValidator.RuleFor(c => c.DefaultQualityProfileId)
            .SetValidator(qualityProfileExistsValidator);

        SharedValidator.RuleFor(c => c.DefaultEditionProfileId)
            .SetValidator(editionProfileExistsValidator);
    }

    protected override RootFolderResource GetResourceById(int id)
    {
        var timeout = Request?.GetBooleanQueryParameter("timeout", true) ?? true;

        return _rootFolderService.Get(id, timeout, HttpMethods.IsGet(Request?.Method ?? string.Empty)).ToResource();
    }

    [RestPostById]
    [Consumes("application/json")]
    public Results<Created<RootFolderResource>, NotFound> CreateRootFolder([FromBody] RootFolderResource rootFolderResource)
    {
        var model = rootFolderResource.ToModel();

        return TypedCreated(_rootFolderService.Add(model).Id);
    }

    [RestPutById]
    [Consumes("application/json")]
    public Results<Accepted<RootFolderResource>, NotFound> UpdateRootFolder([FromBody] RootFolderResource rootFolderResource)
    {
        _rootFolderService.Update(rootFolderResource.ToModel());

        return TypedAccepted(rootFolderResource.Id);
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<List<RootFolderResource>> GetRootFolders()
    {
        return TypedResults.Ok(_rootFolderService.AllWithUnmappedFolders().ToResource());
    }

    [RestDeleteById]
    public NoContent DeleteFolder(int id)
    {
        _rootFolderService.Remove(id);

        return TypedResults.NoContent();
    }
}
