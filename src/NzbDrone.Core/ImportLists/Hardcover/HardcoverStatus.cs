using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.ImportLists.Hardcover
{
    public enum HardcoverStatus
    {
        [FieldOption(label: "All")]
        All = 0,

        [FieldOption(label: "Want to Read")]
        WantToRead = 1,

        [FieldOption(label: "Currently Reading")]
        CurrentlyReading = 2,

        [FieldOption(label: "Read")]
        Read = 3,

        [FieldOption(label: "Paused")]
        Paused = 4,

        [FieldOption(label: "Did Not Finish")]
        DidNotFinish = 5
    }
}
