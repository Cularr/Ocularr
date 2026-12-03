using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicFileInfoReaderCoverToCoverFixture : CoreTest<ComicFileInfoReader>
    {
        private const string ArchivePath = "/media/manga/chapter.cbz";

        [SetUp]
        public void Setup()
        {
            Mocker.GivenComicInfoReaders();

            Mocker.GetMock<IDiskProvider>().Setup(d => d.FileExists(ArchivePath)).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(d => d.FolderExists(ArchivePath)).Returns(false);
            Mocker.GetMock<IComicArchiveService>().Setup(s => s.GetImageEntries(ArchivePath)).Returns([]);
        }

        private void GivenComicInfo(ComicInfoModel comicInfo, MetronInfoModel metronInfo = null)
        {
            Mocker.GetMock<IComicArchiveMetadataReader>()
                .Setup(s => s.ExtractMetadata(ArchivePath))
                .Returns(new ComicMetadata { ComicInfo = comicInfo, MetronInfo = metronInfo });
        }

        private static ComicInfoModel WithPages(params ComicPageType[] types)
        {
            var pages = new List<ComicPageInfo>();

            for (var i = 0; i < types.Length; i++)
            {
                pages.Add(new ComicPageInfo { Image = i, Type = types[i] });
            }

            return new ComicInfoModel { Series = "Master Keaton", Pages = pages };
        }

        [TestCase(ComicPageType.Advertisement, true)]
        [TestCase(ComicPageType.BackCover, false)]
        [TestCase(ComicPageType.Letters, false)]
        [TestCase(ComicPageType.InnerCover, false)]
        public void should_read_cover_to_cover_from_page_types(ComicPageType type, bool expected)
        {
            GivenComicInfo(WithPages(ComicPageType.FrontCover, ComicPageType.Story, type));

            Subject.GetComicInfo(ArchivePath).IsCoverToCover.Should().Be(expected);
        }

        [Test]
        public void should_not_mark_front_cover_and_story_as_cover_to_cover()
        {
            GivenComicInfo(WithPages(ComicPageType.FrontCover, ComicPageType.Story, ComicPageType.Story));

            Subject.GetComicInfo(ArchivePath).IsCoverToCover.Should().BeFalse();
        }

        [Test]
        public void should_read_cover_to_cover_from_scan_information()
        {
            GivenComicInfo(new ComicInfoModel { Series = "Master Keaton", ScanInformation = "Trite (c2c)" });

            Subject.GetComicInfo(ArchivePath).IsCoverToCover.Should().BeTrue();
        }

        [Test]
        public void should_read_cover_to_cover_from_metron_info_notes()
        {
            GivenComicInfo(null, new MetronInfoModel { Notes = "c2c" });

            Subject.GetComicInfo(ArchivePath).IsCoverToCover.Should().BeTrue();
        }
    }
}
