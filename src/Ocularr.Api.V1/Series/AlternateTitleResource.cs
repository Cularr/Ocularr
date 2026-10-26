using NzbDrone.Core.Comic.AlternativeTitles;
using NzbDrone.Core.Languages;

namespace Ocularr.Api.V1.Series;

public class AlternateTitleResource
{
    public string? Title { get; set; }
    public AlternativeTitleType TitleType { get; set; }
    public Language? Language { get; set; }
    public string? Comment { get; set; }
}

public static class AlternateTitleResourceMapper
{
    public static AlternateTitleResource ToResource(this AlternativeTitle alternativeTitle)
    {
        return new AlternateTitleResource
        {
            Title = alternativeTitle.Title,
            TitleType = alternativeTitle.TitleType,
            Language = alternativeTitle.Language,
            Comment = alternativeTitle.Comment
        };
    }
}
