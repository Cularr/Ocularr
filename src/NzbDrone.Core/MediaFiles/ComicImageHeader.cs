using System;
using System.Buffers.Binary;

namespace NzbDrone.Core.MediaFiles
{
    public static class ComicImageHeader
    {
        private static readonly JxlRatio[] JxlRatios = { new(1, 1), new(1, 1), new(12, 10), new(4, 3), new(3, 2), new(16, 9), new(5, 4), new(2, 1) };

        public static bool TryReadSize(ReadOnlySpan<byte> data, out int width, out int height, out string format)
        {
            var size = ReadJpeg2000(data) ?? ReadJxl(data) ?? ReadHeif(data) ?? ReadBmp(data) ?? ReadJpeg(data) ?? ReadPng(data) ?? ReadGif(data) ?? ReadTiff(data) ?? ReadWebp(data);
            var valid = size is { Width: > 0 and <= int.MaxValue, Height: > 0 and <= int.MaxValue };

            width = valid ? (int)size.Value.Width : 0;
            height = valid ? (int)size.Value.Height : 0;
            format = valid ? size.Value.Format : null;

            return valid;
        }

        internal static bool Matches(ReadOnlySpan<byte> data, int offset, string signature)
        {
            if (data.Length < offset + signature.Length)
            {
                return false;
            }

            for (var i = 0; i < signature.Length; i++)
            {
                if (data[offset + i] != signature[i])
                {
                    return false;
                }
            }

            return true;
        }

        private static HeaderDimensions? ReadJpeg2000(ReadOnlySpan<byte> data)
        {
            if (Matches(data, 0, "\u00FF\u004F\u00FF\u0051") && data.Length >= 24)
            {
                var x = ReadUInt32(data, 8);
                var y = ReadUInt32(data, 12);
                var xOffset = ReadUInt32(data, 16);
                var yOffset = ReadUInt32(data, 20);

                return x > xOffset && y > yOffset ? new HeaderDimensions(x - xOffset, y - yOffset, "JPEG 2000") : null;
            }

            return Matches(data, 4, "jP  ") && TryFindBox(data, "jp2h", out var header) && TryFindBox(header, "ihdr", out var ihdr) && ihdr.Length >= 8
                ? new HeaderDimensions(ReadUInt32(ihdr, 4), ReadUInt32(ihdr, 0), "JPEG 2000")
                : null;
        }

        private static HeaderDimensions? ReadJxl(ReadOnlySpan<byte> data)
        {
            var codestream = data;

            if (Matches(data, 4, "JXL "))
            {
                codestream = TryFindBox(data, "jxlc", out var whole) ? whole : TryFindBox(data, "jxlp", out var part) && part.Length > 4 ? part.Slice(4) : default;
            }

            var reader = new JxlBitReader(Matches(codestream, 0, "\u00FF\u000A") ? codestream.Slice(2) : default);

            if (!reader.TryRead(1, out var small) || !reader.TryReadDimension(small == 1, out var height) || !reader.TryRead(3, out var ratio))
            {
                return null;
            }

            var width = height * JxlRatios[ratio].Numerator / JxlRatios[ratio].Denominator;

            if (ratio == 0 && !reader.TryReadDimension(small == 1, out width))
            {
                return null;
            }

            var rotated = reader.TryRead(1, out var allDefault) && allDefault == 0 &&
                          reader.TryRead(1, out var extraFields) && extraFields == 1 &&
                          reader.TryRead(3, out var orientation) && orientation >= 4;

            return rotated ? new HeaderDimensions(height, width, "JPEG XL") : new HeaderDimensions(width, height, "JPEG XL");
        }

