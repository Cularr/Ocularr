namespace NzbDrone.Core.Comic
{
    public static class SeriesContentRating
    {
        public static string ToMylarAgeRating(string contentRating) => contentRating?.ToUpperInvariant() switch
        {
            "SUGGESTIVE" => "15+",
            "EROTICA" => "17+",
            "PORNOGRAPHIC" => "Adult",
            _ => null
        };
    }
}
