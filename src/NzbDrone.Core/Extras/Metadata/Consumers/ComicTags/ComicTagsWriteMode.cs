using NzbDrone.Core.Annotations;

namespace NzbDrone.Core.Extras.Metadata.Consumers.ComicTags
{
    public enum ComicTagsWriteMode
    {
        [FieldOption(label: "WriteComicTagsNewFiles")]
        NewFiles = 1,

        [FieldOption(label: "WriteComicTagsAllFiles")]
        AllFiles = 2,

        [FieldOption(label: "WriteComicTagsSync")]
        Sync = 3
    }
}
