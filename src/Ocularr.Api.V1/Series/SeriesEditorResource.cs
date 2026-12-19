using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;

namespace Ocularr.Api.V1.Series;

public class SeriesEditorResource
{
    public List<int> SeriesIds { get; set; } = [];
    public bool? Monitored { get; set; }
    public NewItemMonitorTypes? MonitorNewItems { get; set; }
    public int? QualityProfileId { get; set; }
    public int? EditionProfileId { get; set; }
    public Language? Language { get; set; }
    public bool? VolumeFolder { get; set; }
    public bool? EditionFolder { get; set; }
    public string? RootFolderPath { get; set; }
    public List<int> Tags { get; set; } = [];
    public ApplyTags ApplyTags { get; set; }
    public bool MoveFiles { get; set; }
    public bool DeleteFiles { get; set; }
    public bool AddImportListExclusion { get; set; }
}
