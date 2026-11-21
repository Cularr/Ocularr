using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.ChapterImport.Manual;
using NzbDrone.Core.Qualities;
using Ocularr.Http;
using Ocularr.Http.REST;

namespace Ocularr.Api.V1.ManualImport;

[V1ApiController]
public class ManualImportController : Controller
{
    private readonly IManualImportService _manualImportService;

    public ManualImportController(IManualImportService manualImportService)
    {
        _manualImportService = manualImportService;
    }

    [HttpGet]
    [Produces("application/json")]
    public Ok<List<ManualImportResource>> GetMediaFiles(string? folder, int? seriesId, int? volumeWorkId = null, int? volumeNumber = null, [FromQuery] string[]? downloadIds = null, bool filterExistingFiles = true)
    {
        if (seriesId.HasValue && downloadIds == null && volumeNumber.HasValue && !volumeWorkId.HasValue)
        {
            return TypedResults.Ok(_manualImportService.GetYearMediaFiles(seriesId.Value, volumeNumber.Value)
                .ToResource()
                .Select(AddQualityWeight)
                .ToList());
        }

        if (seriesId.HasValue && downloadIds == null)
        {
            return TypedResults.Ok(_manualImportService.GetMediaFiles(seriesId.Value, volumeWorkId)
                .ToResource()
                .Select(AddQualityWeight)
                .ToList());
        }

        if (downloadIds != null && downloadIds.Any())
        {
            var files = new List<ManualImportItem>();

            foreach (var downloadId in downloadIds.Distinct())
            {
                files.AddRange(_manualImportService.GetMediaFiles(null, downloadId, seriesId, filterExistingFiles));
            }

            return TypedResults.Ok(files.ToResource()
                .Select(AddQualityWeight)
                .ToList());
        }

        return TypedResults.Ok(_manualImportService.GetMediaFiles(folder, null, seriesId, filterExistingFiles)
            .ToResource()
            .Select(AddQualityWeight)
            .ToList());
    }

    [HttpPost]
    [Consumes("application/json")]
    public Results<Ok<List<ManualImportResource>>, BadRequest> ReprocessItems([FromBody] List<ManualImportReprocessResource> items)
    {
        if (items is { Count: 0 })
        {
            throw new BadRequestException("items must be provided");
        }

        var updatedItems = new List<ManualImportItem>();

        foreach (var item in items)
        {
            var processedItem = _manualImportService.ReprocessItem(item.Path, item.DownloadId, item.SeriesId, item.VolumeNumber, item.WorkIds ?? new List<int>(), item.ReleaseGroup, item.Quality, item.Languages, item.IndexerFlags, item.ReleaseType);

            // Only use the processed item's languages, quality, and release group if the user hasn't specified them.
            // Languages won't be returned when reprocessing if the volume/chapter isn't filled in yet and we don't want to return no languages to the client.
            if (processedItem.Languages.Empty() || item.Languages.Count > 1 || (item.Languages.SingleOrDefault() ?? Language.Unknown) == Language.Unknown)
            {
                processedItem.Languages = item.Languages;
            }

            if (item.Quality != null && item.Quality.Quality != Quality.Unknown)
            {
                processedItem.Quality = item.Quality;
            }

            if (item.ReleaseGroup != null)
            {
                processedItem.ReleaseGroup = item.ReleaseGroup;
            }

            if (item.VolumeNumber.HasValue && !processedItem.VolumeNumber.HasValue)
            {
                processedItem.VolumeNumber = item.VolumeNumber;
            }

            if (item.RelativePath.IsNotNullOrWhiteSpace())
            {
                processedItem.RelativePath = item.RelativePath;
            }

            updatedItems.Add(processedItem);
        }

        return TypedResults.Ok(updatedItems.ToResource());
    }

    private ManualImportResource AddQualityWeight(ManualImportResource item)
    {
        if (item.Quality != null)
        {
            item.QualityWeight = Quality.DefaultQualityDefinitions.Single(q => q.Quality == item.Quality.Quality).Weight;
            item.QualityWeight += item.Quality.Revision.Real * 10;
            item.QualityWeight += item.Quality.Revision.Version;
        }

        return item;
    }
}
