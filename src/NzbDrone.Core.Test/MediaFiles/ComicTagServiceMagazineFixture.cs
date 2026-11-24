using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.MediaFiles.MetronInfo;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicTagServiceMagazineFixture : CoreTest<ComicTagService>
    {
        private Series _story;
        private Series _magazine;
        private Series _otherMagazine;
        private Work _chapter;

        [SetUp]
        public void Setup()
        {
            GivenComicTagServices();

            _story = new Series { Id = 17, Title = "ONE PIECE", SeriesType = SeriesType.Manga, Genres = new List<string> { "Adventure" }, Overview = "Pirates" };
            _magazine = new Series { Id = 16, Title = "Weekly Shōnen Jump", SeriesType = SeriesType.Magazine, Genres = new List<string> { "Anthology" }, Overview = "Magazine" };
            _chapter = new Work { Id = 810, Number = 810 };

            _otherMagazine = new Series { Id = 18, Title = "Jump SQ", SeriesType = SeriesType.Magazine };

            Mocker.GetMock<ISeriesRepository>()
                  .Setup(s => s.Find(It.IsAny<int>()))
                  .Returns<int>(id => new[] { _story, _magazine, _otherMagazine }.SingleOrDefault(s => s.Id == id));
        }

        private void GivenLinkedTo(params Series[] series)
        {
            GivenLinkedToIds(series.Select(s => s.Id).ToArray());
        }

        private void GivenLinkedToIds(params int[] seriesIds)
        {
            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorkLinks(It.IsAny<IEnumerable<int>>()))
                  .Returns(seriesIds.Select(id => new WorkLink { SeriesId = id, WorkId = _chapter.Id }).ToList());
        }

        private WorkFile GivenFileHeldBy(Series series)
        {
            return new WorkFile
            {
                SeriesId = series.Id,
                Series = series,
                Works = new List<Work> { _chapter },
                Languages = new List<Language> { Language.English },
                MediaInfo = new ComicMediaInfoModel { LanguageISO = "en" }
            };
        }

        [Test]
        public void should_tag_magazine_held_chapter_with_story_series()
        {
            GivenLinkedTo(_magazine, _story);

            var result = Subject.GetChapterMetadata(GivenFileHeldBy(_magazine));

            result.Series.Should().Be("ONE PIECE");
            result.Genre.Should().Be("Adventure");
            result.Summary.Should().Be("Pirates");
            result.SeriesGroup.Should().Be("Weekly Shōnen Jump");
        }

        [Test]
        public void should_group_story_held_chapter_under_magazine()
        {
            GivenLinkedTo(_magazine, _story);

            var result = Subject.GetChapterMetadata(GivenFileHeldBy(_story));

            result.Series.Should().Be("ONE PIECE");
            result.SeriesGroup.Should().Be("Weekly Shōnen Jump");
        }

        [Test]
        public void should_keep_magazine_title_without_story_series()
        {
            GivenLinkedTo(_magazine);

            var result = Subject.GetChapterMetadata(GivenFileHeldBy(_magazine));

            result.Series.Should().Be("Weekly Shōnen Jump");
            result.SeriesGroup.Should().BeNull();
        }

        [Test]
        public void should_not_group_chapter_without_magazine()
        {
            GivenLinkedTo(_story);

            Subject.GetChapterMetadata(GivenFileHeldBy(_story)).SeriesGroup.Should().BeNull();
        }

        [Test]
        public void should_group_other_magazines_without_story_series()
        {
            GivenLinkedTo(_magazine, _otherMagazine);

            var result = Subject.GetChapterMetadata(GivenFileHeldBy(_magazine));

            result.Series.Should().Be("Weekly Shōnen Jump");
            result.SeriesGroup.Should().Be("Jump SQ");
        }

        [Test]
        public void should_group_magazine_that_printed_only_part_of_the_file()
        {
            var second = new Work { Id = 811, Number = 811 };
            var file = GivenFileHeldBy(_story);
            file.Works = new List<Work> { _chapter, second };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorkLinks(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<WorkLink>
                  {
                      new() { SeriesId = _story.Id, WorkId = _chapter.Id },
                      new() { SeriesId = _story.Id, WorkId = second.Id },
                      new() { SeriesId = _magazine.Id, WorkId = second.Id }
                  });

            var result = Subject.GetChapterMetadata(file);

            result.Series.Should().Be("ONE PIECE");
            result.SeriesGroup.Should().Be("Weekly Shōnen Jump");
        }

        [Test]
        public void should_skip_linked_series_that_no_longer_exist()
        {
            GivenLinkedToIds(_magazine.Id, 99);

            Subject.GetChapterMetadata(GivenFileHeldBy(_magazine)).Series.Should().Be("Weekly Shōnen Jump");
        }

        [Test]
        public void should_write_magazine_as_metron_reprint()
        {
            GivenLinkedTo(_magazine, _story);
            var file = GivenFileHeldBy(_story);
            _story.Path = @"C:\library\ONE PIECE".AsOsAgnostic();
            file.RelativePath = "One Piece - c810.cbz";
            var path = Path.Combine(_story.Path, file.RelativePath);

            Mocker.SetConstant<IMetronInfoMapper>(new MetronInfoMapper());
            Mocker.SetConstant<IMetronInfoXmlWriter>(new MetronInfoXmlWriter());
            GivenComicTagServices();
            Mocker.GetMock<IConfigService>().SetupGet(s => s.WriteComicTags).Returns(WriteComicTagsType.AllFiles);
            Mocker.GetMock<IConfigService>().SetupGet(s => s.WriteComicTagsFormat).Returns(WriteComicTagsFormat.MetronInfo);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(path)).Returns(true);
            Mocker.GetMock<IComicArchiveWriter>().Setup(s => s.CanWrite(path)).Returns(true);

            Subject.WriteTags(file, false);

            Mocker.GetMock<IComicArchiveWriter>()
                  .Verify(v => v.WriteMetadata(path, It.IsAny<ComicInfoModel>(), It.Is<MetronInfoModel>(m => m.Reprints.Single().Value == "Weekly Shōnen Jump")), Times.Once());
        }

        [Test]
        public void should_report_retag_for_file_holder()
        {
            GivenLinkedTo(_magazine, _story);
            var file = GivenFileHeldBy(_magazine);
            _magazine.Path = @"C:\library\Weekly Shonen Jump".AsOsAgnostic();
            file.RelativePath = "One Piece - c810.cbz";
            var path = Path.Combine(_magazine.Path, file.RelativePath);

            Mocker.GetMock<IConfigService>().SetupGet(s => s.WriteComicTags).Returns(WriteComicTagsType.AllFiles);
            Mocker.GetMock<IConfigService>().SetupGet(s => s.WriteComicTagsFormat).Returns(WriteComicTagsFormat.ComicInfo);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(path)).Returns(true);
            Mocker.GetMock<IComicArchiveWriter>().Setup(s => s.CanWrite(path)).Returns(true);

            Subject.WriteTags(file, false);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.Is<WorkFileRetaggedEvent>(e => e.Series == _magazine)), Times.Once());
        }

        [Test]
        public void should_relink_copies_after_writing_tags()
        {
            GivenLinkedTo(_magazine, _story);
            var file = GivenFileHeldBy(_story);
            file.Id = 5;
            _story.Path = @"C:\library\ONE PIECE".AsOsAgnostic();
            file.RelativePath = "One Piece - c810.cbz";
            var path = Path.Combine(_story.Path, file.RelativePath);
            var copies = new List<WorkFile> { new() { Id = 6, SeriesId = 16 }, new() { Id = 7, SeriesId = 18 } };
            var calls = new List<string>();

            Mocker.GetMock<IConfigService>().SetupGet(s => s.WriteComicTags).Returns(WriteComicTagsType.AllFiles);
            Mocker.GetMock<IConfigService>().SetupGet(s => s.WriteComicTagsFormat).Returns(WriteComicTagsFormat.ComicInfo);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(path)).Returns(true);
            Mocker.GetMock<IComicArchiveWriter>().Setup(s => s.CanWrite(path)).Returns(true);
            Mocker.GetMock<IComicArchiveWriter>()
                  .Setup(s => s.WriteMetadata(path, It.IsAny<ComicInfoModel>(), It.IsAny<MetronInfoModel>()))
                  .Callback(() => calls.Add("write"));
            Mocker.GetMock<ILinkedWorkFileService>()
                  .Setup(s => s.FindCopies(file))
                  .Callback(() => calls.Add("find"))
                  .Returns(copies);

            Subject.WriteTags(file, false);

            calls.Should().Equal("find", "write");
            Mocker.GetMock<ILinkedWorkFileService>().Verify(v => v.Relink(file, path, copies[0], null), Times.Once());
            Mocker.GetMock<ILinkedWorkFileService>().Verify(v => v.Relink(file, path, copies[1], null), Times.Once());
        }

        [Test]
        public void should_report_retag_for_relinked_copies()
        {
            GivenLinkedTo(_magazine, _story);
            var file = GivenFileHeldBy(_story);
            file.Id = 5;
            _story.Path = @"C:\library\ONE PIECE".AsOsAgnostic();
            file.RelativePath = "One Piece - c810.cbz";
            var path = Path.Combine(_story.Path, file.RelativePath);
            var copy = new WorkFile { Id = 6, SeriesId = 16 };

            Mocker.GetMock<IConfigService>().SetupGet(s => s.WriteComicTags).Returns(WriteComicTagsType.AllFiles);
            Mocker.GetMock<IConfigService>().SetupGet(s => s.WriteComicTagsFormat).Returns(WriteComicTagsFormat.ComicInfo);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(path)).Returns(true);
            Mocker.GetMock<IComicArchiveWriter>().Setup(s => s.CanWrite(path)).Returns(true);
            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(16)).Returns(_magazine);
            Mocker.GetMock<ILinkedWorkFileService>().Setup(s => s.FindCopies(file)).Returns(new List<WorkFile> { copy });
            Mocker.GetMock<ILinkedWorkFileService>().Setup(s => s.Relink(file, path, copy, null)).Returns(true);

            Subject.WriteTags(file, false);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(v => v.PublishEvent(It.Is<WorkFileRetaggedEvent>(e => e.Series == _magazine && e.WorkFile == copy)), Times.Once());
        }

        [Test]
        public void should_skip_files_of_deleted_series_when_syncing()
        {
            GivenLinkedTo(_story);
            var surviving = GivenFileHeldBy(_story);
            surviving.Id = 1;
            surviving.Series = null;
            surviving.RelativePath = "c810.cbz";
            var orphan = new WorkFile { Id = 2, SeriesId = 99, RelativePath = "c810.cbz", Works = new List<Work> { _chapter } };
            _story.Path = @"C:\library\ONE PIECE".AsOsAgnostic();

            Mocker.GetMock<IConfigService>().SetupGet(s => s.WriteComicTags).Returns(WriteComicTagsType.Sync);
            Mocker.GetMock<IMediaFileService>().Setup(s => s.GetFilesByWorks(It.IsAny<List<int>>())).Returns(new List<WorkFile> { orphan, surviving });
            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(_story.Id)).Returns(_story);
            Mocker.GetMock<ISeriesService>().Setup(s => s.GetSeries(99)).Throws(new System.InvalidOperationException("deleted"));

            Subject.SyncTags(new List<Work> { _chapter });

            Mocker.GetMock<IDiskProvider>().Verify(v => v.FileExists(Path.Combine(_story.Path, "c810.cbz")), Times.Once());
            ExceptionVerification.ExpectedWarns(1);
        }
    }
}
