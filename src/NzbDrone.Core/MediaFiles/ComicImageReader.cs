using System;
using System.IO;

namespace NzbDrone.Core.MediaFiles
{
    internal static class ComicImageReader
    {
        public const long MaxImageBytes = 150 * 1024 * 1024;
        public const long MaxSampleBytes = 64 * 1024 * 1024;
        public const long MaxImagePixels = 100_000_000;

        public static string GetMimeType(Stream source)
        {
            var header = new byte[12];
            var read = source.ReadAtLeast(header, header.Length, false);

            if (read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
            {
                return "image/jpeg";
            }

            if (read >= 8 && header[0] == 0x89 && header[1] == 'P' && header[2] == 'N' && header[3] == 'G' && header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A)
            {
                return "image/png";
            }

            if (read >= 6 && header[0] == 'G' && header[1] == 'I' && header[2] == 'F' && header[3] == '8' && (header[4] == '7' || header[4] == '9') && header[5] == 'a')
            {
                return "image/gif";
            }

            if (read >= 2 && header[0] == 'B' && header[1] == 'M')
            {
                return "image/bmp";
            }

            if (read >= 12 && header[0] == 'R' && header[1] == 'I' && header[2] == 'F' && header[3] == 'F' && header[8] == 'W' && header[9] == 'E' && header[10] == 'B' && header[11] == 'P')
            {
                return "image/webp";
            }

            return null;
        }

        public static bool HasImageSignature(ReadOnlySpan<byte> header)
        {
            return header.Length >= 4 &&
                   ((header[0] == 0xFF && header[1] == 0xD8) ||
                    (header[0] == 0x89 && header[1] == 'P' && header[2] == 'N' && header[3] == 'G') ||
                    (header[0] == 'G' && header[1] == 'I' && header[2] == 'F') ||
                    (header[0] == 'B' && header[1] == 'M') ||
                    (header[0] == 'I' && header[1] == 'I' && (header[2] == 42 || header[2] == 43) && header[3] == 0) ||
                    (header[0] == 'M' && header[1] == 'M' && header[2] == 0 && (header[3] == 42 || header[3] == 43)) ||
                    (header[0] == 0xFF && header[1] == 0x4F && header[2] == 0xFF && header[3] == 0x51) ||
                    (header[0] == 0xFF && header[1] == 0x0A) ||
                    (header.Length >= 12 && header[0] == 0 && header[1] == 0 && header[2] == 0 && header[3] == 12 && header[4] == 'J' && header[5] == 'X' && header[6] == 'L' && header[7] == ' ' && header[8] == 0x0D && header[9] == 0x0A && header[10] == 0x87 && header[11] == 0x0A) ||
                    (header.Length >= 8 && header[0] == 0 && header[1] == 0 && header[2] == 0 && header[3] == 12 && header[4] == 'j' && header[5] == 'P' && header[6] == ' ' && header[7] == ' ') ||
                    (header.Length >= 12 && header[0] == 'R' && header[1] == 'I' && header[2] == 'F' && header[3] == 'F' && header[8] == 'W' && header[9] == 'E' && header[10] == 'B' && header[11] == 'P') ||
                    (header.Length >= 12 && header[4] == 'f' && header[5] == 't' && header[6] == 'y' && header[7] == 'p'));
        }
    }
}
