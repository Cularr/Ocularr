using System;
using System.Buffers.Binary;

namespace NzbDrone.Core.MediaFiles
{
    internal ref struct BoxReader
    {
        private readonly ReadOnlySpan<byte> _data;
        private int _offset;

        public BoxReader(ReadOnlySpan<byte> data)
        {
            _data = data;
            _offset = 0;
        }

        public bool TryRead(out ReadOnlySpan<byte> type, out ReadOnlySpan<byte> body)
        {
            type = default;
            body = default;

            if (_offset + 8 > _data.Length)
            {
                return false;
            }

            var size = (ulong)BinaryPrimitives.ReadUInt32BigEndian(_data.Slice(_offset));
            var header = 8;

            if (size == 1)
            {
                if (_offset + 16 > _data.Length)
                {
                    return false;
                }

                size = BinaryPrimitives.ReadUInt64BigEndian(_data.Slice(_offset + 8));
                header = 16;
            }
            else if (size == 0)
            {
                size = (ulong)(_data.Length - _offset);
            }

            if (size < (ulong)header || size > (ulong)(_data.Length - _offset))
            {
                return false;
            }

            type = _data.Slice(_offset + 4, 4);
            body = _data.Slice(_offset + header, (int)size - header);
            _offset += (int)size;

            return true;
        }
    }
}
