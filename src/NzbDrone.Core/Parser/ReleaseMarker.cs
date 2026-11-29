using System;
using System.IO;
using System.Text.RegularExpressions;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;

namespace NzbDrone.Core.Parser;

public sealed class ReleaseMarker
{
    private readonly Regex _markerRegex;
    private readonly Regex _removeRegex;
    private readonly Regex _wordRegex;
    private readonly Func<ParsedWorkInfo, bool> _parsedMarker;
    private readonly Regex _notationRegex;

    public ReleaseMarker(string pattern, Func<ParsedWorkInfo, bool> parsedMarker, Regex notationRegex = null)
    {
        _markerRegex = new Regex($@"\b(?:{pattern})\b", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        _removeRegex = new Regex($@"[ ._-]*[(\[][^)\]]*?(?<![a-z0-9])(?:{pattern})(?![a-z0-9])[^)\]]*[)\]]|[ ._-]+(?<![a-z0-9])(?:{pattern})(?![a-z0-9])[ ._-]*$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);
        _wordRegex = new Regex($@"(?<![a-z0-9])(?:{pattern})(?![a-z0-9])", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        _parsedMarker = parsedMarker;
        _notationRegex = notationRegex;
    }

    public bool IsMatch(string title)
    {
        if (title.IsNullOrWhiteSpace())
        {
            return false;
        }

        title = FileExtensions.RemoveFileExtension(ReleaseTitleNormalizer.NormalizeDigits(title)).Replace('_', ' ');

        return _markerRegex.IsMatch(title) || _notationRegex?.IsMatch(title) == true;
    }

    public bool IsInFolder(string path)
    {
        return path.IsNotNullOrWhiteSpace() && IsMatch(Path.GetFileName(Path.GetDirectoryName(path)));
    }

    public bool HasMarker(LocalWork localWork)
    {
        return IsMatch(localWork.SceneName) ||
               IsMatch(Path.GetFileName(localWork.Path)) ||
               IsInFolder(localWork.Path) ||
               IsMatch(localWork.DownloadItem?.Title) ||
               IsParsed(localWork.FileChapterInfo) ||
               IsParsed(localWork.FolderChapterInfo) ||
               IsParsed(localWork.DownloadClientChapterInfo);
    }

    public string Remove(string title)
    {
        return title.IsNullOrWhiteSpace() ? title : _removeRegex.Replace(title, string.Empty);
    }

    public string RemoveWords(string text)
    {
        return text.IsNullOrWhiteSpace() ? text : _wordRegex.Replace(text, string.Empty);
    }

    private bool IsParsed(ParsedWorkInfo parsedWorkInfo)
    {
        return parsedWorkInfo != null && _parsedMarker(parsedWorkInfo);
    }
}
