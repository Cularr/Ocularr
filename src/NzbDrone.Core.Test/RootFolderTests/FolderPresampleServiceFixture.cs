using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.RootFolderTests
{
    [TestFixture]
    public class FolderPresampleServiceFixture : CoreTest<FolderPresampleService>
    {
        private readonly string _folder = @"C:\library\Series Title".AsOsAgnostic();
        private List<string> _read;

        [SetUp]
        public void Setup()
        {
            _read = null;

            Mocker.SetConstant<ICacheManager>(new CacheManager());

            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetDirectories(It.IsAny<string>())).Returns(new string[0]);
            Mocker.GetMock<IDiskScanService>()
                  .Setup(s => s.FilterPaths(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<bool>()))
                  .Returns<string, IEnumerable<string>, bool>((_, f, _) => f.ToList());
            Mocker.GetMock<ILibraryIdReader>().Setup(s => s.ReadSidecars(It.IsAny<string>())).Returns(new List<ExternalLink>());
            Mocker.GetMock<IEvidenceConsumerService>()
                  .Setup(s => s.Read(It.IsAny<List<LocalWorkEvidence>>(), It.IsAny<EvidencePurpose>()))
                  .Returns<List<LocalWorkEvidence>, EvidencePurpose>((f, _) => f);
            Mocker.GetMock<IEvidenceReader>()
                  .Setup(s => s.Read(It.IsAny<IEnumerable<string>>()))
                  .Callback<IEnumerable<string>>(p => _read = p.ToList())
                  .Returns<IEnumerable<string>>(p => p.Select(f => new LocalWorkEvidence { Path = f }).ToList());
        }

        private List<string> GivenFiles(string folder, int count)
        {
            var files = Enumerable.Range(1, count).Select(i => Path.Combine(folder, $"Series Title {i:D3}.cbz")).ToList();

            Mocker.GetMock<IDiskScanService>().Setup(s => s.GetMediaFiles(folder, false)).Returns(files.ToArray());

            return files;
        }

        [Test]
        public void should_read_small_folder_completely()
        {
            var files = GivenFiles(_folder, 4);

            Subject.Presample(_folder, Language.English);

            _read.Should().BeEquivalentTo(files);
        }

        [Test]
        public void should_let_consumers_add_evidence_while_browsing()
        {
            GivenFiles(_folder, 4);

            Subject.Presample(_folder, Language.English);

            Mocker.GetMock<IEvidenceConsumerService>().Verify(s => s.Read(It.IsAny<List<LocalWorkEvidence>>(), EvidencePurpose.Browse), Times.Once());
        }

        [Test]
        public void should_sample_first_last_and_three_between()
        {
            var files = GivenFiles(_folder, 100);

            Subject.Presample(_folder, Language.English);

            _read.Should().HaveCount(5);
            _read.First().Should().Be(files.First());
            _read.Last().Should().Be(files.Last());
            _read.Should().OnlyHaveUniqueItems();
        }

        [Test]
        public void should_sample_in_natural_order()
        {
            var files = new[] { "Series Title 10.cbz", "Series Title 2.cbz", "Series Title 1.cbz" }.Select(f => Path.Combine(_folder, f)).ToArray();
            Mocker.GetMock<IDiskScanService>().Setup(s => s.GetMediaFiles(_folder, false)).Returns(files);

            Subject.Presample(_folder, Language.English);

            _read.Select(Path.GetFileName).Should().Equal("Series Title 1.cbz", "Series Title 2.cbz", "Series Title 10.cbz");
        }

        [Test]
        public void should_list_nested_subfolders_like_the_scan()
        {
            var language = Path.Combine(_folder, "English");
            var volume = Path.Combine(language, "Volume 01");
            GivenFiles(_folder, 0);
            GivenFiles(language, 0);
            var files = GivenFiles(volume, 2);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetDirectories(_folder)).Returns(new[] { language });
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetDirectories(language)).Returns(new[] { volume });

            Subject.Presample(_folder, Language.English);

            _read.Should().BeEquivalentTo(files);
        }

        [Test]
        public void should_sample_comic_folders_as_items()
        {
            var chapter = Path.Combine(_folder, "Chapter 001");
            GivenFiles(_folder, 0);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetDirectories(_folder)).Returns(new[] { chapter });
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(chapter)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetFiles(chapter, true)).Returns(new[] { Path.Combine(chapter, "001.jpg"), Path.Combine(chapter, "002.jpg"), Path.Combine(chapter, "ComicInfo.xml") });
            Mocker.GetMock<IDiskScanService>().Setup(s => s.GetMediaFiles(chapter, false)).Returns(new string[0]);

            Subject.Presample(_folder, Language.English);

            _read.Should().Equal(chapter);
        }

        [Test]
        public void should_keep_folder_sidecar_ids_without_samples()
        {
            var link = new ExternalLink { Name = "ComicVine", ExternalId = "49901" };
            GivenFiles(_folder, 0);
            Mocker.GetMock<ILibraryIdReader>().Setup(s => s.ReadSidecars(_folder)).Returns(new List<ExternalLink> { link });

            Subject.Presample(_folder, Language.English).FolderLinks.Should().Equal(link);
        }

        [Test]
        public void should_not_guess_series_for_empty_folder()
        {
            GivenFiles(_folder, 0);

            Subject.Presample(_folder, Language.English).Should().BeNull();

            Mocker.GetMock<IRemoteSeriesCandidateService>().Verify(s => s.Identify(It.IsAny<LocalSeriesGroup>(), It.IsAny<Language>(), It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_skip_reserved_subfolders()
        {
            var ignored = Path.Combine(_folder, ".ignore");
            GivenFiles(_folder, 1);
            GivenFiles(ignored, 2);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetDirectories(_folder)).Returns(new[] { ignored });
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(ignored)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetFiles(ignored, true)).Returns(new[] { Path.Combine(ignored, "001.jpg"), Path.Combine(ignored, "ComicInfo.xml") });

            Subject.Presample(_folder, Language.English);

            _read.Should().OnlyContain(p => !p.Contains(".ignore"));
        }

        [Test]
        public void should_bound_listing()
        {
            GivenFiles(_folder, 2500);

            Subject.Presample(_folder, Language.English);

            _read.Last().Should().Be(Path.Combine(_folder, "Series Title 2000.cbz"));
        }

        [Test]
        public void should_add_folder_sidecar_ids_to_samples()
        {
            var link = new ExternalLink { Name = "ComicVine", ExternalId = "49901" };
            GivenFiles(_folder, 2);
            Mocker.GetMock<ILibraryIdReader>().Setup(s => s.ReadSidecars(_folder)).Returns(new List<ExternalLink> { link });

            LocalSeriesGroup identified = null;
            Mocker.GetMock<IRemoteSeriesCandidateService>()
                  .Setup(s => s.Identify(It.IsAny<LocalSeriesGroup>(), Language.English, "Series Title"))
                  .Callback<LocalSeriesGroup, Language, string>((g, _, _) => identified = g);

            Subject.Presample(_folder, Language.English);

            identified.Files.Should().OnlyContain(f => f.FolderLinks.Contains(link));
        }

        [Test]
        public void should_not_read_unsorted_folder_on_cache_miss()
        {
            var unsorted = @"C:\library\.unsorted".AsOsAgnostic();

            Subject.PresampleGroup(unsorted, "title:seriestitle", Language.English).Should().BeNull();

            Mocker.GetMock<IEvidenceReader>().Verify(s => s.Read(It.IsAny<IEnumerable<string>>()), Times.Never());
            Mocker.GetMock<IDiskScanService>().Verify(s => s.GetMediaFiles(unsorted, It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_read_only_samples_of_remembered_group()
        {
            var unsorted = @"C:\library\.unsorted".AsOsAgnostic();
            var seriesFiles = Enumerable.Range(1, 8).Select(i => new LocalWorkEvidence { Path = Path.Combine(unsorted, $"Series Title {i:D3}.cbz") }).ToList();

            Subject.RememberGroups(unsorted, new[] { new LocalSeriesGroup("title:seriestitle", seriesFiles) });
            Subject.PresampleGroup(unsorted, "title:seriestitle", Language.English);

            _read.Should().HaveCount(5).And.OnlyContain(p => seriesFiles.Any(f => f.Path == p));
        }

        [Test]
        public void should_reuse_split_of_same_files()
        {
            var unsorted = Path.Combine(_folder, ".unsorted");
            var files = new List<LocalWorkEvidence> { new() { Path = Path.Combine(unsorted, "Series Title (2016)", "Series Title 002 (2016) (Digital).cbz") } };

            Subject.SplitGroup(unsorted, new LocalSeriesGroup("title:seriestitle", files), Language.English);
            Subject.SplitGroup(unsorted, new LocalSeriesGroup("title:seriestitle", files.ToList()), Language.English);

            Mocker.GetMock<IRemoteSeriesCandidateService>()
                  .Verify(s => s.Identify(It.IsAny<LocalSeriesGroup>(), Language.English, "Series Title (2016)"), Times.Once());
        }

        [Test]
        public void should_let_consumers_remove_folder_sidecar_ids()
        {
            var link = new ExternalLink { Name = "ComicVine", ExternalId = "49901" };
            GivenFiles(_folder, 2);
            Mocker.GetMock<ILibraryIdReader>().Setup(s => s.ReadSidecars(_folder)).Returns(new List<ExternalLink> { link });
            Mocker.GetMock<IEvidenceConsumerService>()
                  .Setup(s => s.Read(It.IsAny<List<LocalWorkEvidence>>(), EvidencePurpose.Browse))
                  .Returns<List<LocalWorkEvidence>, EvidencePurpose>((f, _) => f.Select(e => new LocalWorkEvidence { Path = e.Path }).ToList());

            LocalSeriesGroup identified = null;
            Mocker.GetMock<IRemoteSeriesCandidateService>()
                  .Setup(s => s.Identify(It.IsAny<LocalSeriesGroup>(), Language.English, "Series Title"))
                  .Callback<LocalSeriesGroup, Language, string>((g, _, _) => identified = g);

            Subject.Presample(_folder, Language.English);

            identified.Files.Should().OnlyContain(f => f.FolderLinks.Count == 0);
            identified.FolderLinks.Should().BeEmpty();
        }
    }
}
