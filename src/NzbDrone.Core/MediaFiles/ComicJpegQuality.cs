using System;

namespace NzbDrone.Core.MediaFiles
{
    internal static class ComicJpegQuality
    {
        private static readonly int[] Luminance =
        {
            16, 11, 10, 16, 24, 40, 51, 61, 12, 12, 14, 19, 26, 58, 60, 55,
            14, 13, 16, 24, 40, 57, 69, 56, 14, 17, 22, 29, 51, 87, 80, 62,
            18, 22, 37, 56, 68, 109, 103, 77, 24, 35, 55, 64, 81, 104, 113, 92,
            49, 64, 78, 87, 103, 121, 120, 101, 72, 92, 95, 98, 112, 100, 103, 99
        };

        private static readonly int[] NaturalOrder =
        {
            0, 1, 8, 16, 9, 2, 3, 10, 17, 24, 32, 25, 18, 11, 4, 5,
            12, 19, 26, 33, 40, 48, 41, 34, 27, 20, 13, 6, 7, 14, 21, 28,
            35, 42, 49, 56, 57, 50, 43, 36, 29, 22, 15, 23, 30, 37, 44, 51,
            58, 59, 52, 45, 38, 31, 39, 46, 53, 60, 61, 54, 47, 55, 62, 63
        };

        public static int? Read(ReadOnlySpan<byte> data)
        {
            var segments = new JpegSegmentReader(data);

            while (segments.TryRead(out var marker, out var segment))
            {
                if (marker == 0xDB && TryReadTable(segment, out var table))
                {
                    return Match(table);
                }
            }

            return null;
        }

        private static bool TryReadTable(ReadOnlySpan<byte> segment, out int[] table)
        {
            table = null;
            var offset = 0;

            while (offset < segment.Length)
            {
                var wide = segment[offset] >> 4 != 0;
                var size = wide ? 128 : 64;

                if (offset + 1 + size > segment.Length)
                {
                    return false;
                }

                if ((segment[offset] & 0x0F) == 0)
                {
                    table = new int[64];

                    for (var i = 0; i < 64; i++)
                    {
                        table[i] = wide ? (segment[offset + 1 + (2 * i)] << 8) | segment[offset + 2 + (2 * i)] : segment[offset + 1 + i];
                    }

                    return true;
                }

                offset += 1 + size;
            }

            return false;
        }

        private static int Match(int[] table)
        {
            var best = 1;
            var bestError = long.MaxValue;

            for (var quality = 1; quality <= 100; quality++)
            {
                var scale = quality < 50 ? 5000 / quality : 200 - (2 * quality);
                long error = 0;

                for (var i = 0; i < 64; i++)
                {
                    var expected = Math.Clamp(((Luminance[NaturalOrder[i]] * scale) + 50) / 100, 1, 255);
                    error += Math.Abs(table[i] - expected);
                }

                if (error < bestError)
                {
                    best = quality;
                    bestError = error;
                }
            }

            return best;
        }
    }
}
