using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace NzbDrone.Core.Test.MediaFiles
{
    public static class TestArchives
    {
        public static readonly byte[] RarHeader = { 0x52, 0x61, 0x72, 0x21, 0x1A, 0x07, 0x01, 0x00 };
        public static readonly byte[] SevenZipHeader = { 0x37, 0x7A, 0xBC, 0xAF, 0x27, 0x1C, 0x00, 0x04 };

        public static string CreateZip(string path, params (string Name, string Content)[] entries)
        {
            return CreateZip(path, entries.Select(e => new TestZipEntry(e.Name, e.Content)).ToArray());
        }

        public static string CreateZip(string path, params TestZipEntry[] entries)
        {
            using var archive = ZipFile.Open(path, ZipArchiveMode.Create);

            foreach (var entry in entries)
            {
                using var writer = new StreamWriter(archive.CreateEntry(entry.Name, CompressionLevel.NoCompression).Open());
                writer.Write(entry.Content);
            }

            return path;
        }

        public static string SetComment(string path, string comment)
        {
            using (var archive = ZipFile.Open(path, ZipArchiveMode.Update))
            {
                archive.Comment = comment;
            }

            return path;
        }

        public static string CreateWithHeader(string path, byte[] header)
        {
            var bytes = new byte[512];
            header.CopyTo(bytes, 0);
            File.WriteAllBytes(path, bytes);

            return path;
        }

        public static byte[] Cbz(string page)
        {
            using var stream = new MemoryStream();

            using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
            {
                using var writer = new StreamWriter(archive.CreateEntry("001.jpg").Open());
                writer.Write(page);
            }

            return stream.ToArray();
        }

        public static string CreateZip(string path, CompressionLevel level, params (string Name, byte[] Content)[] entries)
        {
            using var archive = ZipFile.Open(path, ZipArchiveMode.Create);

            foreach (var (name, content) in entries)
            {
                using var stream = archive.CreateEntry(name, level).Open();
                stream.Write(content);
            }

            return path;
        }

        public static string MarkZipEncrypted(string path)
        {
            var bytes = File.ReadAllBytes(path);

            for (var i = 0; i < bytes.Length - 10; i++)
            {
                if (bytes[i] == 0x50 && bytes[i + 1] == 0x4B && bytes[i + 2] == 0x03 && bytes[i + 3] == 0x04)
                {
                    bytes[i + 6] |= 0x01;
                }

                if (bytes[i] == 0x50 && bytes[i + 1] == 0x4B && bytes[i + 2] == 0x01 && bytes[i + 3] == 0x02)
                {
                    bytes[i + 8] |= 0x01;
                }
            }

            File.WriteAllBytes(path, bytes);

            return path;
        }

        public static string CreateTar(string path, params (string Name, byte[] Content, char Type, string LinkName)[] entries)
        {
            using var stream = File.Create(path);

            foreach (var (name, content, type, linkName) in entries)
            {
                var header = new byte[512];
                WriteField(header, 0, 100, name);
                WriteField(header, 100, 8, "0000644");
                WriteField(header, 108, 8, "0000000");
                WriteField(header, 116, 8, "0000000");
                WriteField(header, 124, 12, Convert.ToString(content.Length, 8).PadLeft(11, '0'));
                WriteField(header, 136, 12, "00000000000");
                header[156] = (byte)type;
                WriteField(header, 157, 100, linkName ?? string.Empty);
                WriteField(header, 257, 6, "ustar");
                WriteField(header, 263, 2, "00");

                for (var i = 148; i < 156; i++)
                {
                    header[i] = (byte)' ';
                }

                var checksum = 0;

                foreach (var b in header)
                {
                    checksum += b;
                }

                WriteField(header, 148, 8, Convert.ToString(checksum, 8).PadLeft(6, '0') + "\0 ");

                stream.Write(header);
                stream.Write(content);
                stream.Write(new byte[(512 - (content.Length % 512)) % 512]);
            }

            stream.Write(new byte[1024]);

            return path;
        }

        private static void WriteField(byte[] header, int offset, int length, string value)
        {
            var bytes = Encoding.ASCII.GetBytes(value);
            Array.Copy(bytes, 0, header, offset, Math.Min(bytes.Length, length));
        }
    }
}
