using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using MimeDetective;

namespace NzbDrone.Core.MediaFiles
{
    public static class ComicContainerInspector
    {
        private const int HeaderBytes = 16 * 1024;

        private static readonly IContentInspector Inspector = new ContentInspectorBuilder
        {
            Definitions = EbookDefinitions.All()
                .Concat(MimeDetective.Definitions.DefaultDefinitions.All())
                .ToImmutableArray()
        }.Build();

        private static readonly HashSet<string> ZipMimeTypes = new()
        {
            "application/zip",
            "application/x-compressed",
            "application/vnd.comicbook+zip"
        };

        private static readonly Dictionary<string, string[]> ExtensionsByMimeType = new()
        {
            { "application/zip", new[] { ".cbz", ".zip" } },
            { "application/x-compressed", new[] { ".cbz", ".zip" } },
            { "application/vnd.comicbook+zip", new[] { ".cbz", ".zip" } },
            { "application/x-rar-compressed", new[] { ".cbr", ".rar" } },
            { "application/vnd.comicbook-rar", new[] { ".cbr", ".rar" } },
            { "application/x-7z-compressed", new[] { ".cb7", ".7z" } },
            { "application/x-cb7", new[] { ".cb7", ".7z" } },
            { "application/x-tar", new[] { ".cbt", ".tar" } }
        };

        public static string GetExtension(string path)
        {
            if (Directory.Exists(path))
            {
                return ComicFolder.Extension;
            }

            var extension = Path.GetExtension(path);

            if (!File.Exists(path))
            {
                return extension;
            }

            string mimeType;

            try
            {
                mimeType = GetMimeType(path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return extension;
            }

            if (mimeType == null || !ExtensionsByMimeType.TryGetValue(mimeType, out var extensions) || extensions.Contains(extension, StringComparer.OrdinalIgnoreCase))
            {
                return extension;
            }

            return extensions[0];
        }

        public static string GetMimeType(string path)
        {
            var header = new byte[HeaderBytes];
            int read;

            using (var stream = File.OpenRead(path))
            {
                read = stream.ReadAtLeast(header, header.Length, false);
            }

            return Inspector.Inspect(header.AsSpan(0, read).ToArray()).ByMimeType().FirstOrDefault()?.MimeType;
        }

        public static bool IsArchive(string path)
        {
            var mimeType = GetMimeType(path);

            return mimeType != null && ExtensionsByMimeType.ContainsKey(mimeType);
        }

        public static bool HasArchiveExtension(string path)
        {
            var extension = Path.GetExtension(path);

            return ExtensionsByMimeType.Values.Any(e => e.Contains(extension, StringComparer.OrdinalIgnoreCase));
        }

        public static bool IsZip(string path)
        {
            var mimeType = GetMimeType(path);

            return mimeType != null && ZipMimeTypes.Contains(mimeType);
        }
    }
}
