using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles.BookMetadata;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Qualities;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Exceptions;

namespace NzbDrone.Core.MediaFiles
{
    public class ComicPdfRead
    {
        public BookMetadataModel Metadata { get; set; }
        public ComicMediaInfoModel MediaInfo { get; set; }
    }

    public interface IComicPdfReader
    {
        ComicPdfRead Read(string path, bool withMediaInfo);
        T Open<T>(string path, Func<PdfDocument, bool, T> read);
        IDisposable KeepOpen();
        bool IsKeptOpen(string path);
    }

    public class ComicPdfReader : IComicPdfReader
    {
        private const double PdfPointsToPixels = 150.0 / 72.0;
        private const int TrailerBytes = 1024;

        private static readonly AsyncLocal<ConcurrentDictionary<string, OpenPdf>> Session = new();

        private readonly IDiskProvider _diskProvider;
        private readonly IComicReadCache _comicReadCache;
        private readonly IPdfMetadataReader _pdfMetadataReader;
        private readonly IComicPdfSafety _comicPdfSafety;
        private readonly IComicPdfPageSampler _comicPdfPageSampler;
        private readonly Logger _logger;

        public ComicPdfReader(IDiskProvider diskProvider, IComicReadCache comicReadCache, IPdfMetadataReader pdfMetadataReader, IComicPdfSafety comicPdfSafety, IComicPdfPageSampler comicPdfPageSampler, Logger logger)
        {
            _diskProvider = diskProvider;
            _comicReadCache = comicReadCache;
            _pdfMetadataReader = pdfMetadataReader;
            _comicPdfSafety = comicPdfSafety;
            _comicPdfPageSampler = comicPdfPageSampler;
            _logger = logger;
        }

        public T Open<T>(string path, Func<PdfDocument, bool, T> read)
        {
            using var pdf = Take(path) ?? OpenFile(path);

            return read(pdf.Document, pdf.Safe);
        }

        public IDisposable KeepOpen()
        {
            var session = new KeptOpen(Session.Value);
            Session.Value = session.Documents;

            return session;
        }

        public bool IsKeptOpen(string path)
        {
            return Session.Value != null && Session.Value.ContainsKey(path);
        }

        public ComicPdfRead Read(string path, bool withMediaInfo)
        {
            if (withMediaInfo)
            {
                return _comicReadCache.GetOrRead(path, "pdf", () => ReadFile(path, true));
            }

            return _comicReadCache.TryGet<ComicPdfRead>(path, "pdf", out var read) ? read : _comicReadCache.GetOrRead(path, "pdf-metadata", () => ReadFile(path, false));
        }

        private ComicPdfRead ReadFile(string path, bool withMediaInfo)
        {
            var read = new ComicPdfRead
            {
                Metadata = new BookMetadataModel(),
                MediaInfo = withMediaInfo
                    ? new ComicMediaInfoModel { SchemaRevision = ComicFileInfoReader.CURRENT_COMIC_INFO_SCHEMA_REVISION, ContainerFormat = "pdf", QualitySource = QualitySource.Scan }
                    : null
            };

            try
            {
                var pdf = Take(path) ?? OpenFile(path);
                var keep = false;

                try
                {
                    read.Metadata = _pdfMetadataReader.Read(pdf.Document);

                    if (read.MediaInfo != null)
                    {
                        ReadMediaInfo(path, pdf.Document, pdf.Safe, read.MediaInfo);
                    }

                    keep = !withMediaInfo && Keep(path, pdf);
                }
                finally
                {
                    if (!keep)
                    {
                        pdf.Dispose();
                    }
                }
            }
            catch (PdfDocumentEncryptedException)
            {
                _logger.Debug("PDF is password protected: {0}", path);

                if (read.MediaInfo != null)
                {
                    read.MediaInfo.IsEncrypted = true;
                }
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to read PDF info: {0}", path);
            }

            return read;
        }

        private static OpenPdf Take(string path)
        {
            return Session.Value != null && Session.Value.TryRemove(path, out var pdf) ? pdf : null;
        }

