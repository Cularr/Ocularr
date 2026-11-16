namespace NzbDrone.Core.Works
{
    public enum WorkKind
    {
        Unknown = 0,
        Chapter = 1,
        Volume = 2,

        // TODO: Bind weekly magazines to the chapters they print in other series (cross-series references)
        Magazine = 3,
        PartialChapter = 4
    }
}
