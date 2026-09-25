namespace Sonarr.Api.V5.Chapters;

public class ChaptersMonitoredResource
{
    public required List<int> ChapterIds { get; set; }
    public bool Monitored { get; set; }
}
