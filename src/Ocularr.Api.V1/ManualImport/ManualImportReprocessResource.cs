using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using Ocularr.Api.V1.CustomFormats;
using Ocularr.Api.V1.Works;
using Ocularr.Http.REST;

namespace Ocularr.Api.V1.ManualImport;

public class ManualImportReprocessResource : RestResource
{
    public string? Path { get; set; }
    public string? RelativePath { get; set; }
    public int SeriesId { get; set; }
    public int? VolumeNumber { get; set; }
    public List<WorkResource> Works { get; set; } = [];
    public List<int>? WorkIds { get; set; }
    public QualityModel? Quality { get; set; }
    public List<Language> Languages { get; set; } = [];
    public string? ReleaseGroup { get; set; }
    public string? DownloadId { get; set; }
    public List<CustomFormatResource> CustomFormats { get; set; } = [];
    public int CustomFormatScore { get; set; }
    public int IndexerFlags { get; set; }
    public ReleaseType ReleaseType { get; set; }
    public IEnumerable<ImportRejectionResource> Rejections { get; set; } = [];
}
