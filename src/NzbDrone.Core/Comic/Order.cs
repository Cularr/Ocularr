namespace NzbDrone.Core.Comic
{
    public enum Order
    {
        Hierarchical = 0,  // Volume → Chapter, etc.
        Chronological = 1, // Ordered by date (e.g., comic strips)
        Sequential = 2, // Continuous numbering (Ch 1, 2, 3...)
    }
}
