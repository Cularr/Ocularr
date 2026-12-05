using System;

namespace NzbDrone.Core.MediaFiles
{
    internal ref struct JxlBitReader
    {
        private static readonly int[] DimensionBits = { 9, 13, 18, 30 };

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

        public bool TryReadDimension(bool small, out ulong value)
        {
            value = 0;

            if (small)
            {
                if (!TryRead(5, out var div8))
                {
                    return false;
                }

                value = ((ulong)div8 + 1) * 8;
                return true;
            }

            if (!TryRead(2, out var selector) || !TryRead(DimensionBits[selector], out var minusOne))
            {
                return false;
            }

            value = (ulong)minusOne + 1;
            return true;
        }
    }
}
