namespace NzbDrone.Core.Works
{
    public enum WorkFileState
    {
        Missing = 0,
        Direct = 1,
        Indirect = 2,
        Partial = 3
    }
}
