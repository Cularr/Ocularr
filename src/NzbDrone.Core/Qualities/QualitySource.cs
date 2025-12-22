namespace NzbDrone.Core.Qualities
{
    public enum QualitySource
    {
        Unknown = 0,
        WebRip = 1,      // Aggregator sites
        Scan = 2,        // Generic scans
        Retail = 3,      // Volume scans
        Hybrid = 4,      // Mixed sources
        Digital = 5,     // Official digital
        Master = 6       // Publisher source files
    }
}
