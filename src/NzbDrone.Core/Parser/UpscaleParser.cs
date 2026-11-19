using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;

namespace NzbDrone.Core.Parser;

public static class UpscaleParser
{
    internal static readonly ReleaseMarker Marker = new("upscaled?|waifu2x", p => p.Upscaled);

    private static readonly Regex UpscaledPageRegex = new(@"waifu2x|\(noise_scale\)|\(scale\)\(x\d",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static bool IsUpscaled(string title)
    {
        return Marker.IsMatch(title);
    }

    public static bool IsInUpscaledFolder(string path)
    {
        return Marker.IsInFolder(path);
    }

    public static bool HasUpscaleMarker(LocalWork localWork)
    {
        return Marker.HasMarker(localWork);
    }

    public static bool IsUpscaledPage(string name)
    {
        return name.IsNotNullOrWhiteSpace() && UpscaledPageRegex.IsMatch(Path.GetFileName(name));
    }

    public static string RemoveUpscaleMarkers(string title)
    {
        return Marker.Remove(title);
    }

    public static QualityModel ParseFileQuality(string path)
    {
        var quality = QualityParser.ParseQuality(path);

        if (IsUpscaled(Path.GetFileName(path)) || IsInUpscaledFolder(path))
        {
            quality.Quality = RemapQuality(quality.Quality);
        }

        return quality;
    }

    public static void RemapReleaseQuality(ParsedWorkInfo parsedWorkInfo)
    {
        if (parsedWorkInfo is { Upscaled: true, Quality: not null })
        {
            parsedWorkInfo.Quality.Quality = RemapQuality(parsedWorkInfo.Quality.Quality);
        }
    }

    public static Quality RemapQuality(Quality quality)
    {
        return quality == null || !IsOfficial(quality.Source, quality.Tier) ? quality : FindUpscaled(quality.Source, quality.Tier) ?? quality;
    }

    public static Quality FindUpscaledQuality(QualitySource source, ResolutionTier tier)
    {
        return FindUpscaled(source, tier) ?? QualityFinder.FindBySourceAndResolution(source, tier);
    }

    private static bool IsOfficial(QualitySource source, ResolutionTier tier)
    {
        return tier != ResolutionTier.Vector && source is QualitySource.Digital or QualitySource.Hybrid or QualitySource.Master;
    }

    private static Quality FindUpscaled(QualitySource source, ResolutionTier tier)
    {
        if (!IsOfficial(source, tier))
        {
            return null;
        }

        return Quality.All.SingleOrDefault(q => q.Source == QualitySource.WebRip && q.Tier == tier) ??
               Quality.All.SingleOrDefault(q => q.Source == QualitySource.Scan && q.Tier == tier);
    }
}
