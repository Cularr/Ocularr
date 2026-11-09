namespace NzbDrone.Core.History
{
    public sealed record ImportedGrab(WorkHistory Grabbed, WorkHistory Imported);
}
