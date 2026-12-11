using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Organizer
{
    public class NamingConfig : ModelBase
    {
        public static NamingConfig Default => new NamingConfig
        {
            RenameChapters = false,
            ReplaceIllegalCharacters = true,
            ColonReplacementFormat = ColonReplacementFormat.Smart,
            CustomColonReplacementFormat = string.Empty,
            MultiChapterStyle = MultiChapterStyle.PrefixedRange,
            HierarchicalChapterFormat = "{Series Title} - Vol{volume:00} Ch{chapter:00} {Quality Full}",
            ChronologicalChapterFormat = "{Series Title} - {Release-Date} - {Linked Series Title }Vol{volume:00} Ch{chapter:00} {Quality Full}",
            SequentialChapterFormat = "{Series Title} - Vol{volume:00}Ch{chapter:00} {Quality Full}",
            SeriesFolderFormat = "{Series Title}",
            EditionFolderFormat = "{Edition Full}",
            VolumeFolderFormat = "Volume {volume}",
            SpecialsFolderFormat = "Specials"
        };

        public bool RenameChapters { get; set; }
        public bool ReplaceIllegalCharacters { get; set; }
        public ColonReplacementFormat ColonReplacementFormat { get; set; }
        public string CustomColonReplacementFormat { get; set; }
        public MultiChapterStyle MultiChapterStyle { get; set; }
        public string HierarchicalChapterFormat { get; set; }
        public string ChronologicalChapterFormat { get; set; }
        public string SequentialChapterFormat { get; set; }
        public string SeriesFolderFormat { get; set; }
        public string EditionFolderFormat { get; set; }
        public string VolumeFolderFormat { get; set; }
        public string SpecialsFolderFormat { get; set; }
    }
}