        private static HeaderDimensions? ReadHeif(ReadOnlySpan<byte> data)
        {
            if (!Matches(data, 4, "ftyp") || !TryFindBox(data, "meta", out var meta) || meta.Length < 4)
            {
                return null;
            }

            meta = meta.Slice(4);

            if (!TryFindBox(meta, "pitm", out var pitm) || pitm.Length < 6 ||
                !TryFindBox(meta, "iprp", out var iprp) ||
                !TryFindBox(iprp, "ipco", out var ipco) ||
                !TryFindBox(iprp, "ipma", out var ipma) || ipma.Length < 8)
            {
                return null;
            }

            var primary = pitm[0] == 0 ? ReadUInt16(pitm, 4) : pitm.Length >= 8 ? ReadUInt32(pitm, 4) : 0;
            var idLength = ipma[0] < 1 ? 2 : 4;
            var indexLength = (ipma[3] & 1) != 0 ? 2 : 1;
            var count = ReadUInt32(ipma, 4);
            var offset = 8;

            for (ulong i = 0; i < count; i++)
            {
                if (offset + idLength + 1 > ipma.Length)
                {
                    return null;
                }

                var itemId = idLength == 2 ? ReadUInt16(ipma, offset) : ReadUInt32(ipma, offset);
                var associations = ipma[offset + idLength] * indexLength;
                offset += idLength + 1;

                if (offset + associations > ipma.Length)
                {
                    return null;
                }

                if (itemId == primary)
                {
                    return ReadHeifProperties(data, ipco, ipma.Slice(offset, associations), indexLength);
                }

                offset += associations;
            }

            return null;
        }

        private static HeaderDimensions? ReadBmp(ReadOnlySpan<byte> data)
        {
            if (!Matches(data, 0, "BM") || data.Length < 26)
            {
                return null;
            }

            return ReadUInt32(data, 14, true) == 12
                ? new HeaderDimensions(ReadUInt16(data, 18, true), ReadUInt16(data, 20, true), "BMP")
                : new HeaderDimensions((ulong)Math.Abs((long)BinaryPrimitives.ReadInt32LittleEndian(data.Slice(18))), (ulong)Math.Abs((long)BinaryPrimitives.ReadInt32LittleEndian(data.Slice(22))), "BMP");
        }

        private static HeaderDimensions? ReadJpeg(ReadOnlySpan<byte> data)
        {
            var segments = new JpegSegmentReader(data);

            while (segments.TryRead(out var marker, out var segment))
            {
                if (marker is >= 0xC0 and <= 0xCF and not 0xC4 and not 0xC8 and not 0xCC)
                {
                    return segment.Length >= 5 ? new HeaderDimensions(ReadUInt16(segment, 3), ReadUInt16(segment, 1), "JPEG") : null;
                }
            }

            return null;
        }

        private static HeaderDimensions? ReadPng(ReadOnlySpan<byte> data)
        {
            return Matches(data, 0, "\u0089PNG\r") && Matches(data, 12, "IHDR") && data.Length >= 24 ? new HeaderDimensions(ReadUInt32(data, 16), ReadUInt32(data, 20), "PNG") : null;
        }

        private static HeaderDimensions? ReadGif(ReadOnlySpan<byte> data)
        {
            return (Matches(data, 0, "GIF87a") || Matches(data, 0, "GIF89a")) && data.Length >= 10 ? new HeaderDimensions(ReadUInt16(data, 6, true), ReadUInt16(data, 8, true), "GIF") : null;
        }

        private static HeaderDimensions? ReadTiff(ReadOnlySpan<byte> data)
        {
            var littleEndian = Matches(data, 0, "II");

            if ((!littleEndian && !Matches(data, 0, "MM")) || data.Length < 8)
            {
                return null;
            }

            var version = ReadUInt16(data, 2, littleEndian);
            var big = version == 43;

            if ((version != 42 && !big) || (big && data.Length < 16))
            {
                return null;
            }

            var countSize = big ? 8 : 2;
            var entrySize = big ? 20 : 12;
            var valueOffset = big ? 12 : 8;
            var offset = big ? ReadUInt64(data, 8, littleEndian) : ReadUInt32(data, 4, littleEndian);

            if (offset > (ulong)(data.Length - countSize))
            {
                return null;
            }

            var ifd = data.Slice((int)offset);
            var count = big ? ReadUInt64(ifd, 0, littleEndian) : ReadUInt16(ifd, 0, littleEndian);

            if (count > (ulong)((ifd.Length - countSize) / entrySize))
            {
                return null;
            }

            ulong width = 0;
            ulong height = 0;

            for (var i = 0; i < (int)count; i++)
            {
                var entry = ifd.Slice(countSize + (i * entrySize), entrySize);
                var value = ReadUInt16(entry, 2, littleEndian) switch
                {
                    3 => ReadUInt16(entry, valueOffset, littleEndian),
                    4 => ReadUInt32(entry, valueOffset, littleEndian),
                    16 when big => ReadUInt64(entry, valueOffset, littleEndian),
                    _ => 0ul
                };

                switch (ReadUInt16(entry, 0, littleEndian))
                {
                    case 256:
                        width = value;
                        break;
                    case 257:
                        height = value;
                        break;
                }
            }

            return new HeaderDimensions(width, height, "TIFF");
        }

