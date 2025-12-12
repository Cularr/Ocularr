using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.Organizer
{
    public class NamingConfig : ModelBase
    {
        public static NamingConfig Default => new NamingConfig
        {
            RenameEpisodes = false,
            ReplaceIllegalCharacters = true,
            ColonReplacementFormat = ColonReplacementFormat.Smart,
            CustomColonReplacementFormat = string.Empty,
            MultiEpisodeStyle = MultiEpisodeStyle.PrefixedRange,
            HierarchicalEpisodeFormat = "{Series Title} - Vol{volume:00} Ch{episode:00} - {Episode Title} {Quality Full}",
            ChronologicalEpisodeFormat = "{Series Title} - {Release-Date} - {Episode Title} {Quality Full}",
            SequentialEpisodeFormat = "{Series Title} - Vol{volume:00}Ch{episode:00} - {Episode Title} {Quality Full}",
            SeriesFolderFormat = "{Series Title}",
            VolumeFolderFormat = "Volume {volume}",
            SpecialsFolderFormat = "Specials"
        };

        public bool RenameEpisodes { get; set; }
        public bool ReplaceIllegalCharacters { get; set; }
        public ColonReplacementFormat ColonReplacementFormat { get; set; }
        public string CustomColonReplacementFormat { get; set; }
        public MultiEpisodeStyle MultiEpisodeStyle { get; set; }
        public string HierarchicalEpisodeFormat { get; set; }
        public string ChronologicalEpisodeFormat { get; set; }
        public string SequentialEpisodeFormat { get; set; }
        public string SeriesFolderFormat { get; set; }
        public string VolumeFolderFormat { get; set; }
        public string SpecialsFolderFormat { get; set; }
    }
}
