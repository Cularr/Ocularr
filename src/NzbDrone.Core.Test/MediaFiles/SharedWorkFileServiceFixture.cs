using System;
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
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class SharedWorkFileServiceFixture : CoreTest<SharedWorkFileService>
    {
        private Series _series;
        private Series _magazine;
        private Work _chapter;
        private WorkFile _imported;
        private List<WorkLink> _links;
        private List<WorkFile> _files;
        private SeriesWorks _magazineWorks;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1, Path = @"C:\Test\Series Title".AsOsAgnostic(), SeriesType = SeriesType.Manga };
            _magazine = new Series { Id = 2, Path = @"C:\Test\Weekly Series Title Magazine".AsOsAgnostic(), SeriesType = SeriesType.Magazine };
            _chapter = new Work { Id = 823, SeriesId = 1, Kind = WorkKind.Chapter };
            _imported = new WorkFile { Id = 10, SeriesId = 1, RelativePath = "Series Title - c823.cbz", Quality = new QualityModel(Quality.RetailLQ), Works = new List<Work> { _chapter } };
            _links = new List<WorkLink> { new() { WorkId = 823, SeriesId = 1, Monitored = true }, new() { WorkId = 823, SeriesId = 2, Monitored = true } };
            _files = new List<WorkFile> { _imported };
            _magazineWorks = new SeriesWorks { Works = new List<Work> { new() { Id = 823, SeriesId = 2, Kind = WorkKind.Chapter } } };

            Mocker.GetMock<IConfigService>().SetupGet(s => s.SharedWorkFiles).Returns(SharedWorkFileMode.HardLink);

            Mocker.GetMock<IWorkLinkRepository>()
                  .Setup(s => s.GetByWorkIds(It.IsAny<List<int>>()))
                  .Returns<List<int>>(ids => _links.Where(l => ids.Contains(l.WorkId)).ToList());

            Mocker.GetMock<ISeriesService>()
                  .Setup(s => s.GetSeries(It.IsAny<IEnumerable<int>>()))
                  .Returns<IEnumerable<int>>(ids => new List<Series> { _series, _magazine }.Where(s => ids.Contains(s.Id)).ToList());

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesByWorks(It.IsAny<List<int>>()))
                  .Returns<List<int>>(ids => _files.Where(f => f.Works.Value.Any(w => ids.Contains(w.Id))).ToList());

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(2))
                  .Returns(() => _magazineWorks);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorks(2, It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Work> { new Work { Id = 823, SeriesId = 2, Kind = WorkKind.Chapter, VolumeNumber = 2016 } });

            Mocker.GetMock<IMoveWorkFiles>()
                  .Setup(s => s.LinkWorkFile(It.IsAny<WorkFile>(), _magazine, It.IsAny<List<Work>>(), It.IsAny<TransferMode>()))
                  .Callback<WorkFile, Series, List<Work>, TransferMode>((f, s, w, m) => f.RelativePath = "Series Title Magazine - Series Title 823.cbz")
                  .Returns<WorkFile, Series, List<Work>, TransferMode>((f, s, w, m) => f);
        }

        private void Import()
        {
            var localWork = new LocalWork { Series = _series, Works = new List<Work> { _chapter } };

            Subject.Handle(new ChapterImportedEvent(localWork, _imported, new List<DeletedWorkFile>(), true, null));
        }

        private void VerifyLinked(TransferMode mode)
        {
            Mocker.GetMock<IMoveWorkFiles>()
                  .Verify(v => v.LinkWorkFile(It.Is<WorkFile>(f => f != _imported && f.SeriesId == 2 && f.Path == Path.Combine(_series.Path, "Series Title - c823.cbz")), _magazine, It.IsAny<List<Work>>(), mode), Times.Once());

            Mocker.GetMock<IMediaFileService>()
                  .Verify(v => v.Add(It.Is<WorkFile>(f => f.SeriesId == 2 && f.RelativePath == "Series Title Magazine - Series Title 823.cbz" && f.VolumeNumber == 2016 && f.Works.Value.Single().Id == 823)), Times.Once());
        }

        private void VerifyNothing()
        {
            Mocker.GetMock<IMoveWorkFiles>()
                  .Verify(v => v.LinkWorkFile(It.IsAny<WorkFile>(), It.IsAny<Series>(), It.IsAny<List<Work>>(), It.IsAny<TransferMode>()), Times.Never());

            Mocker.GetMock<IMediaFileService>()
                  .Verify(v => v.Add(It.IsAny<WorkFile>()), Times.Never());
        }

        [Test]
        public void should_hardlink_an_imported_chapter_into_the_magazine()
        {
            Import();

            VerifyLinked(TransferMode.HardLink);
        }

        [Test]
        public void should_hardlink_or_copy_when_set()
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.SharedWorkFiles).Returns(SharedWorkFileMode.HardLinkOrCopy);

            Import();

            VerifyLinked(TransferMode.HardLinkOrCopy);
        }

        [Test]
        public void should_not_link_when_set_to_none()
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.SharedWorkFiles).Returns(SharedWorkFileMode.None);

            Import();

            VerifyNothing();
        }

        [Test]
        public void should_not_link_into_a_series_that_has_its_own_file()
        {
            _files.Add(new WorkFile { Id = 11, SeriesId = 2, RelativePath = "Series Title Magazine 2016-20.cbz", Works = new List<Work> { _chapter } });

            Import();

            VerifyNothing();
        }

        [Test]
        public void should_not_link_into_a_magazine_whose_issue_holds_the_chapter()
        {
            var issue = new Work { Id = 900, SeriesId = 2, Kind = WorkKind.Magazine };
            _magazineWorks.Works.Add(issue);
            _magazineWorks.Bindings = new List<WorkBinding> { new() { SeriesId = 2, ParentWorkId = 900, ChildWorkId = 823 } };
            _files.Add(new WorkFile { Id = 11, SeriesId = 2, RelativePath = "Series Title Magazine 2016-20.cbz", Works = new List<Work> { issue } });

            Import();

            VerifyNothing();
        }

        [Test]
        public void should_link_a_chapter_part_when_the_series_only_has_another_part()
        {
            _imported.IsChapterPart = true;
            _imported.ChapterPart = 2;
            _imported.ChapterPartTotal = 2;
            _files.Add(new WorkFile { Id = 11, SeriesId = 2, RelativePath = "Series Title Magazine part 1.cbz", IsChapterPart = true, ChapterPart = 1, ChapterPartTotal = 2, Works = new List<Work> { _chapter } });

            Import();

            VerifyLinked(TransferMode.HardLink);
        }

        [Test]
        public void should_link_a_chapter_part_when_the_other_part_has_no_total()
        {
            _imported.IsChapterPart = true;
            _imported.ChapterPart = 2;
            _imported.ChapterPartTotal = 2;
            _files.Add(new WorkFile { Id = 11, SeriesId = 2, IsChapterPart = true, ChapterPart = 1, Works = new List<Work> { _chapter } });

            Import();

            VerifyLinked(TransferMode.HardLink);
        }

        [Test]
        public void should_not_link_a_chapter_part_beyond_the_total_of_the_series_set()
        {
            _imported.IsChapterPart = true;
            _imported.ChapterPart = 3;
            _files.Add(new WorkFile { Id = 11, SeriesId = 2, IsChapterPart = true, ChapterPart = 1, ChapterPartTotal = 2, Works = new List<Work> { _chapter } });
            _files.Add(new WorkFile { Id = 12, SeriesId = 2, IsChapterPart = true, ChapterPart = 2, ChapterPartTotal = 2, Works = new List<Work> { _chapter } });

            Import();

            VerifyNothing();
        }

        [Test]
        public void should_link_the_last_chapter_part_when_only_it_declares_the_total()
        {
            _imported.IsChapterPart = true;
            _imported.ChapterPart = 3;
            _imported.ChapterPartTotal = 3;
            _files.Add(new WorkFile { Id = 11, SeriesId = 2, IsChapterPart = true, ChapterPart = 1, Works = new List<Work> { _chapter } });
            _files.Add(new WorkFile { Id = 12, SeriesId = 2, IsChapterPart = true, ChapterPart = 2, Works = new List<Work> { _chapter } });

            Import();

            VerifyLinked(TransferMode.HardLink);
        }

        [Test]
        public void should_not_link_a_chapter_part_the_series_already_has()
        {
            _imported.IsChapterPart = true;
            _imported.ChapterPart = 2;
            _imported.ChapterPartTotal = 2;
            _files.Add(new WorkFile { Id = 11, SeriesId = 2, RelativePath = "Series Title Magazine part 2.cbz", IsChapterPart = true, ChapterPart = 2, ChapterPartTotal = 2, Works = new List<Work> { _chapter } });

            Import();

            VerifyNothing();
        }

        [Test]
        public void should_not_link_a_chapter_part_of_another_release_into_a_chapter_part_set()
        {
            _imported.IsChapterPart = true;
            _imported.ChapterPart = 3;
            _imported.ChapterPartTotal = 3;
            _files.Add(new WorkFile { Id = 11, SeriesId = 2, IsChapterPart = true, ChapterPart = 1, ChapterPartTotal = 2, Works = new List<Work> { _chapter } });
            _files.Add(new WorkFile { Id = 12, SeriesId = 2, IsChapterPart = true, ChapterPart = 2, ChapterPartTotal = 2, Works = new List<Work> { _chapter } });

            Import();

            VerifyNothing();
        }

        [Test]
        public void should_not_link_into_a_series_that_monitors_only_some_works_of_the_file()
        {
            var second = new Work { Id = 824, SeriesId = 1, Kind = WorkKind.Chapter };
            _imported.Works = new List<Work> { _chapter, second };
            _links.Add(new WorkLink { WorkId = 824, SeriesId = 1, Monitored = true });
            _links.Add(new WorkLink { WorkId = 824, SeriesId = 2, Monitored = false });

            Import();

            VerifyNothing();
        }

        [Test]
        public void should_name_the_linked_file_from_the_imported_file_name()
        {
            string named = null;

            Mocker.GetMock<IMoveWorkFiles>()
                  .Setup(s => s.LinkWorkFile(It.IsAny<WorkFile>(), _magazine, It.IsAny<List<Work>>(), It.IsAny<TransferMode>()))
                  .Callback<WorkFile, Series, List<Work>, TransferMode>((f, s, w, m) => named = f.RelativePath)
                  .Returns<WorkFile, Series, List<Work>, TransferMode>((f, s, w, m) => f);

            Import();

            named.Should().Be("Series Title - c823.cbz");
        }

        [Test]
        public void should_create_extras_for_the_linked_file()
        {
            Import();

            Mocker.GetMock<NzbDrone.Core.Extras.IExtraService>()
                  .Verify(v => v.CreateAfterChapterImport(_magazine, It.Is<WorkFile>(f => f.SeriesId == 2)), Times.Once());
        }

        [Test]
        public void should_not_link_a_chapter_part_into_a_series_holding_partial_chapters()
        {
            var partial = new Work { Id = 830, SeriesId = 2, Kind = WorkKind.PartialChapter };
            _magazineWorks.Works.Add(partial);
            _magazineWorks.Bindings = new List<WorkBinding> { new() { SeriesId = 2, ParentWorkId = 823, ChildWorkId = 830 } };
            _files.Add(new WorkFile { Id = 11, SeriesId = 2, Works = new List<Work> { partial } });
            _imported.IsChapterPart = true;
            _imported.ChapterPart = 1;
            _imported.ChapterPartTotal = 2;

            Import();

            VerifyNothing();
        }

        [Test]
        public void should_not_link_a_chapter_part_into_a_series_holding_chapter_parts_on_a_partial_chapter()
        {
            var partial = new Work { Id = 830, SeriesId = 2, Kind = WorkKind.PartialChapter };
            _magazineWorks.Works.Add(partial);
            _magazineWorks.Bindings = new List<WorkBinding> { new() { SeriesId = 2, ParentWorkId = 823, ChildWorkId = 830 } };
            _files.Add(new WorkFile { Id = 11, SeriesId = 2, IsChapterPart = true, ChapterPart = 1, ChapterPartTotal = 2, Works = new List<Work> { partial } });
            _imported.IsChapterPart = true;
            _imported.ChapterPart = 2;
            _imported.ChapterPartTotal = 2;

            Import();

            VerifyNothing();
        }

        [Test]
        public void should_not_link_into_a_series_that_does_not_monitor_the_work()
        {
            _links[1].Monitored = false;

            Import();

            VerifyNothing();
        }

        [Test]
        public void should_not_link_into_an_unmonitored_edition()
        {
            _links[1].InMonitoredEdition = false;

            Import();

            VerifyNothing();
        }

        [Test]
        public void should_not_link_a_file_whose_works_the_other_series_does_not_link()
        {
            var volume = new Work { Id = 84, SeriesId = 1, Kind = WorkKind.Volume };
            _imported.Works = new List<Work> { volume, _chapter };

            Import();

            VerifyNothing();
        }

        [Test]
        public void should_skip_quietly_when_a_hardlink_is_not_possible()
        {
            Mocker.GetMock<IMoveWorkFiles>()
                  .Setup(s => s.LinkWorkFile(It.IsAny<WorkFile>(), It.IsAny<Series>(), It.IsAny<List<Work>>(), TransferMode.HardLink))
                  .Throws(new IOException("Invalid cross-device link"));

            var source = new Mock<IMount>();
            var target = new Mock<IMount>();
            source.SetupGet(m => m.RootDirectory).Returns("/mnt/a");
            target.SetupGet(m => m.RootDirectory).Returns("/mnt/b");
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FolderExists(It.Is<string>(p => p == _series.Path || p == _magazine.Path))).Returns(true);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetMount(_series.Path)).Returns(source.Object);
            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetMount(_magazine.Path)).Returns(target.Object);

            Import();

            Mocker.GetMock<IMediaFileService>()
                  .Verify(v => v.Add(It.IsAny<WorkFile>()), Times.Never());
        }

        [Test]
        public void should_keep_detected_language_on_linked_copy()
        {
            _imported.Languages = new List<Language> { Language.English };
            _imported.LanguageDetected = true;

            Import();

            Mocker.GetMock<IMediaFileService>()
                  .Verify(v => v.Add(It.Is<WorkFile>(f => f.SeriesId == 2 && f.LanguageDetected)), Times.Once());
        }
    }
}
