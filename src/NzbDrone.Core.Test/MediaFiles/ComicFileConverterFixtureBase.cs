using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Test.Framework;
using SharpCompress.Archives;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using UglyToad.PdfPig.Core;

namespace NzbDrone.Core.Test.MediaFiles
{
    public abstract class ComicFileConverterFixtureBase : CoreTest<ComicFileConverter>
    {
        protected static readonly PdfRectangle A4 = new(0, 0, 595, 842);

        protected string _media;
        protected string _work;

        [OneTimeSetUp]
        public async Task PrepareMedia()
        {
            _media = Path.Combine(TestContext.CurrentContext.TestDirectory, "Files", "Media");
            await MediaFixtureStore.EnsureAvailable(_media, MediaFixtureCatalog.Load().Select(c => c.Path).ToArray(), MediaFixtureStore.DownloadRelease);
        }

        [SetUp]
        public void Setup()
        {
            Mocker.GivenComicInfoReaders();

            _work = Path.Combine(TempFolder, "convert");
            Directory.CreateDirectory(_work);

            var disk = Mocker.GetMock<IDiskProvider>();
            disk.Setup(d => d.FileExists(It.IsAny<string>())).Returns((string p) => File.Exists(p));
            disk.Setup(d => d.FolderExists(It.IsAny<string>())).Returns((string p) => Directory.Exists(p));
            disk.Setup(d => d.GetFiles(It.IsAny<string>(), It.IsAny<bool>())).Returns((string p, bool r) => Directory.GetFiles(p, "*", r ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly));
            disk.Setup(d => d.OpenReadStream(It.IsAny<string>())).Returns((string p) => File.OpenRead(p));
            disk.Setup(d => d.OpenWriteStream(It.IsAny<string>())).Returns((string p) => File.Create(p));
            disk.Setup(d => d.DeleteFile(It.IsAny<string>())).Callback((string p) => File.Delete(p));
            disk.Setup(d => d.MoveFile(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>())).Callback((string s, string d, bool o) => File.Move(s, d, o));
            disk.Setup(d => d.GetFileSize(It.IsAny<string>())).Returns((string p) => new FileInfo(p).Length);
            disk.Setup(d => d.GetParentFolder(It.IsAny<string>())).Returns((string p) => Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(p)));

            Mocker.GivenPdfReader();
            Mocker.SetConstant<IComicInfoXmlWriter>(new ComicInfoXmlWriter());
            Mocker.SetConstant<IComicArchiveService>(new ComicArchiveService(Mocker.Resolve<IDiskProvider>(), Mocker.Resolve<IComicContainerInspector>(), TestLogger));
            Mocker.GivenCbzPageWriter();
            Mocker.SetConstant<IComicArchiveMetadataReader>(new ComicArchiveMetadataReader(Mocker.Resolve<IComicArchiveService>(), new ComicInfoXmlParser(TestLogger), new CoMetXmlParser(TestLogger), new MetronInfoXmlParser(TestLogger), new ComicBookInfoParser(TestLogger), disk.Object, TestLogger));
        }

        protected string GivenFixture(string relative)
        {
            var source = Path.Combine(_media, relative);
            var path = Path.Combine(_work, Path.GetFileName(relative));

            if (Directory.Exists(source))
            {
                Directory.CreateDirectory(path);

                foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
                {
                    var target = Path.Combine(path, Path.GetRelativePath(source, file));
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    File.Copy(file, target);
                }
            }
            else
            {
                File.Copy(source, path);
            }

            return path;
        }

        protected static Dictionary<string, string> ArchiveHashes(string path)
        {
            using var archive = ArchiveFactory.OpenArchive(path);

            return archive.Entries.Where(e => !e.IsDirectory && ComicArchiveEntries.IsImageEntry(e.Key))
                .ToDictionary(e => e.Key.Replace('\\', '/'), e =>
                {
                    using var stream = e.OpenEntryStream();
                    return Convert.ToHexString(SHA256.HashData(stream));
                });
        }

        protected static List<string> ZipPageHashes(string path)
        {
            using var zip = ZipFile.OpenRead(path);

            return zip.Entries.Where(e => ComicArchiveEntries.IsImageEntry(e.FullName))
                .OrderBy(e => e.FullName, StringComparer.Ordinal)
                .Select(e =>
                {
                    using var stream = e.Open();
                    return Convert.ToHexString(SHA256.HashData(stream));
                })
                .ToList();
        }

        protected static byte[] Jpeg(int width, int height, byte shade)
        {
            using var image = new Image<Rgb24>(width, height, new Rgb24(shade, 120, 40));
            using var stream = new MemoryStream();
            image.SaveAsJpeg(stream);

            return stream.ToArray();
        }

        protected string GivenTar(string name, params (string Key, byte[] Data)[] entries)
        {
            var path = Path.Combine(_work, name);

            using (var archive = SharpCompress.Archives.Tar.TarArchive.CreateArchive())
            {
                foreach (var (key, data) in entries)
                {
                    archive.AddEntry(key, new MemoryStream(data), true, data.Length);
                }

                archive.SaveTo(path, new SharpCompress.Writers.Tar.TarWriterOptions(SharpCompress.Common.CompressionType.None, true));
            }

            return path;
        }

        protected string GivenEpub(string body)
        {
            var path = Path.Combine(_work, "book.epub");

            using (var zip = ZipFile.Open(path, ZipArchiveMode.Create))
            {
                void Add(string name, string text)
                {
                    using var writer = new StreamWriter(zip.CreateEntry(name).Open());
                    writer.Write(text);
                }

                Add("mimetype", "application/epub+zip");
                Add("META-INF/container.xml", "<?xml version=\"1.0\"?><container version=\"1.0\" xmlns=\"urn:oasis:names:tc:opendocument:xmlns:container\"><rootfiles><rootfile full-path=\"OEBPS/content.opf\" media-type=\"application/oebps-package+xml\"/></rootfiles></container>");
                Add("OEBPS/content.opf", "<package xmlns=\"http://www.idpf.org/2007/opf\" version=\"2.0\" unique-identifier=\"uid\"><metadata xmlns:dc=\"http://purl.org/dc/elements/1.1/\"><dc:identifier id=\"uid\">x</dc:identifier><dc:title>Book</dc:title><dc:language>en</dc:language></metadata><manifest><item id=\"p0\" href=\"p0.xhtml\" media-type=\"application/xhtml+xml\"/><item id=\"i0\" href=\"i0.jpg\" media-type=\"image/jpeg\"/><item id=\"ncx\" href=\"toc.ncx\" media-type=\"application/x-dtbncx+xml\"/></manifest><spine toc=\"ncx\"><itemref idref=\"p0\"/></spine></package>");
                Add("OEBPS/toc.ncx", "<ncx xmlns=\"http://www.daisy.org/z3986/2005/ncx/\" version=\"2005-1\"><head/><docTitle><text>Book</text></docTitle><navMap><navPoint id=\"n0\" playOrder=\"1\"><navLabel><text>p</text></navLabel><content src=\"p0.xhtml\"/></navPoint></navMap></ncx>");
                Add("OEBPS/p0.xhtml", "<html xmlns=\"http://www.w3.org/1999/xhtml\" xmlns:xlink=\"http://www.w3.org/1999/xlink\"><head><title>p</title></head><body>" + body + "</body></html>");

                using var image = zip.CreateEntry("OEBPS/i0.jpg").Open();
                image.Write(Jpeg(100, 150, 1));
            }

            return path;
        }
    }
}
