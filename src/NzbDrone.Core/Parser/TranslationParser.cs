using System.Text.RegularExpressions;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Parser;

public static class TranslationParser
{
    private static readonly Regex MachineTranslationRegex = new(@"\bmtl(?:ed)?\b|\bai[ ._-]?(?:tl|translat(?:ed|ion))\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex FanTranslationRegex = new(@"\bscanlat(?:ions?|ed)\b|\bfan[ ._-]?(?:tl(?:ed)?|translat(?:ed|ions?))\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly Regex TranslationMarkerRegex = new(@"[ ._-]*[(\[][ ._-]*(?<![a-z0-9])(?:scanlat(?:ions?|ed)|fan[ ._-]?(?:tl(?:ed)?|translat(?:ed|ions?))|mtl(?:ed)?|ai[ ._-]?(?:tl|translat(?:ed|ion)))(?![a-z0-9])[ ._-]*[)\]]|[ ._-]+(?<![a-z0-9])(?:scanlat(?:ions?|ed)|fan[ ._-]?(?:tl(?:ed)?|translat(?:ed|ions?))|mtl(?:ed)?|ai[ ._-]?(?:tl|translat(?:ed|ion)))(?![a-z0-9])[ ._-]*$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static string RemoveTranslationMarkers(string title)
    {
        return title.IsNullOrWhiteSpace() ? title : TranslationMarkerRegex.Replace(title, string.Empty);
    }

    public static string RemoveTranslationWords(string text)
    {
        return text.IsNullOrWhiteSpace() ? text : FanTranslationRegex.Replace(MachineTranslationRegex.Replace(text, string.Empty), string.Empty);
    }

    public static bool HasTranslationMarker(string title, TranslationType translationType)
    {
        if (title.IsNullOrWhiteSpace())
        {
            return false;
        }

        title = title.Replace('_', ' ');

        return translationType switch
        {
            TranslationType.Machine => MachineTranslationRegex.IsMatch(title),
            TranslationType.Fan => FanTranslationRegex.IsMatch(title),
            _ => false
        };
    }

    public static TranslationType ParseTranslationType(string title)
    {
        if (title.IsNullOrWhiteSpace())
        {
            return TranslationType.Unknown;
        }

        title = FileExtensions.RemoveFileExtension(title).Replace('_', ' ');

        if (MachineTranslationRegex.IsMatch(title))
        {
            return TranslationType.Machine;
        }

        return FanTranslationRegex.IsMatch(title) ? TranslationType.Fan : TranslationType.Unknown;
    }
}