        private static HeaderDimensions? ReadWebp(ReadOnlySpan<byte> data)
        {
            if (!Matches(data, 0, "RIFF") || !Matches(data, 8, "WEBP") || data.Length < 30)
            {
                return null;
            }

            if (Matches(data, 12, "VP8X"))
            {
                return new HeaderDimensions(1 + (ReadUInt16(data, 24, true) | ((ulong)data[26] << 16)), 1 + (ReadUInt16(data, 27, true) | ((ulong)data[29] << 16)), "Webp");
            }

            if (Matches(data, 12, "VP8 ") && Matches(data, 23, "\u009D\u0001\u002A"))
            {
                return new HeaderDimensions(ReadUInt16(data, 26, true) & 0x3FFF, ReadUInt16(data, 28, true) & 0x3FFF, "Webp");
            }

            var bits = ReadUInt32(data, 21, true);

            return Matches(data, 12, "VP8L") && data[20] == 0x2F ? new HeaderDimensions((bits & 0x3FFF) + 1, ((bits >> 14) & 0x3FFF) + 1, "Webp") : null;
        }

        private static HeaderDimensions? ReadHeifProperties(ReadOnlySpan<byte> data, ReadOnlySpan<byte> ipco, ReadOnlySpan<byte> indices, int indexLength)
        {
            HeaderDimensions? size = null;
            var rotated = false;

            for (var offset = 0; offset < indices.Length; offset += indexLength)
            {
                var index = indexLength == 2 ? (int)ReadUInt16(indices, offset) & 0x7FFF : indices[offset] & 0x7F;

                if (!TryGetBox(ipco, index, out var type, out var property))
                {
                    continue;
                }

                if (Matches(type, 0, "ispe") && property.Length >= 12)
                {
                    size = new HeaderDimensions(ReadUInt32(property, 4), ReadUInt32(property, 8), Matches(data, 8, "avif") || Matches(data, 8, "avis") ? "AVIF" : "HEIC");
                }
                else if (Matches(type, 0, "irot") && property.Length >= 1)
                {
                    rotated = (property[0] & 1) == 1;
                }
            }

            return rotated && size is { } rotatedSize ? new HeaderDimensions(rotatedSize.Height, rotatedSize.Width, rotatedSize.Format) : size;
        }

        private static bool TryFindBox(ReadOnlySpan<byte> data, string type, out ReadOnlySpan<byte> body)
        {
            var boxes = new BoxReader(data);

            while (boxes.TryRead(out var boxType, out body))
            {
                if (Matches(boxType, 0, type))
                {
                    return true;
                }
            }

            body = default;
            return false;
        }

        private static bool TryGetBox(ReadOnlySpan<byte> data, int index, out ReadOnlySpan<byte> type, out ReadOnlySpan<byte> body)
        {
            var boxes = new BoxReader(data);
            type = default;
            body = default;

            for (var i = 0; i < index; i++)
            {
                if (!boxes.TryRead(out type, out body))
                {
                    return false;
                }
            }

            return index >= 1;
        }

        private static ulong ReadUInt16(ReadOnlySpan<byte> data, int offset, bool littleEndian = false)
        {
            return littleEndian ? BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(offset)) : BinaryPrimitives.ReadUInt16BigEndian(data.Slice(offset));
        }

        private static ulong ReadUInt32(ReadOnlySpan<byte> data, int offset, bool littleEndian = false)
        {
            return littleEndian ? BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(offset)) : BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset));
        }

        private static ulong ReadUInt64(ReadOnlySpan<byte> data, int offset, bool littleEndian = false)
        {
            return littleEndian ? BinaryPrimitives.ReadUInt64LittleEndian(data.Slice(offset)) : BinaryPrimitives.ReadUInt64BigEndian(data.Slice(offset));
        }

        private readonly record struct HeaderDimensions(ulong Width, ulong Height, string Format);

        private sealed record JxlRatio(uint Numerator, uint Denominator);
    }
}
