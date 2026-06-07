using System.IO;

namespace NzbDrone.Core.MediaFiles
{
    internal static class LimitedRead
    {
        public static MemoryStream ToMemory(Stream source, long maxBytes, string name)
        {
            var memory = new MemoryStream();
            var buffer = new byte[81920];
            long total = 0;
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
