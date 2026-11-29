using System;
using System.Buffers.Binary;

namespace NzbDrone.Core.MediaFiles
{
    public static class ComicImageHeader
    {
        private static readonly int[] JxlDimensionBits = { 9, 13, 18, 30 };
        private static readonly JxlRatio[] JxlRatios = { new(1, 1), new(1, 1), new(12, 10), new(4, 3), new(3, 2), new(16, 9), new(5, 4), new(2, 1) };

        public static bool TryReadSize(ReadOnlySpan<byte> data, out int width, out int height, out string format)
        {
            width = 0;
            height = 0;
            format = null;

            uint w;
            uint h;

            if (data.Length >= 24 && data[0] == 0xFF && data[1] == 0x4F && data[2] == 0xFF && data[3] == 0x51)
            {
                var x = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(8));
                var y = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(12));
                var xOffset = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(16));
                var yOffset = BinaryPrimitives.ReadUInt32BigEndian(data.Slice(20));

                if (x <= xOffset || y <= yOffset)
                {
                    return false;
                }

                w = x - xOffset;
                h = y - yOffset;
                format = "JPEG 2000";
            }
            else if (data.Length >= 12 && IsType(data.Slice(4), "jP  "))
            {
                if (!TryFindBox(data, "jp2h", out var header) || !TryFindBox(header, "ihdr", out var ihdr) || ihdr.Length < 8)
                {
                    return false;
                }

                h = BinaryPrimitives.ReadUInt32BigEndian(ihdr);
                w = BinaryPrimitives.ReadUInt32BigEndian(ihdr.Slice(4));
                format = "JPEG 2000";
            }
            else if (data.Length >= 2 && data[0] == 0xFF && data[1] == 0x0A)
            {
                if (!TryReadJxlSize(data.Slice(2), out w, out h))
                {
                    return false;
                }

                format = "JPEG XL";
            }
            else if (data.Length >= 12 && IsType(data.Slice(4), "JXL "))
            {
                if (!TryFindJxlCodestream(data, out var codestream) || codestream.Length < 2 || codestream[0] != 0xFF || codestream[1] != 0x0A ||
                    !TryReadJxlSize(codestream.Slice(2), out w, out h))
                {
                    return false;
                }

                format = "JPEG XL";
            }
            else if (data.Length >= 12 && IsType(data.Slice(4), "ftyp"))
            {
                if (!TryReadHeifSize(data, out w, out h))
                {
                    return false;
                }

                format = IsType(data.Slice(8), "avif") || IsType(data.Slice(8), "avis") ? "AVIF" : "HEIC";
            }
            else
            {
                return false;
            }

            if (w == 0 || h == 0 || w > int.MaxValue || h > int.MaxValue)
            {
                format = null;
                return false;
            }

            width = (int)w;
            height = (int)h;

            return true;
        }

        private static bool TryReadHeifSize(ReadOnlySpan<byte> data, out uint width, out uint height)
        {
            width = 0;
            height = 0;

            if (!TryFindBox(data, "meta", out var meta) || meta.Length < 4)
            {
                return false;
            }

            meta = meta.Slice(4);

            if (!TryFindBox(meta, "pitm", out var pitm) || pitm.Length < 6 ||
                !TryFindBox(meta, "iprp", out var iprp) ||
                !TryFindBox(iprp, "ipco", out var ipco) ||
                !TryFindBox(iprp, "ipma", out var ipma) || ipma.Length < 8)
            {
                return false;
            }

            var primary = pitm[0] == 0 ? BinaryPrimitives.ReadUInt16BigEndian(pitm.Slice(4)) : pitm.Length >= 8 ? BinaryPrimitives.ReadUInt32BigEndian(pitm.Slice(4)) : 0u;
            var version = ipma[0];
            var wideIndex = (ipma[3] & 1) != 0;
            var count = BinaryPrimitives.ReadUInt32BigEndian(ipma.Slice(4));
            var offset = 8;
            var rotation = 0;
            var found = false;

            for (uint i = 0; i < count; i++)
            {
                var idLength = version < 1 ? 2 : 4;

                if (offset + idLength + 1 > ipma.Length)
                {
                    return false;
                }

                var itemId = version < 1 ? BinaryPrimitives.ReadUInt16BigEndian(ipma.Slice(offset)) : BinaryPrimitives.ReadUInt32BigEndian(ipma.Slice(offset));
                int associations = ipma[offset + idLength];
                offset += idLength + 1;

                var indexLength = wideIndex ? 2 : 1;

                if (offset + (associations * indexLength) > ipma.Length)
                {
                    return false;
                }

                if (itemId != primary)
                {
                    offset += associations * indexLength;
                    continue;
                }

                for (var a = 0; a < associations; a++)
                {
                    var index = wideIndex ? BinaryPrimitives.ReadUInt16BigEndian(ipma.Slice(offset)) & 0x7FFF : ipma[offset] & 0x7F;
                    offset += indexLength;

                    if (!TryGetBox(ipco, index, out var type, out var property))
                    {
                        continue;
                    }

                    if (type == "ispe" && property.Length >= 12)
                    {
                        width = BinaryPrimitives.ReadUInt32BigEndian(property.Slice(4));
                        height = BinaryPrimitives.ReadUInt32BigEndian(property.Slice(8));
                        found = true;
                    }
                    else if (type == "irot" && property.Length >= 1)
                    {
                        rotation = property[0] & 3;
                    }
                }

                break;
            }

            if (found && rotation % 2 == 1)
            {
                (width, height) = (height, width);
            }

            return found;
        }

        private static bool TryFindJxlCodestream(ReadOnlySpan<byte> data, out ReadOnlySpan<byte> codestream)
        {
            if (TryFindBox(data, "jxlc", out codestream))
            {
                return true;
            }

            if (TryFindBox(data, "jxlp", out var part) && part.Length > 4)
            {
                codestream = part.Slice(4);
                return true;
            }

            codestream = default;
            return false;
        }

        private static bool TryReadJxlSize(ReadOnlySpan<byte> data, out uint width, out uint height)
        {
            width = 0;
            height = 0;

            var reader = new JxlBitReader(data);

            if (!reader.TryRead(1, out var small) || !TryReadJxlDimension(ref reader, small == 1, out height) || !reader.TryRead(3, out var ratio))
            {
                return false;
            }

            if (ratio == 0)
            {
                if (!TryReadJxlDimension(ref reader, small == 1, out width))
                {
                    return false;
                }
            }
            else
            {
                width = (uint)((ulong)height * JxlRatios[ratio].Numerator / JxlRatios[ratio].Denominator);
            }

            if (reader.TryRead(1, out var allDefault) && allDefault == 0 &&
                reader.TryRead(1, out var extraFields) && extraFields == 1 &&
                reader.TryRead(3, out var orientation) && orientation >= 4)
            {
                (width, height) = (height, width);
            }

            return true;
        }

        private static bool TryReadJxlDimension(ref JxlBitReader reader, bool small, out uint value)
        {
            value = 0;

            if (small)
            {
                if (!reader.TryRead(5, out var div8))
                {
                    return false;
                }

                value = (div8 + 1) * 8;
                return true;
            }

            if (!reader.TryRead(2, out var selector) || !reader.TryRead(JxlDimensionBits[selector], out var minusOne))
            {
                return false;
            }

            value = minusOne + 1;
            return true;
        }

        private static bool TryFindBox(ReadOnlySpan<byte> data, string type, out ReadOnlySpan<byte> body)
        {
            for (var index = 1; TryGetBox(data, index, out var boxType, out body); index++)
            {
                if (boxType == type)
                {
                    return true;
                }
            }

            body = default;
            return false;
        }

        private static bool TryGetBox(ReadOnlySpan<byte> data, int index, out string type, out ReadOnlySpan<byte> body)
        {
            type = null;
            body = default;

            var offset = 0;

            for (var i = 1; index >= 1 && offset + 8 <= data.Length; i++)
            {
                var size = (long)BinaryPrimitives.ReadUInt32BigEndian(data.Slice(offset));
                var header = 8;

                if (size == 1)
                {
                    if (offset + 16 > data.Length)
                    {
                        return false;
                    }

                    size = (long)Math.Min(BinaryPrimitives.ReadUInt64BigEndian(data.Slice(offset + 8)), long.MaxValue);
                    header = 16;
                }
                else if (size == 0)
                {
                    size = data.Length - offset;
                }

                if (size < header || size > data.Length - offset)
                {
                    return false;
                }

                if (i == index)
                {
                    type = System.Text.Encoding.ASCII.GetString(data.Slice(offset + 4, 4));
                    body = data.Slice(offset + header, (int)size - header);
                    return true;
                }

                offset += (int)size;
            }

            return false;
        }

        private static bool IsType(ReadOnlySpan<byte> data, string type)
        {
            return data[0] == type[0] && data[1] == type[1] && data[2] == type[2] && data[3] == type[3];
        }

        private sealed record JxlRatio(uint Numerator, uint Denominator);
    }

    internal ref struct JxlBitReader
    {
        private readonly ReadOnlySpan<byte> _data;
        private int _position;

        public JxlBitReader(ReadOnlySpan<byte> data)
        {
            _data = data;
            _position = 0;
        }

        public bool TryRead(int count, out uint value)
        {
            value = 0;

            if (_position + count > _data.Length * 8)
            {
                return false;
            }

            for (var i = 0; i < count; i++, _position++)
            {
                value |= (uint)((_data[_position >> 3] >> (_position & 7)) & 1) << i;
            }

            return true;
        }
    }
}
