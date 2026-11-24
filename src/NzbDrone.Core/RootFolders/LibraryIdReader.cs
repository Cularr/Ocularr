using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.RootFolders
{
    public interface ILibraryIdReader
    {
        List<ExternalLink> ReadSidecars(string folder);
    }

    public class LibraryIdReader : ILibraryIdReader
    {
        private readonly IDiskProvider _diskProvider;
        private readonly Logger _logger;

        public LibraryIdReader(IDiskProvider diskProvider, Logger logger)
        {
            _diskProvider = diskProvider;
            _logger = logger;
        }

        public List<ExternalLink> ReadSidecars(string folder)
        {
            var links = new List<ExternalLink>();

            if (folder.IsNullOrWhiteSpace() || !_diskProvider.FolderExists(folder))
            {
                return links;
            }

            ReadSeriesJson(Path.Combine(folder, "series.json"), links);
            ComicMetadataLinks.ReadUrls(ReadText(Path.Combine(folder, "cvinfo")), links, true);

            return links;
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
    }
}
