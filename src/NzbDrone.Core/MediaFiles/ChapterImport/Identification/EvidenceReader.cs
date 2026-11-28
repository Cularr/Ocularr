using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles.BookMetadata;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.RootFolders;

namespace NzbDrone.Core.MediaFiles.ChapterImport.Identification
{
    public interface IEvidenceReader
    {
        LocalWorkEvidence Read(string path);
        List<LocalWorkEvidence> Read(IEnumerable<string> paths);
        List<LocalWorkEvidence> ReadForImport(IEnumerable<string> paths);
        bool IsCurrent(LocalWorkEvidence evidence);
    }

    public class EvidenceReader : IEvidenceReader
    {
        private const int Workers = 4;

        private static readonly Regex ReleaseYearRegex = new Regex(@"\((?<year>(?:19|20)[0-9]{2})\)", RegexOptions.Compiled);

        private readonly IDiskProvider _diskProvider;
        private readonly IComicArchiveService _comicArchiveService;
        private readonly IComicArchiveMetadataReader _comicArchiveMetadataReader;
        private readonly IEpubMetadataReader _epubMetadataReader;
        private readonly IMobiMetadataReader _mobiMetadataReader;
        private readonly IComicPdfReader _comicPdfReader;
        private readonly IComicReadCache _comicReadCache;
        private readonly ILibraryIdReader _libraryIdReader;
        private readonly Logger _logger;

        public EvidenceReader(IDiskProvider diskProvider,
                              IComicArchiveService comicArchiveService,
                              IComicArchiveMetadataReader comicArchiveMetadataReader,
                              IEpubMetadataReader epubMetadataReader,
                              IMobiMetadataReader mobiMetadataReader,
                              IComicPdfReader comicPdfReader,
                              IComicReadCache comicReadCache,
                              ILibraryIdReader libraryIdReader,
                              Logger logger)
        {
            _diskProvider = diskProvider;
            _comicArchiveService = comicArchiveService;
            _comicArchiveMetadataReader = comicArchiveMetadataReader;
            _epubMetadataReader = epubMetadataReader;
            _mobiMetadataReader = mobiMetadataReader;
            _comicPdfReader = comicPdfReader;
            _comicReadCache = comicReadCache;
            _libraryIdReader = libraryIdReader;
            _logger = logger;
        }

        public LocalWorkEvidence Read(string path)
        {
            return Read(new[] { path }).Single();
        }

        public List<LocalWorkEvidence> Read(IEnumerable<string> paths)
        {
            return Read(paths, false);
        }

        public List<LocalWorkEvidence> ReadForImport(IEnumerable<string> paths)
        {
            return Read(paths, true);
        }

        public bool IsCurrent(LocalWorkEvidence evidence)
        {
            return evidence != null && evidence.FileVersion == _comicReadCache.Version(evidence.Path);
        }

        private List<LocalWorkEvidence> Read(IEnumerable<string> paths, bool forImport)
        {
            var list = paths.ToList();
            var results = new LocalWorkEvidence[list.Count];
            var sidecars = list.Select(Path.GetDirectoryName)
                               .Where(f => f.IsNotNullOrWhiteSpace())
                               .Distinct(StringComparer.Ordinal)
                               .ToDictionary(f => f, ReadSidecars, StringComparer.Ordinal);

            Parallel.For(0, list.Count, new ParallelOptions { MaxDegreeOfParallelism = Workers }, i =>
            {
                var evidence = ReadFile(list[i], forImport);
                var folder = Path.GetDirectoryName(list[i]);

                if (folder.IsNotNullOrWhiteSpace())
                {
                    evidence.FolderTitle = ReservedFolders.IsReserved(Path.GetFileName(folder)) ? null : LocalWorkEvidence.Cap(Path.GetFileName(folder));
                    evidence.FolderLinks = sidecars[folder];
                    evidence.Sources |= EvidenceSources.Folder;
                }

                results[i] = evidence;
            });

            return results.ToList();
        }

        private List<ExternalLink> ReadSidecars(string folder)
        {
            try
            {
                return _libraryIdReader.ReadSidecars(folder) ?? new List<ExternalLink>();
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "Unable to read sidecar ids in {0}", folder);
                return new List<ExternalLink>();
            }
        }

