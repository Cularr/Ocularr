namespace NzbDrone.Core.MetadataSource.Gutter.Resource
{
    public record TitleResource(
        string Title,
        string Language,
        int Kind,
        bool Primary,
        string Note,
        string Overview);
}
