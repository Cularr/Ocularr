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

        public static string ToComicInfoAgeRating(string contentRating) => contentRating?.ToUpperInvariant() switch
        {
            "SUGGESTIVE" => "MA15+",
            "EROTICA" => "Mature 17+",
            "PORNOGRAPHIC" => "Adults Only 18+",
            _ => null
        };
    }
}
