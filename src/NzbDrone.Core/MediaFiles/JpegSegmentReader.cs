using System;

namespace NzbDrone.Core.MediaFiles
{
    internal ref struct JpegSegmentReader
    {
        private readonly ReadOnlySpan<byte> _data;
        private int _position;

        public JpegSegmentReader(ReadOnlySpan<byte> data)
        {
            _data = data;
            _position = ComicImageHeader.Matches(data, 0, "\u00FF\u00D8") ? 2 : data.Length;
        }

        public bool TryRead(out byte marker, out ReadOnlySpan<byte> segment)
        {
            marker = 0;
            segment = default;

            while (_position + 4 <= _data.Length && _data[_position] == 0xFF)
            {
                marker = _data[_position + 1];

                if (marker == 0xFF)
                {
                    _position++;
                    continue;
                }

                var length = (_data[_position + 2] << 8) | _data[_position + 3];

                if (marker is 0xDA or 0xD9 || length < 2 || _position + 2 + length > _data.Length)
                {
                    return false;
                }

                segment = _data.Slice(_position + 4, length - 2);
                _position += 2 + length;

                return true;
            }

            return false;
        }
    }
}
