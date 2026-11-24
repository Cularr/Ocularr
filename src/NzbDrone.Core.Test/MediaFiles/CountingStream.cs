using System;
using System.IO;

namespace NzbDrone.Core.Test.MediaFiles
{
    public sealed class CountingStream : FileStream
    {
        public CountingStream(string path)
            : base(path, FileMode.Open, FileAccess.Read)
        {
        }

        public long BytesRead { get; private set; }

        public override int Read(byte[] buffer, int offset, int count)
        {
            return Count(base.Read(buffer, offset, count));
        }

        public override int Read(Span<byte> buffer)
        {
            return Count(base.Read(buffer));
        }

        public override int ReadByte()
        {
            var read = base.ReadByte();
            BytesRead += read < 0 ? 0 : 1;

            return read;
        }

        private int Count(int read)
        {
            BytesRead += read;

            return read;
        }
    }
}
