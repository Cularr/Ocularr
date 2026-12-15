using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Validation;
using Ocularr.Http;
using Ocularr.Http.REST;
using Ocularr.Http.REST.Attributes;

namespace Ocularr.Api.V1.CustomFormats;

[V1ApiController]
public class CustomFormatController : RestController<CustomFormatResource>
{
    private readonly ICustomFormatService _formatService;
    private readonly List<ICustomFormatSpecification> _specifications;

    public CustomFormatController(ICustomFormatService formatService,
                                  List<ICustomFormatSpecification> specifications)
    {
        _formatService = formatService;
        _specifications = specifications;

        SharedValidator.RuleFor(c => c.Name).NotEmpty();
        SharedValidator.RuleFor(c => c.Name)
            .Must((v, c) => !_formatService.All().Any(f => f.Name == c && f.Id != v.Id)).WithMessage("Must be unique.");
        SharedValidator.RuleFor(c => c.Specifications).NotEmpty();
        SharedValidator.RuleFor(c => c).Custom((customFormat, context) =>
        {
            if (customFormat.Specifications is null || !customFormat.Specifications.Any())
            {
                context.AddFailure("Must contain at least one Condition");
            }

            if (customFormat.Specifications?.Any(s => s.Name.IsNullOrWhiteSpace()) == true)
            {
                context.AddFailure("Condition name(s) cannot be empty or consist of only spaces");
            }
        });
    }

    protected override CustomFormatResource GetResourceById(int id)
    {
        return _formatService.GetById(id).ToResource(true);
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<List<CustomFormatResource>> GetAll()
    {
        return TypedResults.Ok(_formatService.All().ToResource(true));
    }

    [RestPostById]
    [Consumes("application/json")]
    public Results<Created<CustomFormatResource>, NotFound> Create([FromBody] CustomFormatResource customFormatResource)
    {
        var model = customFormatResource.ToModel(_specifications);

        Validate(model);

        return TypedCreated(_formatService.Insert(model).Id);
    }

    [RestPutById]
    [Consumes("application/json")]
    public Results<Accepted<CustomFormatResource>, NotFound> Update([FromBody] CustomFormatResource resource)
    {
        var model = resource.ToModel(_specifications);

        Validate(model);

        _formatService.Update(model);

        return TypedAccepted(model.Id);
    }

    [RestDeleteById]
    public NoContent DeleteFormat(int id)
    {
        _formatService.Delete(id);

        return TypedResults.NoContent();
    }

    [HttpPut("bulk")]
    [Consumes("application/json")]
    [Produces("application/json")]
    public Ok<List<CustomFormatResource>> UpdateBulk([FromBody] CustomFormatBulkResource resource)
    {
        if (!resource.Ids.Any())
        {
            throw new BadRequestException("ids must be provided");
        }

        var customFormats = resource.Ids.Select(id => _formatService.GetById(id)).ToList();

        customFormats.ForEach(existing =>
        {
            existing.IncludeCustomFormatWhenRenaming = resource.IncludeCustomFormatWhenRenaming ?? existing.IncludeCustomFormatWhenRenaming;
        });

        _formatService.Update(customFormats);

        return TypedResults.Ok(customFormats.ConvertAll(cf => cf.ToResource(true)));
    }

    [HttpDelete("bulk")]
    [Consumes("application/json")]
    public NoContent DeleteBulk([FromBody] CustomFormatBulkResource resource)
    {
        _formatService.Delete(resource.Ids.ToList());

        return TypedResults.NoContent();
    }

    [HttpGet("schema")]
    [Produces("application/json")]
    public Ok<List<CustomFormatSpecificationSchema>> GetTemplates()
    {
        var schema = _specifications.OrderBy(x => x.Order).Select(x => x.ToSchema()).ToList();

        var presets = GetPresets().ToList();

        foreach (var item in schema)
        {
            item.Presets = presets.Where(x => x.GetType().Name == item.Implementation).Select(x => x.ToSchema()).ToList();
        }

        return TypedResults.Ok(schema);
    }

    private void Validate(CustomFormat definition)
    {
        foreach (var validationResult in definition.Specifications.Select(spec => spec.Validate()))
        {
            VerifyValidationResult(validationResult);
        }
    }

    private void VerifyValidationResult(ValidationResult validationResult)
    {
        var result = new NzbDroneValidationResult(validationResult.Errors);

        if (!result.IsValid)
        {
            throw new ValidationException(result.Errors);
        }
    }

    private IEnumerable<ICustomFormatSpecification> GetPresets()
    {
        yield return new ReleaseTitleSpecification
        {
            Name = "Preferred Words",
            Value = @"\b(SPARKS|Framestor)\b"
        };

        yield return new ReleaseTitleSpecification
        {
            Name = "Raw",
            Value = @"[\p{IsHiragana}\p{IsKatakana}\p{IsCJKUnifiedIdeographs}\p{IsHangulSyllables}]|\braws?\b"
        };

        yield return new LanguageSpecification
        {
            Name = "English",
            Value = Language.English.Id
        };

        yield return new ColorSpecification
        {
            Name = "Colored",
            Value = (int)ComicColor.Color
        };

        yield return new TranslationSpecification
        {
            Name = "Fan Translation",
            Value = (int)ComicTranslation.Fan
        };

        yield return new TranslationSpecification
        {
            Name = "Machine Translation",
            Value = (int)ComicTranslation.Machine
        };

        yield return new UpscaleSpecification
        {
            Name = "Upscaled"
        };

        yield return new WebtoonSpecification
        {
            Name = "Webtoon"
        };

        yield return new CoverToCoverSpecification
        {
            Name = "C2C"
        };

        yield return new EditedSpecification
        {
            Name = "Edited"
        };

        yield return new EditionReleaseGroupSpecification
        {
            Name = "Same Release Group"
        };

        var formats = _formatService.All();
        foreach (var format in formats)
        {
            foreach (var condition in format.Specifications)
            {
                var preset = condition.Clone();
                preset.Name = $"{format.Name}: {preset.Name}";
                yield return preset;
            }
        }
    }
}
