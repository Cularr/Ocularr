namespace NzbDrone.Core.Qualities
{
    public enum QualitySource
    {
        Unknown = 0,
        Cam = 2,        // Pictures
        WebRip = 4,     // Aggregator sites
        Scan = 6,       // Generic scans
        Retail = 8,     // Volume scans
        Hybrid = 10,    // Mixed sources
        Digital = 12,   // Official digital
        Master = 14     // Publisher source files
    }
}
