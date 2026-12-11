using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Organizer;
using Ocularr.Http;
using Ocularr.Http.REST;
using Ocularr.Http.REST.Attributes;

namespace Ocularr.Api.V1.Settings;

[V1ApiController("settings/naming")]
public class NamingSettingsController : RestController<NamingSettingsResource>
{
    private readonly INamingConfigService _namingConfigService;
    private readonly IFilenameSampleService _filenameSampleService;
    private readonly IFilenameValidationService _filenameValidationService;

    public NamingSettingsController(INamingConfigService namingConfigService,
                              IFilenameSampleService filenameSampleService,
                              IFilenameValidationService filenameValidationService)
    {
        _namingConfigService = namingConfigService;
        _filenameSampleService = filenameSampleService;
        _filenameValidationService = filenameValidationService;

        SharedValidator.RuleFor(c => c.MultiChapterStyle).InclusiveBetween(0, 5);
        SharedValidator.RuleFor(c => c.HierarchicalChapterFormat).ValidChapterFormat();
        SharedValidator.RuleFor(c => c.ChronologicalChapterFormat).ValidChronologicalChapterFormat();
        SharedValidator.RuleFor(c => c.SequentialChapterFormat).ValidSequentialChapterFormat();
        SharedValidator.RuleFor(c => c.SeriesFolderFormat).ValidSeriesFolderFormat();
        SharedValidator.RuleFor(c => c.EditionFolderFormat).ValidEditionFolderFormat();
        SharedValidator.RuleFor(c => c.VolumeFolderFormat).ValidVolumeFolderFormat();
        SharedValidator.RuleFor(c => c.SpecialsFolderFormat).ValidSpecialsFolderFormat();
        SharedValidator.RuleFor(c => c.CustomColonReplacementFormat).ValidCustomColonReplacement().When(c => c.ColonReplacementFormat == (int)ColonReplacementFormat.Custom);
    }

    protected override NamingSettingsResource GetResourceById(int id)
    {
        return _namingConfigService.GetConfig().ToResource();
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<NamingSettingsResource> GetNamingConfig()
    {
        return TypedResults.Ok(GetResourceById(1));
    }

    [RestPutById]
    [Consumes("application/json")]
    public Results<Accepted<NamingSettingsResource>, NotFound> UpdateNamingConfig([FromBody] NamingSettingsResource resource)
    {
        var nameSpec = resource.ToModel();
        ValidateFormatResult(nameSpec);

        _namingConfigService.Save(nameSpec);

        return TypedAccepted(resource.Id);
    }

    [HttpGet("examples")]
    [Produces("application/json")]
    public Ok<NamingExampleResource> GetExamples([FromQuery] NamingSettingsResource settings)
    {
        if (settings.Id == 0)
        {
            settings = GetResourceById(1);
        }

        var nameSpec = settings.ToModel();
        var sampleResource = new NamingExampleResource();

        var hierarchicalSampleResult = _filenameSampleService.GetHierarchicalSample(nameSpec);
        var multiChapterSampleResult = _filenameSampleService.GetMultiChapterSample(nameSpec);
        var chronologicalSampleResult = _filenameSampleService.GetChronologicalSample(nameSpec);
        var sequentialSampleResult = _filenameSampleService.GetSequentialSample(nameSpec);
        var sequentialMultiSampleResult = _filenameSampleService.GetSequentialMultiChapterSample(nameSpec);

        sampleResource.HierarchicalChapterExample = _filenameValidationService.ValidateHierarchicalFilename(hierarchicalSampleResult) != null
                ? null
                : hierarchicalSampleResult.FileName;

        sampleResource.MultiChapterExample = _filenameValidationService.ValidateHierarchicalFilename(multiChapterSampleResult) != null
                ? null
                : multiChapterSampleResult.FileName;

        sampleResource.ChronologicalChapterExample = _filenameValidationService.ValidateChronologicalFilename(chronologicalSampleResult) != null
                ? null
                : chronologicalSampleResult.FileName;

        sampleResource.SequentialChapterExample = _filenameValidationService.ValidateSequentialFilename(sequentialSampleResult) != null
                ? null
                : sequentialSampleResult.FileName;

        sampleResource.SequentialMultiChapterExample = _filenameValidationService.ValidateSequentialFilename(sequentialMultiSampleResult) != null
                ? null
                : sequentialMultiSampleResult.FileName;

        sampleResource.SeriesFolderExample = nameSpec.SeriesFolderFormat.IsNullOrWhiteSpace()
            ? null
            : _filenameSampleService.GetSeriesFolderSample(nameSpec);

        sampleResource.EditionFolderExample = nameSpec.EditionFolderFormat.IsNullOrWhiteSpace()
            ? null
            : _filenameSampleService.GetEditionFolderSample(nameSpec);

        sampleResource.VolumeFolderExample = nameSpec.VolumeFolderFormat.IsNullOrWhiteSpace()
            ? null
            : _filenameSampleService.GetVolumeFolderSample(nameSpec);

        sampleResource.SpecialsFolderExample = nameSpec.SpecialsFolderFormat.IsNullOrWhiteSpace()
            ? null
            : _filenameSampleService.GetSpecialsFolderSample(nameSpec);

        return TypedResults.Ok(sampleResource);
    }

    private void ValidateFormatResult(NamingConfig nameSpec)
    {
        var hierarchicalSampleResult = _filenameSampleService.GetHierarchicalSample(nameSpec);
        var multiChapterSampleResult = _filenameSampleService.GetMultiChapterSample(nameSpec);
        var chronologicalSampleResult = _filenameSampleService.GetChronologicalSample(nameSpec);
        var sequentialSampleResult = _filenameSampleService.GetSequentialSample(nameSpec);
        var sequentialMultiSampleResult = _filenameSampleService.GetSequentialMultiChapterSample(nameSpec);

        var hierarchicalValidationResult = _filenameValidationService.ValidateHierarchicalFilename(hierarchicalSampleResult);
        var multiChapterValidationResult = _filenameValidationService.ValidateHierarchicalFilename(multiChapterSampleResult);
        var chronologicalValidationResult = _filenameValidationService.ValidateChronologicalFilename(chronologicalSampleResult);
        var sequentialValidationResult = _filenameValidationService.ValidateSequentialFilename(sequentialSampleResult);
        var sequentialMultiValidationResult = _filenameValidationService.ValidateSequentialFilename(sequentialMultiSampleResult);

        var validationFailures = new List<ValidationFailure>();

        validationFailures.AddIfNotNull(hierarchicalValidationResult);
        validationFailures.AddIfNotNull(multiChapterValidationResult);
        validationFailures.AddIfNotNull(chronologicalValidationResult);
        validationFailures.AddIfNotNull(sequentialValidationResult);
        validationFailures.AddIfNotNull(sequentialMultiValidationResult);

        if (validationFailures.Any())
        {
            throw new ValidationException(validationFailures.DistinctBy(v => v.PropertyName).ToArray());
        }
    }
}
