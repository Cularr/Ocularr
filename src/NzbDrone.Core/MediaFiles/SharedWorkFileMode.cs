namespace NzbDrone.Core.MediaFiles
{
    public enum SharedWorkFileMode
    {
        HardLink = 0,
        HardLinkOrCopy = 1,
        None = 2
    }
}
