using FluentValidation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.Commands;
using NzbDrone.Core.Messaging.Commands;
using Ocularr.Http;

namespace Ocularr.Api.V5.Series;

[V5ApiController("series/editor")]
public class SeriesEditorController : Controller
{
    private readonly ISeriesService _seriesService;
    private readonly IManageCommandQueue _commandQueueManager;
    private readonly SeriesEditorValidator _seriesEditorValidator;
    private readonly ISeriesTranslationService _seriesTranslationService;
    private readonly IExternalLinkService _externalLinkService;

    public SeriesEditorController(ISeriesService seriesService, IManageCommandQueue commandQueueManager, SeriesEditorValidator seriesEditorValidator, ISeriesTranslationService seriesTranslationService, IExternalLinkService externalLinkService)
    {
        _seriesService = seriesService;
        _commandQueueManager = commandQueueManager;
        _seriesEditorValidator = seriesEditorValidator;
        _seriesTranslationService = seriesTranslationService;
        _externalLinkService = externalLinkService;
    }

    [HttpPut]
    [Consumes("application/json")]
    [Produces("application/json")]
    public Results<Ok<List<SeriesResource>>, BadRequest> SaveAll([FromBody] SeriesEditorResource resource)
    {
        var seriesToUpdate = _seriesService.GetSeries(resource.SeriesIds);
        var seriesToMove = new List<BulkMoveSeries>();
        var seriesToRefresh = new List<int>();

        foreach (var series in seriesToUpdate)
        {
            if (resource.Monitored.HasValue)
            {
                series.Monitored = resource.Monitored.Value;
            }

            if (resource.MonitorNewItems.HasValue)
            {
                series.MonitorNewItems = resource.MonitorNewItems.Value;
            }

            if (resource.QualityProfileId.HasValue)
            {
                series.QualityProfileId = resource.QualityProfileId.Value;
            }

            if (resource.Ordering.HasValue)
            {
                if (series.Ordering != resource.Ordering.Value)
                {
                    seriesToRefresh.Add(series.Id);
                }

                series.Ordering = resource.Ordering.Value;
            }

            if (resource.VolumeFolder.HasValue)
            {
                series.VolumeFolder = resource.VolumeFolder.Value;
            }

            if (resource.RootFolderPath.IsNotNullOrWhiteSpace())
            {
                series.RootFolderPath = resource.RootFolderPath;
                seriesToMove.Add(new BulkMoveSeries
                {
                    SeriesId = series.Id,
                    SourcePath = series.Path
                });
            }

            if (resource.Language != null)
            {
                if (series.Language != resource.Language)
                {
                    seriesToRefresh.Add(series.Id);
                }

                series.Language = resource.Language;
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

        if (resource.MoveFiles && seriesToMove.Any())
        {
            _commandQueueManager.Push(new BulkMoveSeriesCommand
            {
                DestinationRootFolder = resource.RootFolderPath,
                Series = seriesToMove
            });
        }

        var updatedSeries = _seriesService.UpdateSeries(seriesToUpdate, !resource.MoveFiles).ToResource();

        if (seriesToRefresh.Any())
        {
            _commandQueueManager.Push(new RefreshSeriesCommand(seriesToRefresh.Distinct().ToList(), false));
        }

        updatedSeries.PopulateTranslations(_seriesTranslationService.GetTranslations());
        updatedSeries.ForEach(s => s.PopulateExternalLinks(_externalLinkService));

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