        private LocalWorkEvidence ReadFile(string path, bool forImport)
        {
            var evidence = new LocalWorkEvidence { Path = path, FileVersion = _comicReadCache.Version(path) };

            try
            {
                var isFolder = _diskProvider.FolderExists(path);
                var extension = Path.GetExtension(path);

                evidence.Format = isFolder ? "folder" : extension.TrimStart('.').ToLowerInvariant();

                if (isFolder || MediaFileExtensions.ArchiveExtensions.Contains(extension))
                {
                    ReadComic(evidence, path, isFolder);
                }
                else if (extension.Equals(".epub", StringComparison.OrdinalIgnoreCase))
                {
                    ReadBook(evidence, ReadStream(path, _epubMetadataReader.Read));
                }
                else if (extension.Equals(".pdf", StringComparison.OrdinalIgnoreCase))
                {
                    ReadBook(evidence, _comicPdfReader.Read(path, forImport).Metadata);
                }
                else if (extension.ToLowerInvariant() is ".mobi" or ".azw" or ".azw3")
                {
                    ReadBook(evidence, ReadStream(path, _mobiMetadataReader.Read));
                }
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "Unable to read identification evidence from {0}", path);
            }

            ReadFileName(evidence, path);

            return evidence;
        }

        private void ReadComic(LocalWorkEvidence evidence, string path, bool isFolder)
        {
            var metadata = _comicReadCache.ExtractMetadata(_comicArchiveMetadataReader, path);

            if (metadata?.ComicInfo != null)
            {
                ApplyComicInfo(evidence, metadata.ComicInfo);
            }

            if (metadata?.MetronInfo != null)
            {
                ApplyMetronInfo(evidence, metadata.MetronInfo);
            }

            evidence.Links = ComicMetadataLinks.Read(metadata);
            evidence.Isbns = new[] { metadata?.MetronInfo?.ISBN, metadata?.ComicInfo?.GTIN }
                .Select(IsbnValidator.ToIsbn13)
                .Where(i => i != null)
                .Distinct()
                .ToList();

            evidence.PageCount = isFolder ? _diskProvider.GetFiles(path, true).Count(ComicFolder.IsPage) : _comicReadCache.GetImageEntries(_comicArchiveService, path).Count;
            evidence.Sources |= EvidenceSources.Container;

            if (evidence.HasTagSeries || evidence.Number != null || evidence.Volume.HasValue)
            {
                evidence.Sources |= EvidenceSources.Tags;
            }

            if (evidence.Links.Count > 0 || evidence.Isbns.Count > 0)
            {
                evidence.Sources |= EvidenceSources.Ids;
            }
        }

        private static bool IsBookVolume(ComicInfoModel info)
        {
            return info.Volume is >= 0 and < 1000 &&
                   (info.Number.IsNullOrWhiteSpace() || (Parser.Parser.TryParseTagNumber(info.Number, out var number) && number == info.Volume));
        }

        private static void ApplyComicInfo(LocalWorkEvidence evidence, ComicInfoModel info)
        {
            evidence.SeriesTitle = LocalWorkEvidence.Cap(info.Series);
            AddTitle(evidence, info.LocalizedSeries);
            AddTitle(evidence, info.AlternateSeries);
            evidence.Number = LocalWorkEvidence.Cap(info.Number);
            evidence.Volume = IsBookVolume(info) ? info.Volume : null;
            evidence.WorkTitle = LocalWorkEvidence.Cap(info.Title);
            evidence.Year = info.Year > 0 ? info.Year : null;
            evidence.Month = info.Month > 0 ? info.Month : null;
            evidence.Publisher = LocalWorkEvidence.Cap(info.Publisher);
            evidence.Imprint = LocalWorkEvidence.Cap(info.Imprint);
            evidence.Language = LocalWorkEvidence.Cap(info.LanguageISO);
            evidence.TagPageCount = info.PageCount > 0 ? info.PageCount : null;
            evidence.Creators = Creators(info.Writer, info.Penciller, info.Inker);
        }

        private static void ApplyMetronInfo(LocalWorkEvidence evidence, MetronInfoModel info)
        {
            evidence.SeriesTitle = LocalWorkEvidence.Cap(info.Series?.Name) ?? evidence.SeriesTitle;
            evidence.SeriesStartYear = info.Series?.StartYear ?? evidence.SeriesStartYear;
            info.Series?.AlternativeNames?.ForEach(n => AddTitle(evidence, n.Name));
            evidence.Number = LocalWorkEvidence.Cap(info.Number) ?? evidence.Number;
            evidence.Volume = info.MangaVolumeNumber ?? evidence.Volume;
            evidence.WorkTitle = LocalWorkEvidence.Cap(info.Title) ?? evidence.WorkTitle;
            evidence.Publisher = LocalWorkEvidence.Cap(info.Publisher?.Name) ?? evidence.Publisher;
            evidence.Imprint = LocalWorkEvidence.Cap(info.Publisher?.Imprint?.Value) ?? evidence.Imprint;
            evidence.Language = LocalWorkEvidence.Cap(info.Series?.Language) ?? evidence.Language;
            evidence.TagPageCount = info.PageCount > 0 ? info.PageCount : evidence.TagPageCount;

            var date = info.CoverDate ?? info.StoreDate;

            if (date.HasValue)
            {
                evidence.Year = date.Value.Year;
                evidence.Month = date.Value.Month;
            }

            if (info.Credits?.Count > 0)
            {
                var credits = new ComicInfoModel();
                MetronInfoMapper.MapMetronCreditsToComicInfo(info, credits);
                evidence.Creators = Creators(credits.Writer, credits.Penciller, credits.Inker);
            }
        }

        private BookMetadataModel ReadStream(string path, Func<Stream, BookMetadataModel> read)
        {
            using var stream = _diskProvider.OpenReadStream(path);

            return read(stream);
        }

        private void ReadBook(LocalWorkEvidence evidence, BookMetadataModel book)
        {
            if (book == null || book.IsEmpty)
            {
                return;
            }

            evidence.SeriesTitle = LocalWorkEvidence.Cap(book.Series);
            evidence.Number = LocalWorkEvidence.Cap(book.SeriesIndex);
            evidence.WorkTitle = LocalWorkEvidence.Cap(book.Title);
            evidence.Creators = book.Authors.Select(LocalWorkEvidence.Cap).Where(a => a != null).Distinct().ToList();
            evidence.Publisher = LocalWorkEvidence.Cap(book.Publisher);
            evidence.Language = LocalWorkEvidence.Cap(book.Language);
            evidence.Year = book.Year;
            evidence.Month = book.Month;
            evidence.PageCount = book.PageCount;
            evidence.Sources |= EvidenceSources.Book | EvidenceSources.Container;

            if (book.Isbn != null)
            {
                evidence.Isbns.Add(book.Isbn);
                evidence.Sources |= EvidenceSources.Ids;
            }
        }

        private void ReadFileName(LocalWorkEvidence evidence, string path)
        {
            try
            {
                var name = Path.GetFileName(path);
                var stem = Path.GetFileNameWithoutExtension(name);
                var parsed = Parser.Parser.ParseTitle(name);
                var ownTitle = parsed != null || decimal.TryParse(stem, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out _);

                evidence.HasFileNameTitle = parsed?.SeriesTitle.IsNotNullOrWhiteSpace() == true;

                evidence.FileInfo = ownTitle ? _diskProvider.ParsePath(path) : Parser.Parser.ParseVolumeTitle(name) ?? _diskProvider.ParsePath(path);
            }
            catch (Exception ex)
            {
                _logger.Debug(ex, "Unable to parse {0}", path);
            }

            if (evidence.FileInfo != null)
            {
                evidence.Sources |= EvidenceSources.FileName;
                evidence.Year ??= ReleaseYear(Path.GetFileName(path), evidence);
            }
        }

        private static int? ReleaseYear(string name, LocalWorkEvidence evidence)
        {
            var info = evidence.FileInfo;

            if (info.VolumeNumbers.Count == 0 && (info.ChapterNumbers?.Length ?? 0) == 0 && (info.AbsoluteChapterNumbers?.Length ?? 0) == 0)
            {
                return null;
            }

            var years = ReleaseYearRegex.Matches(name).Select(m => int.Parse(m.Groups["year"].Value, CultureInfo.InvariantCulture)).ToList();

            if (evidence.ParsedYear is { } seriesYear)
            {
                years.Remove(seriesYear);
            }

            return years.Where(y => y <= DateTime.UtcNow.Year + 1).Select(y => (int?)y).FirstOrDefault();
        }

        private static void AddTitle(LocalWorkEvidence evidence, string title)
        {
            title = LocalWorkEvidence.Cap(title);

            if (title != null && evidence.AlternativeSeriesTitles.Count < 10 && !evidence.AlternativeSeriesTitles.Contains(title))
            {
                evidence.AlternativeSeriesTitles.Add(title);
            }
        }

        private static List<string> Creators(params string[] fields)
        {
            return fields.Where(f => f.IsNotNullOrWhiteSpace())
                         .SelectMany(f => f.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
                         .Select(LocalWorkEvidence.Cap)
                         .Where(c => c != null)
                         .Distinct(StringComparer.OrdinalIgnoreCase)
                         .Take(20)
                         .ToList();
        }
    }
}
