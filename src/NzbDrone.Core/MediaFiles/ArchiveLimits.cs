using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NzbDrone.Common.Extensions;
using SharpCompress.Archives;
using SharpCompress.Common;

namespace NzbDrone.Core.MediaFiles
{
    public static class ArchiveLimits
    {
        public const int MaxEntries = 10_000;
        public const int MaxEntryNameLength = 1024;
        public const long MaxTextEntryBytes = 2 * 1024 * 1024;

        public static long Copy(Stream input, Stream output, long written, long maxBytes, long maxEntryBytes = long.MaxValue)
        {
            var buffer = new byte[81920];
            long entry = 0;
            int read;

            while ((read = input.Read(buffer, 0, buffer.Length)) > 0)
            {
                written += read;
                entry += read;

                if (written > maxBytes)
                {
                    throw new InvalidDataException($"Archive unpacks to more than {maxBytes} bytes");
                }

                if (entry > maxEntryBytes)
                {
                    throw new InvalidDataException($"Archive entry is larger than {maxEntryBytes} bytes");
                }

                output.Write(buffer, 0, read);
            }

            return written;
        }

        public static IEnumerable<ArchiveEntrySource> InOrder(IArchive archive)
        {
            if (archive.IsSolid || archive.Type == ArchiveType.SevenZip)
            {
                using var reader = archive.ExtractAllEntries();

                while (reader.MoveToNextEntry())
                {
                    yield return new ArchiveEntrySource(reader.Entry, reader.OpenEntryStream);
                }

                yield break;
            }

            foreach (var entry in archive.Entries)
            {
                yield return new ArchiveEntrySource(entry, entry.OpenEntryStream);
            }
        }

        public static bool IsLink(IEntry entry)
        {
            if (entry.LinkTarget.IsNotNullOrWhiteSpace())
            {
                return true;
            }

            try
            {
                return entry.Attrib is { } attrib && ((attrib >> 16) & 0xF000) == 0xA000;
            }
            catch (NotImplementedException)
            {
                return false;
            }
        }

        public static string[] GetSafeSegments(string key)
        {
            if (key.IsNullOrWhiteSpace() || key.Length > MaxEntryNameLength || key.StartsWith('/') || key.StartsWith('\\'))
            {
                return null;
            }

            var segments = key.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries);

            if (segments.Length == 0 ||
                segments.Any(s => s is "." or ".." || s.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || s.Contains(':') || s.Any(char.IsControl) || s.Trim(' ', '.').Length == 0))
            {
                return null;
            }

            return segments;
        }
    }
}
