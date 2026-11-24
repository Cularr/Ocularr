using System;
using System.IO;

namespace NzbDrone.Core.MediaFiles
{
    internal static class LimitedRead
    {
        public static MemoryStream ToMemory(Stream source, long maxBytes, string name)
        {
            return Copy(source, new MemoryStream(), maxBytes, name);
        }

        public static MemoryStream ToImage(Stream source, long declaredBytes, long maxBytes, string name)
        {
            if (declaredBytes > maxBytes)
            {
                throw new InvalidDataException($"'{name}' exceeds maximum allowed size of {maxBytes} bytes");
            }

            var header = new byte[12];
            var read = source.ReadAtLeast(header, header.Length, false);

            if (!ComicImageReader.HasImageSignature(header.AsSpan(0, read)))
            {
                throw new InvalidDataException($"'{name}' is not an image");
            }

            var memory = new MemoryStream((int)Math.Max(declaredBytes, read));
            memory.Write(header, 0, read);

            return Copy(source, memory, maxBytes, name);
        }

        private static MemoryStream Copy(Stream source, MemoryStream memory, long maxBytes, string name)
        {
            var buffer = new byte[81920];
            var total = memory.Length;
            int read;

            while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
            {
                total += read;

                if (total > maxBytes)
                {
                    memory.Dispose();
                    throw new InvalidDataException($"'{name}' exceeds maximum allowed size of {maxBytes} bytes");
                }

                memory.Write(buffer, 0, read);
            }

            memory.Position = 0;

            return memory;
        }
    }
}
