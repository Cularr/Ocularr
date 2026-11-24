using System;
using System.Buffers.Binary;
using System.IO;
using System.Text;
using NLog;

namespace NzbDrone.Core.MediaFiles.BookMetadata
{
    public interface IMobiMetadataReader
    {
        BookMetadataModel Read(Stream stream);
    }

    public class MobiMetadataReader : IMobiMetadataReader
    {
        private const int PdbHeaderLength = 78;
        private const int MaxRecordBytes = 256 * 1024;

        private readonly Logger _logger;

        public MobiMetadataReader(Logger logger)
        {
            _logger = logger;
        }

        public BookMetadataModel Read(Stream stream)
        {
            var model = new BookMetadataModel();

            try
            {
                var header = ReadExactly(stream, 0, PdbHeaderLength + 16);

                if (header == null || Encoding.ASCII.GetString(header, 60, 8) != "BOOKMOBI")
                {
                    return model;
                }

                var recordCount = BinaryPrimitives.ReadUInt16BigEndian(header.AsSpan(76));
                var start = BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(78));
                var end = recordCount > 1 ? BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(86)) : (uint)Math.Min(stream.Length, start + MaxRecordBytes);

                if (recordCount == 0 || end <= start || end - start < 132)
                {
                    return model;
                }

                var record = ReadExactly(stream, start, (int)Math.Min(end - start, MaxRecordBytes));

                if (record == null || Encoding.ASCII.GetString(record, 16, 4) != "MOBI")
                {
                    return model;
                }

                Populate(model, record);
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "Unable to read MOBI metadata");
                return new BookMetadataModel();
            }

            return model;
        }

        private static void Populate(BookMetadataModel model, byte[] record)
        {
            var headerLength = ReadInt(record, 20);
            var encoding = ReadInt(record, 28) == 65001 ? Encoding.UTF8 : CodePagesEncodingProvider.Instance.GetEncoding(1252);
            var nameOffset = ReadInt(record, 84);
            var nameLength = ReadInt(record, 88);

            if (nameOffset > 0 && nameLength > 0 && (long)nameOffset + nameLength <= record.Length)
            {
                model.Title = BookMetadataModel.Value(encoding.GetString(record, nameOffset, nameLength));
            }

            var exth = 16L + headerLength;

            if ((ReadInt(record, 128) & 0x40) == 0 || headerLength < 0 || exth + 12 > record.Length || Encoding.ASCII.GetString(record, (int)exth, 4) != "EXTH")
            {
                return;
            }

            var exthEnd = Math.Min(record.Length, exth + Math.Max(0, ReadInt(record, (int)exth + 4)));
            var count = ReadInt(record, (int)exth + 8);
            var position = exth + 12;

            for (var i = 0; i < count && position + 8 <= exthEnd; i++)
            {
                var type = ReadInt(record, (int)position);
                var length = ReadInt(record, (int)position + 4);

                if (length < 8 || position + length > exthEnd)
                {
                    return;
                }

                Apply(model, type, encoding.GetString(record, (int)position + 8, length - 8));
                position += length;
            }
        }

        private static void Apply(BookMetadataModel model, int type, string value)
        {
            switch (type)
            {
                case 100:
                    model.AddAuthor(value);
                    break;
                case 101:
                    model.Publisher ??= BookMetadataModel.Value(value);
                    break;
                case 104:
                    model.SetIsbn(value);
                    break;
                case 106:
                    model.SetDate(value);
                    break;
                case 113:
                case 504:
                    model.Asin ??= BookMetadataModel.Value(value);
                    break;
                case 503:
                    model.Title = BookMetadataModel.Value(value) ?? model.Title;
                    break;
                case 524:
                    model.Language ??= BookMetadataModel.Value(value);
                    break;
            }
        }

        private static int ReadInt(byte[] buffer, int offset)
        {
            return offset < 0 || offset + 4 > buffer.Length ? 0 : BinaryPrimitives.ReadInt32BigEndian(buffer.AsSpan(offset));
        }

        private static byte[] ReadExactly(Stream stream, long offset, int length)
        {
            if (offset < 0 || offset + length > stream.Length)
            {
                return null;
            }

            stream.Position = offset;
            var buffer = new byte[length];
            stream.ReadExactly(buffer);

            return buffer;
        }
    }
}
