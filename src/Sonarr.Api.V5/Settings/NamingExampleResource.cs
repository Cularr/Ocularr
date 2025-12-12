using NzbDrone.Core.Organizer;

namespace Sonarr.Api.V5.Settings;

public class NamingExampleResource
{
    public string? SingleEpisodeExample { get; set; }
    public string? MultiEpisodeExample { get; set; }
    public string? DailyEpisodeExample { get; set; }
    public string? AnimeEpisodeExample { get; set; }
    public string? AnimeMultiEpisodeExample { get; set; }
    public string? SeriesFolderExample { get; set; }
    public string? VolumeFolderExample { get; set; }
    public string? SpecialsFolderExample { get; set; }
}

public static class NamingConfigResourceMapper
{
    public static NamingSettingsResource ToResource(this NamingConfig model)
    {
        return new NamingSettingsResource
        {
            Id = model.Id,

            RenameEpisodes = model.RenameEpisodes,
            ReplaceIllegalCharacters = model.ReplaceIllegalCharacters,
            ColonReplacementFormat = (int)model.ColonReplacementFormat,
            CustomColonReplacementFormat = model.CustomColonReplacementFormat,
            MultiEpisodeStyle = (int)model.MultiEpisodeStyle,
            HierarchicalEpisodeFormat = model.HierarchicalEpisodeFormat,
            ChronologicalEpisodeFormat = model.ChronologicalEpisodeFormat,
            SequentialEpisodeFormat = model.SequentialEpisodeFormat,
            SeriesFolderFormat = model.SeriesFolderFormat,
            VolumeFolderFormat = model.VolumeFolderFormat,
            SpecialsFolderFormat = model.SpecialsFolderFormat
        };
    }

    public static NamingConfig ToModel(this NamingSettingsResource resource)
    {
        return new NamingConfig
        {
            Id = resource.Id,

            RenameEpisodes = resource.RenameEpisodes,
            ReplaceIllegalCharacters = resource.ReplaceIllegalCharacters,
            MultiEpisodeStyle = (MultiEpisodeStyle)resource.MultiEpisodeStyle,
            ColonReplacementFormat = (ColonReplacementFormat)resource.ColonReplacementFormat,
            CustomColonReplacementFormat = resource.CustomColonReplacementFormat ?? "",
            HierarchicalEpisodeFormat = resource.HierarchicalEpisodeFormat,
            ChronologicalEpisodeFormat = resource.ChronologicalEpisodeFormat,
            SequentialEpisodeFormat = resource.SequentialEpisodeFormat,
            SeriesFolderFormat = resource.SeriesFolderFormat,
            VolumeFolderFormat = resource.VolumeFolderFormat,
            SpecialsFolderFormat = resource.SpecialsFolderFormat
        };
    }
}
