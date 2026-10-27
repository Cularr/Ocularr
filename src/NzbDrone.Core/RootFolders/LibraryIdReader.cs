using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.RootFolders
{
    public interface ILibraryIdReader
    {
        List<ExternalLink> Read(string folder);
    }

    public class LibraryIdReader : ILibraryIdReader
    {
        private const int MaxArchives = 3;
        private const int MaxLinks = 6;

        private static readonly HashSet<string> ArchiveExtensions = new(StringComparer.OrdinalIgnoreCase) { ".cbz", ".zip", ".cbr", ".rar", ".cb7", ".7z", ".cbt", ".tar" };

        private static readonly Regex UrlRegex = new(@"https?://[^\s,;""'<>]+", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        private readonly IDiskProvider _diskProvider;
        private readonly IComicArchiveService _comicArchiveService;
        private readonly Logger _logger;

        public LibraryIdReader(IDiskProvider diskProvider, IComicArchiveService comicArchiveService, Logger logger)
        {
            _diskProvider = diskProvider;
            _comicArchiveService = comicArchiveService;
            _logger = logger;
        }

        public List<ExternalLink> Read(string folder)
        {
            var links = new List<ExternalLink>();

            if (folder.IsNullOrWhiteSpace() || !_diskProvider.FolderExists(folder))
            {
                return links;
            }

            ReadSeriesJson(Path.Combine(folder, "series.json"), links);
            ReadUrls(ReadText(Path.Combine(folder, "cvinfo")), links, true);

            foreach (var archive in SampleArchives(folder))
            {
                var metadata = _comicArchiveService.ExtractMetadata(archive);
                var metronInfo = metadata?.MetronInfo;
                var source = metronInfo?.Ids?.FirstOrDefault(i => i.IsPrimary)?.Source;

                if (source.IsNotNullOrWhiteSpace() && metronInfo.Series?.Id.IsNotNullOrWhiteSpace() == true)
                {
                    links.Add(new ExternalLink { Name = source, ExternalId = metronInfo.Series.Id.Trim() });
                }

                ReadUrls(metadata?.ComicInfo?.Web, links, false);
            }

            return links.DistinctBy(l => (l.Name, l.ExternalId, l.Url))
                        .Take(MaxLinks)
                        .ToList();
        }

        private void ReadSeriesJson(string path, List<ExternalLink> links)
        {
            var json = ReadText(path);

            if (json == null)
            {
                return;
            }

            try
            {
                using var document = JsonDocument.Parse(json);

                if (document.RootElement.ValueKind == JsonValueKind.Object &&
                    document.RootElement.TryGetProperty("metadata", out var metadata) &&
                    metadata.ValueKind == JsonValueKind.Object &&
                    (metadata.TryGetProperty("comicid", out var cid) || metadata.TryGetProperty("cid", out cid)))
                {
                    var id = cid.ValueKind == JsonValueKind.Number ? cid.GetRawText() : cid.ValueKind == JsonValueKind.String ? cid.GetString() : null;

                    if (id.IsNotNullOrWhiteSpace() && !(long.TryParse(id, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) && number <= 0))
                    {
                        links.Add(new ExternalLink { Name = "ComicVine", ExternalId = id.Trim() });
                    }
                }
            }
            catch (JsonException ex)
            {
                _logger.Debug(ex, "Unable to read {0}", path);
            }
        }

        private static void ReadUrls(string text, List<ExternalLink> links, bool firstOnly)
        {
            if (text.IsNullOrWhiteSpace())
            {
                return;
            }

            foreach (Match match in UrlRegex.Matches(text))
            {
                links.Add(new ExternalLink { Url = match.Value });

                if (firstOnly)
                {
                    return;
                }
            }
        }

        private string ReadText(string path)
        {
            try
            {
                return _diskProvider.FileExists(path) ? _diskProvider.ReadAllText(path) : null;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.Debug(ex, "Unable to read {0}", path);
                return null;
            }
        }

        private List<string> SampleArchives(string folder)
        {
            List<string> archives;

            try
            {
                archives = _diskProvider.GetFiles(folder, false)
                                        .Where(f => ArchiveExtensions.Contains(Path.GetExtension(f)))
                                        .OrderBy(f => Path.GetFileName(f), ComicPageComparer.Instance)
                                        .ToList();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.Debug(ex, "Unable to list files in {0}", folder);
                return new List<string>();
            }

            if (archives.Count <= MaxArchives)
            {
                return archives;
            }

            return new[] { 0, archives.Count / 2, archives.Count - 1 }.Select(i => archives[i]).ToList();
        }
    }
}