        private static bool Keep(string path, OpenPdf pdf)
        {
            var session = Session.Value;

            if (session == null)
            {
                return false;
            }

            session.AddOrUpdate(path, pdf, (_, previous) =>
            {
                previous.Dispose();
                return pdf;
            });

            return true;
        }

        private OpenPdf OpenFile(string path)
        {
            var pdf = new OpenPdf { Stream = _diskProvider.OpenReadStream(path) };

            try
            {
                if (!HasTrailer(pdf.Stream))
                {
                    throw new InvalidDataException("PDF has no trailer, the file is incomplete");
                }

                pdf.Document = PdfDocument.Open(pdf.Stream);
                pdf.Safe = pdf.Document.NumberOfPages <= ArchiveLimits.MaxEntries && _comicPdfSafety.IsDocumentSafe(pdf.Document);

                return pdf;
            }
            catch
            {
                pdf.Dispose();
                throw;
            }
        }

        private static bool HasTrailer(Stream stream)
        {
            var tail = new byte[(int)Math.Min(stream.Length, TrailerBytes)];
            stream.Seek(-tail.Length, SeekOrigin.End);
            stream.ReadExactly(tail);
            stream.Position = 0;

            return tail.AsSpan().IndexOf("startxref"u8) >= 0 && tail.AsSpan().IndexOf("%%EOF"u8) >= 0;
        }

        private void ReadMediaInfo(string path, PdfDocument document, bool safe, ComicMediaInfoModel model)
        {
            model.PageCount = document.NumberOfPages;

            var info = document.Information;

            if (info.Title.IsNotNullOrWhiteSpace())
            {
                model.Title = info.Title;
            }

            if (info.Author.IsNotNullOrWhiteSpace())
            {
                model.Writers = info.Author;
            }

            if (document.NumberOfPages > 0 && !safe)
            {
                _logger.Warn("PDF content is too complex to read safely: {0}", path);
            }
            else if (document.NumberOfPages > 0)
            {
                SamplePdfImages(document, model);
            }
        }

        private void SamplePdfImages(PdfDocument document, ComicMediaInfoModel model)
        {
            var vectorPages = 0;
            var samples = ComicPageSampler.Collect("PDF", document.NumberOfPages, idx =>
            {
                var page = document.GetPage(idx + 1);
                var sample = _comicPdfPageSampler.SamplePage(page, out var isVector);

                if (isVector)
                {
                    vectorPages++;
                }

                return sample;
            });

            if (vectorPages > samples.Count)
            {
                model.IsVector = true;
                model.ImageFormat = "PDF";
                model.QualitySource = QualitySource.Digital;
                _logger.Debug("PDF pages are mostly vector content");
            }
            else if (samples.Count > 0)
            {
                ComicPageSampler.ProcessSamples(samples, model);
            }
            else
            {
                var firstPage = document.GetPage(1);
                model.ImageWidth = (int)(firstPage.Width * PdfPointsToPixels);
                model.ImageHeight = (int)(firstPage.Height * PdfPointsToPixels);
                _logger.Debug("No embedded images in PDF, using estimated dimensions");
            }
        }

        private sealed class OpenPdf : IDisposable
        {
            public Stream Stream { get; init; }
            public PdfDocument Document { get; set; }
            public bool Safe { get; set; }

            public void Dispose()
            {
                Document?.Dispose();
                Stream?.Dispose();
            }
        }

        private sealed class KeptOpen : IDisposable
        {
            private readonly ConcurrentDictionary<string, OpenPdf> _previous;

            public KeptOpen(ConcurrentDictionary<string, OpenPdf> previous)
            {
                _previous = previous;
            }

            public ConcurrentDictionary<string, OpenPdf> Documents { get; } = new(StringComparer.Ordinal);

            public void Dispose()
            {
                foreach (var pdf in Documents.Values)
                {
                    pdf.Dispose();
                }

                Documents.Clear();
                Session.Value = _previous;
            }
        }
    }
}
