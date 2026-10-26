using NzbDrone.Core.Qualities;
using NzbDrone.Core.Statistics;

namespace Ocularr.Api.V1.Statistics;

public class QualityStatisticsResource
{
    public required Quality Quality { get; set; }
    public int WorkFileCount { get; set; }
    public long SizeOnDisk { get; set; }
}

public static class QualityStatisticsResourceMapper
{
    public static QualityStatisticsResource MapToResource(this QualityStatistics model)
    {
        return new QualityStatisticsResource
        {
            Quality = model.Quality,
            WorkFileCount = model.WorkFileCount,
            SizeOnDisk = model.SizeOnDisk
        };
    }
}
