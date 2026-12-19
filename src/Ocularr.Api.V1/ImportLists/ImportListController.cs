using FluentValidation;
using NzbDrone.Core.ImportLists;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Validation;
using NzbDrone.Core.Validation.Paths;
using NzbDrone.SignalR;
using Ocularr.Api.V1.Provider;
using Ocularr.Http;

namespace Ocularr.Api.V1.ImportLists;

[V1ApiController]
public class ImportListController : ProviderControllerBase<ImportListResource, ImportListBulkResource, IImportList, ImportListDefinition>
{
    public static readonly ImportListResourceMapper ResourceMapper = new();
    public static readonly ImportListBulkResourceMapper BulkResourceMapper = new();

    public ImportListController(IBroadcastSignalRMessage signalRBroadcaster,
        IImportListFactory importListFactory,
        RootFolderExistsValidator rootFolderExistsValidator,
        QualityProfileExistsValidator qualityProfileExistsValidator,
        EditionProfileExistsValidator editionProfileExistsValidator)
        : base(signalRBroadcaster, importListFactory, "importlist", ResourceMapper, BulkResourceMapper)
    {
        SharedValidator.RuleFor(c => c.RootFolderPath).Cascade(CascadeMode.Stop)
            .IsValidPath()
            .SetValidator(rootFolderExistsValidator);

        SharedValidator.RuleFor(c => c.QualityProfileId).Cascade(CascadeMode.Stop)
            .ValidId()
            .SetValidator(qualityProfileExistsValidator);

        SharedValidator.RuleFor(c => c.EditionProfileId).Cascade(CascadeMode.Stop)
            .ValidId()
            .SetValidator(editionProfileExistsValidator);

        SharedValidator.RuleFor(c => c.Language).Cascade(CascadeMode.Stop)
            .NotNull()
            .Must(l => IsoLanguages.Get(l!) != null)
            .WithMessage("Invalid Language value");
    }
}
