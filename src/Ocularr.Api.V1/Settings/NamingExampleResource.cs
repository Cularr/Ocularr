using NzbDrone.Core.Organizer;

namespace Ocularr.Api.V1.Settings;

public class NamingExampleResource
{
    public string? HierarchicalChapterExample { get; set; }
    public string? MultiChapterExample { get; set; }
    public string? ChronologicalChapterExample { get; set; }
    public string? SequentialChapterExample { get; set; }
    public string? SequentialMultiChapterExample { get; set; }
    public string? SeriesFolderExample { get; set; }
    public string? EditionFolderExample { get; set; }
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

            RenameChapters = model.RenameChapters,
            ReplaceIllegalCharacters = model.ReplaceIllegalCharacters,
            ColonReplacementFormat = (int)model.ColonReplacementFormat,
            CustomColonReplacementFormat = model.CustomColonReplacementFormat,
            MultiChapterStyle = (int)model.MultiChapterStyle,
            HierarchicalChapterFormat = model.HierarchicalChapterFormat,
            ChronologicalChapterFormat = model.ChronologicalChapterFormat,
            SequentialChapterFormat = model.SequentialChapterFormat,
            SeriesFolderFormat = model.SeriesFolderFormat,
            EditionFolderFormat = model.EditionFolderFormat,
            VolumeFolderFormat = model.VolumeFolderFormat,
            SpecialsFolderFormat = model.SpecialsFolderFormat
        };
    }

    public static NamingConfig ToModel(this NamingSettingsResource resource)
    {
        return new NamingConfig
        {
            Id = resource.Id,

            RenameChapters = resource.RenameChapters,
            ReplaceIllegalCharacters = resource.ReplaceIllegalCharacters,
            MultiChapterStyle = (MultiChapterStyle)resource.MultiChapterStyle,
            ColonReplacementFormat = (ColonReplacementFormat)resource.ColonReplacementFormat,
            CustomColonReplacementFormat = resource.CustomColonReplacementFormat ?? "",
            HierarchicalChapterFormat = resource.HierarchicalChapterFormat,
            ChronologicalChapterFormat = resource.ChronologicalChapterFormat,
            SequentialChapterFormat = resource.SequentialChapterFormat,
            SeriesFolderFormat = resource.SeriesFolderFormat,
            EditionFolderFormat = resource.EditionFolderFormat,
            VolumeFolderFormat = resource.VolumeFolderFormat,
            SpecialsFolderFormat = resource.SpecialsFolderFormat
        };
    }
}
