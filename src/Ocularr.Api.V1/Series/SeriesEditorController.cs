using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Commands;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Works;
using Ocularr.Http;

namespace Ocularr.Api.V1.Series;

[V1ApiController("series/editor")]
public class SeriesEditorController : Controller
{
    private readonly ISeriesService _seriesService;
    private readonly IManageCommandQueue _commandQueueManager;
    private readonly SeriesEditorValidator _seriesEditorValidator;
    private readonly ISeriesTranslationService _seriesTranslationService;
    private readonly ISeriesExternalLinkService _seriesExternalLinkService;
    private readonly IEditionMonitoredService _editionMonitoredService;
    private readonly IApplyEditionProfileService _applyEditionProfileService;

    public SeriesEditorController(ISeriesService seriesService, IManageCommandQueue commandQueueManager, SeriesEditorValidator seriesEditorValidator, ISeriesTranslationService seriesTranslationService, ISeriesExternalLinkService seriesExternalLinkService, IEditionMonitoredService editionMonitoredService, IApplyEditionProfileService applyEditionProfileService)
    {
        _seriesService = seriesService;
        _commandQueueManager = commandQueueManager;
        _seriesEditorValidator = seriesEditorValidator;
        _seriesTranslationService = seriesTranslationService;
        _seriesExternalLinkService = seriesExternalLinkService;
        _editionMonitoredService = editionMonitoredService;
        _applyEditionProfileService = applyEditionProfileService;
    }

    [HttpPut]
    [Consumes("application/json")]
    [Produces("application/json")]
    public Results<Ok<List<SeriesResource>>, BadRequest> SaveAll([FromBody] SeriesEditorResource resource)
    {
        var seriesToUpdate = _seriesService.GetSeries(resource.SeriesIds);
        var seriesToLocalize = new List<int>();

        foreach (var series in seriesToUpdate)
        {
            if (resource.Monitored.HasValue && series.SelectedCollection?.Value != null)
            {
                series.SelectedCollection.Value.Monitored = resource.Monitored.Value;
            }

            if (resource.MonitorNewItems.HasValue)
            {
                series.MonitorNewItems = resource.MonitorNewItems.Value;
            }

            if (resource.QualityProfileId.HasValue)
            {
                series.QualityProfileId = resource.QualityProfileId.Value;
            }

            if (resource.VolumeFolder.HasValue)
            {
                series.VolumeFolder = resource.VolumeFolder.Value;
            }

            if (resource.EditionFolder.HasValue)
            {
                series.EditionFolder = resource.EditionFolder.Value;
            }

            if (resource.RootFolderPath.IsNotNullOrWhiteSpace())
            {
                series.RootFolderPath = resource.RootFolderPath;
            }

            if (resource.Language != null)
            {
                if (series.Language != resource.Language)
                {
                    seriesToLocalize.Add(series.Id);
                }

                series.Language = resource.Language;
            }

            if (resource.EditionProfileId.HasValue)
            {
                series.EditionProfileId = resource.EditionProfileId.Value;
                _applyEditionProfileService.SelectEdition(series);
            }

            if (resource.Tags != null)
            {
                var newTags = resource.Tags;
                var applyTags = resource.ApplyTags;

                switch (applyTags)
                {
                    case ApplyTags.Add:
                        newTags.ForEach(t => series.Tags.Add(t));
                        break;
                    case ApplyTags.Remove:
                        newTags.ForEach(t => series.Tags.Remove(t));
                        break;
                    case ApplyTags.Replace:
                        series.Tags = new HashSet<int>(newTags);
                        break;
                }
            }

            var validationResult = _seriesEditorValidator.Validate(series);

            if (!validationResult.IsValid)
            {
                throw new ValidationException(validationResult.Errors);
            }
        }

        var updated = _seriesService.UpdateSeries(seriesToUpdate, resource.MoveFiles);

        if (resource.EditionProfileId.HasValue)
        {
            updated.ForEach(_applyEditionProfileService.Apply);
        }

        if (resource.Monitored.HasValue)
        {
            updated.ForEach(s => _editionMonitoredService.SetSelectedEditionMonitored(s, resource.Monitored.Value));
        }

        var updatedSeries = updated.ToResource();

        if (seriesToLocalize.Any())
        {
            _commandQueueManager.Push(new ApplySeriesLanguageCommand(seriesToLocalize));
        }

        updatedSeries.PopulateTranslations(_seriesTranslationService.GetTranslations());
        updatedSeries.ForEach(s => s.PopulateExternalLinks(_seriesExternalLinkService));

        return TypedResults.Ok(updatedSeries);
    }

    [HttpDelete]
    [Consumes("application/json")]
    public NoContent DeleteSeries([FromBody] SeriesEditorResource resource)
    {
        _seriesService.DeleteSeries(resource.SeriesIds, resource.DeleteFiles, resource.AddImportListExclusion);

        return TypedResults.NoContent();
    }
}
