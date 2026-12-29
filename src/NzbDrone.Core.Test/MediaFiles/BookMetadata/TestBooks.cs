using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace NzbDrone.Core.Test.MediaFiles.BookMetadata
{
    public static class TestBooks
    {
        public const string Container = @"<?xml version=""1.0""?>
<container version=""1.0"" xmlns=""urn:oasis:names:tc:opendocument:xmlns:container"">
  <rootfiles><rootfile full-path=""OEBPS/content.opf"" media-type=""application/oebps-package+xml""/></rootfiles>
</container>";

        public static byte[] Epub(string opf, params EpubEntry[] extra)
        {
            using var stream = new MemoryStream();

            using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
            {
                Add(archive, "mimetype", Encoding.ASCII.GetBytes("application/epub+zip"));
                Add(archive, "META-INF/container.xml", Encoding.UTF8.GetBytes(Container));
                Add(archive, "OEBPS/content.opf", Encoding.UTF8.GetBytes(opf));

                foreach (var (name, content) in extra)
                {
                    Add(archive, name, content);
                }
            }

            return stream.ToArray();
        }

        public static byte[] Mobi(string fullName, IEnumerable<(int Type, string Value)> exth, byte[] imageRecord = null, int encoding = 65001)
        {
            var enc = encoding == 65001 ? Encoding.UTF8 : CodePagesEncodingProvider.Instance.GetEncoding(1252);
            var exthBody = new MemoryStream();

            var records = exth.ToList();

            foreach (var (type, value) in records)
            {
                var data = enc.GetBytes(value);
                WriteInt(exthBody, type);
                WriteInt(exthBody, data.Length + 8);
                exthBody.Write(data);
            }

            var exthBlock = new MemoryStream();
            exthBlock.Write(Encoding.ASCII.GetBytes("EXTH"));
            WriteInt(exthBlock, (int)exthBody.Length + 12);
            WriteInt(exthBlock, records.Count);
            exthBlock.Write(exthBody.ToArray());

            const int mobiHeaderLength = 232;
            var nameBytes = enc.GetBytes(fullName);
            var record0 = new byte[16 + mobiHeaderLength + exthBlock.Length + nameBytes.Length + 2];
            Encoding.ASCII.GetBytes("MOBI").CopyTo(record0, 16);
            SetInt(record0, 20, mobiHeaderLength);
            SetInt(record0, 24, 2);
            SetInt(record0, 28, encoding);
            SetInt(record0, 84, 16 + mobiHeaderLength + (int)exthBlock.Length);
            SetInt(record0, 88, nameBytes.Length);
            SetInt(record0, 128, 0x40);
            exthBlock.ToArray().CopyTo(record0, 16 + mobiHeaderLength);
            nameBytes.CopyTo(record0, 16 + mobiHeaderLength + (int)exthBlock.Length);

            var recordCount = imageRecord == null ? 1 : 2;
            var header = new byte[78 + (recordCount * 8) + 2];
            Encoding.ASCII.GetBytes("Test").CopyTo(header, 0);
            Encoding.ASCII.GetBytes("BOOKMOBI").CopyTo(header, 60);
            header[76] = 0;
            header[77] = (byte)recordCount;
            SetInt(header, 78, header.Length);

            if (imageRecord != null)
            {
                SetInt(header, 86, header.Length + record0.Length);
            }

            return header.Concat(record0).Concat(imageRecord ?? Array.Empty<byte>()).ToArray();
        }

        public static byte[] Azw6(string title, params byte[][] images)
        {
            var name = Encoding.UTF8.GetBytes(title);
            var header = new byte[48 + name.Length];
            Encoding.ASCII.GetBytes("CONT").CopyTo(header, 0);
            SetInt(header, 4, header.Length);
            SetInt(header, 12, 65001);
            SetInt(header, 40, 48);
            SetInt(header, 44, name.Length);
            name.CopyTo(header, 48);

            var records = images.Select(i => Encoding.ASCII.GetBytes("CRES").Concat(new byte[8]).Concat(i).ToArray()).Prepend(header).ToList();
            var start = 80 + (records.Count * 8);
            var database = new byte[start];
            Encoding.ASCII.GetBytes("RBINCONT").CopyTo(database, 60);
            database[76] = (byte)(records.Count >> 8);
            database[77] = (byte)records.Count;

            for (var i = 0; i < records.Count; i++)
            {
                SetInt(database, 78 + (i * 8), start);
                start += records[i].Length;
            }

            return database.Concat(records.SelectMany(r => r)).ToArray();
        }

        public static byte[] Pdf(string info, string xmp, bool deflate = false, byte[] rawXmp = null)
        {
            var objects = new List<byte[]>
            {
                Encoding.ASCII.GetBytes("<< /Type /Catalog /Pages 2 0 R" + (xmp != null || rawXmp != null ? " /Metadata 4 0 R" : string.Empty) + " >>"),
                Encoding.ASCII.GetBytes("<< /Type /Pages /Kids [3 0 R] /Count 1 >>"),
                Encoding.ASCII.GetBytes("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 100 100] >>")
            };

            var xmpBytes = rawXmp ?? (xmp == null ? Array.Empty<byte>() : Encoding.UTF8.GetBytes(xmp));

            if (deflate)
            {
                var compressed = new MemoryStream();

                using (var zlib = new ZLibStream(compressed, CompressionLevel.Optimal, true))
                {
                    zlib.Write(xmpBytes);
                }

                xmpBytes = compressed.ToArray();
            }

            var stream = new MemoryStream();
            stream.Write(Encoding.ASCII.GetBytes($"<< /Type /Metadata /Subtype /XML /Length {xmpBytes.Length}{(deflate ? " /Filter /FlateDecode" : string.Empty)} >>\nstream\n"));
            stream.Write(xmpBytes);
            stream.Write(Encoding.ASCII.GetBytes("\nendstream"));
            objects.Add(stream.ToArray());
            objects.Add(Encoding.UTF8.GetBytes($"<< {info} >>"));

            var output = new MemoryStream();
            output.Write(Encoding.ASCII.GetBytes("%PDF-1.4\n"));
            var offsets = new List<long>();

            for (var i = 0; i < objects.Count; i++)
            {
                offsets.Add(output.Position);
                output.Write(Encoding.ASCII.GetBytes($"{i + 1} 0 obj\n"));
                output.Write(objects[i]);
                output.Write(Encoding.ASCII.GetBytes("\nendobj\n"));
            }

            var xref = output.Position;
            var table = new StringBuilder($"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n");
            offsets.ForEach(o => table.Append($"{o:D10} 00000 n \n"));
            table.Append($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R /Info 5 0 R >>\nstartxref\n{xref}\n%%EOF\n");
            output.Write(Encoding.ASCII.GetBytes(table.ToString()));

            return output.ToArray();
        }

        private static void Add(ZipArchive archive, string name, byte[] content)
        {
            using var entry = archive.CreateEntry(name, CompressionLevel.NoCompression).Open();
            entry.Write(content);
        }

        private static void WriteInt(Stream stream, int value)
        {
            var bytes = new byte[4];
            SetInt(bytes, 0, value);
            stream.Write(bytes);
        }

        private static void SetInt(byte[] buffer, int offset, int value)
        {
            buffer[offset] = (byte)(value >> 24);
            buffer[offset + 1] = (byte)(value >> 16);
            buffer[offset + 2] = (byte)(value >> 8);
            buffer[offset + 3] = (byte)value;
        }
    }

    public record EpubEntry(string Name, byte[] Content);

    public class CountingStream : MemoryStream
    {
        public CountingStream(byte[] buffer)
            : base(buffer)
        {
        }

        public long BytesRead { get; private set; }

        public override int Read(byte[] buffer, int offset, int count)
        {
            var read = base.Read(buffer, offset, count);
            BytesRead += read;
            return read;
        }

        public override int Read(Span<byte> buffer)
        {
            var read = base.Read(buffer);
            BytesRead += read;
            return read;
        }

        public override int ReadByte()
        {
            var read = base.ReadByte();
            BytesRead += read < 0 ? 0 : 1;
            return read;
        }
    }
}
