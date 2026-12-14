using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.ChapterImport.Specifications;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Specifications
{
    [TestFixture]
    public class MatchesFolderSpecificationFixture : CoreTest<MatchesFolderSpecification>
    {
        private SeriesWorks _seriesWorks;
        private LocalWork _localWork;

        [SetUp]
        public void Setup()
        {
            _localWork = Builder<LocalWork>.CreateNew()
                                           .With(l => l.Path = @"C:\Test\Unsorted\Series.Title.V01C01.720p.Digital\Chapter 05.cbz".AsOsAgnostic())
                                           .With(l => l.FileChapterInfo =
                                               Builder<ParsedWorkInfo>.CreateNew()
                                                                         .With(p => p.ChapterNumbers = [5])
                                                                         .With(p => p.VolumeNumbers = [1])
                                                                         .With(p => p.FullVolume = false)
                                                                         .Build())
                                           .With(l => l.FolderChapterInfo =
                                               Builder<ParsedWorkInfo>.CreateNew()
                                                                         .With(p => p.ChapterNumbers = [1])
                                                                         .With(p => p.VolumeNumbers = [1])
                                                                         .With(p => p.FullVolume = false)
                                                                         .Build())
                                           .With(l => l.Series = new Series { Id = 1 })
                                           .Build();

            _seriesWorks = new SeriesWorks();

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(It.IsAny<int>()))
                  .Returns(_seriesWorks);
        }

        private void GivenChapters(ParsedWorkInfo parsedWorkInfo, decimal[] chapterNumbers)
        {
            var volumeNumber = parsedWorkInfo.VolumeNumbers.First();

            var chapters = chapterNumbers.Select(n => (int)n).Select(n =>
                Builder<Work>.CreateNew()
                                .With(e => e.Id = (volumeNumber * 10) + n)
                                .With(e => e.VolumeNumber = volumeNumber)
                                .With(e => e.Number = n)
                                .Build())
            .ToList();

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetWorks(parsedWorkInfo, It.IsAny<Series>(), null))
                  .Returns(chapters);

            _seriesWorks.Works.AddRange(chapters);
        }

        [Test]
        public void should_be_accepted_if_file_chapter_is_bound_to_folder_volume()
        {
            var volume = new Work { Id = 100, Kind = WorkKind.Volume, Number = 1 };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetWorks(_localWork.FolderChapterInfo, It.IsAny<Series>(), null))
                  .Returns(new List<Work> { volume });

            GivenChapters(_localWork.FileChapterInfo, new decimal[] { 5 });

            _seriesWorks.Works.Add(volume);
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = 15 });

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_resolve_folder_with_edition_evidence_of_the_file()
        {
            var folderVolume = new Work { Id = 100, Kind = WorkKind.Volume, Number = 1 };
            var fileVolume = new Work { Id = 200, Kind = WorkKind.Volume, Number = 1 };
            _localWork.FileChapterInfo.FallbackLanguage = Language.German;

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetWorks(_localWork.FolderChapterInfo, It.IsAny<Series>(), null))
                  .Returns(new List<Work> { folderVolume });

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetWorks(It.Is<ParsedWorkInfo>(p => p != _localWork.FolderChapterInfo && p.ChapterNumbers.SequenceEqual(new decimal[] { 1 }) && p.FallbackLanguage == Language.German), It.IsAny<Series>(), null))
                  .Returns(new List<Work> { fileVolume });

            GivenChapters(_localWork.FileChapterInfo, new decimal[] { 5 });

            _seriesWorks.Works.Add(folderVolume);
            _seriesWorks.Works.Add(fileVolume);
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = fileVolume.Id, ChildWorkId = 15 });

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_resolve_folder_with_source_read_from_file_name()
        {
            var folderVolume = new Work { Id = 100, Kind = WorkKind.Volume, Number = 1 };
            var fileVolume = new Work { Id = 200, Kind = WorkKind.Volume, Number = 1 };
            _localWork.FileChapterInfo.Quality = new QualityModel(Quality.DigitalMQ) { SourceDetectionSource = QualityDetectionSource.Name };
            _localWork.FolderChapterInfo.Quality = new QualityModel(Quality.ScanLQ) { SourceDetectionSource = QualityDetectionSource.Extension };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetWorks(It.IsAny<ParsedWorkInfo>(), It.IsAny<Series>(), null))
                  .Returns<ParsedWorkInfo, Series, SeriesWorks>((p, _, _) => new List<Work> { p.Quality.Quality == Quality.DigitalMQ ? fileVolume : folderVolume });

            _seriesWorks.Works.Add(folderVolume);
            _seriesWorks.Works.Add(fileVolume);

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_resolve_folder_with_file_name_language_when_folder_has_none()
        {
            var folderVolume = new Work { Id = 100, Kind = WorkKind.Volume, Number = 1 };
            var fileVolume = new Work { Id = 200, Kind = WorkKind.Volume, Number = 1 };
            _localWork.FileChapterInfo.Languages = new List<Language> { Language.English };
            _localWork.FolderChapterInfo.Languages = new List<Language> { Language.Unknown };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetWorks(_localWork.FolderChapterInfo, It.IsAny<Series>(), null))
                  .Returns(new List<Work> { folderVolume });

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetWorks(It.Is<ParsedWorkInfo>(p => p != _localWork.FolderChapterInfo && p.ChapterNumbers.SequenceEqual(new decimal[] { 1 }) && p.Languages.Contains(Language.English)), It.IsAny<Series>(), null))
                  .Returns(new List<Work> { fileVolume });

            GivenChapters(_localWork.FileChapterInfo, new decimal[] { 5 });

            _seriesWorks.Works.Add(folderVolume);
            _seriesWorks.Works.Add(fileVolume);
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = fileVolume.Id, ChildWorkId = 15 });

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_check_folder_with_series_works_of_the_import()
        {
            var folderChapter = new Work { Id = 11, VolumeNumber = 1, Number = 1 };
            var fileChapter = new Work { Id = 15, VolumeNumber = 1, Number = 5 };
            _localWork.SeriesWorks = new SeriesWorks { Works = new List<Work> { folderChapter, fileChapter } };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetWorks(_localWork.FolderChapterInfo, It.IsAny<Series>(), _localWork.SeriesWorks))
                  .Returns(new List<Work> { folderChapter });
            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetWorks(_localWork.FileChapterInfo, It.IsAny<Series>(), _localWork.SeriesWorks))
                  .Returns(new List<Work> { fileChapter });

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeFalse();

            Mocker.GetMock<IWorkService>().Verify(s => s.GetSeriesWorks(It.IsAny<int>()), Times.Never());
            Mocker.GetMock<IParsingService>().Verify(s => s.GetWorks(It.IsAny<ParsedWorkInfo>(), It.IsAny<Series>()), Times.Never());
        }

        [Test]
        public void should_be_accepted_for_existing_file()
        {
            _localWork.ExistingFile = true;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_folder_name_is_not_parseable()
        {
            _localWork.Path = @"C:\Test\Unsorted\Series.Title\Chapter 01.cbz".AsOsAgnostic();
            _localWork.FolderChapterInfo = null;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_file_name_is_not_parseable()
        {
            _localWork.Path = @"C:\Test\Unsorted\Series.Title.V01C01\AFDAFD.cbz".AsOsAgnostic();
            _localWork.FileChapterInfo = null;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_should_be_accepted_for_full_volume()
        {
            _localWork.Path = @"C:\Test\Unsorted\Series.Title.V01\Chapter 01.cbz".AsOsAgnostic();
            _localWork.FolderChapterInfo.ChapterNumbers = Array.Empty<decimal>();
            _localWork.FolderChapterInfo.FullVolume = true;

            GivenChapters(_localWork.FileChapterInfo, _localWork.FileChapterInfo.ChapterNumbers);
            GivenChapters(_localWork.FolderChapterInfo, [1, 2, 3, 4, 5]);

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_file_and_folder_have_the_same_chapter()
        {
            _localWork.FileChapterInfo.ChapterNumbers = [1];
            _localWork.FolderChapterInfo.ChapterNumbers = [1];
            _localWork.Path = @"C:\Test\Unsorted\Series.Title.V01C01.720p.Digital\Chapter 01.cbz".AsOsAgnostic();

            GivenChapters(_localWork.FileChapterInfo, _localWork.FileChapterInfo.ChapterNumbers);
            GivenChapters(_localWork.FolderChapterInfo, _localWork.FolderChapterInfo.ChapterNumbers);

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_file_is_one_chapter_in_folder()
        {
            _localWork.FileChapterInfo.ChapterNumbers = [1];
            _localWork.FolderChapterInfo.ChapterNumbers = [1];
            _localWork.Path = @"C:\Test\Unsorted\Series.Title.V01C01-C02.720p.Digital\Chapter 01.cbz".AsOsAgnostic();

            GivenChapters(_localWork.FileChapterInfo, _localWork.FileChapterInfo.ChapterNumbers);
            GivenChapters(_localWork.FolderChapterInfo, _localWork.FolderChapterInfo.ChapterNumbers);

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_disregard_subfolder()
        {
            _localWork.FileChapterInfo.ChapterNumbers = [5, 6];
            _localWork.FolderChapterInfo.ChapterNumbers = [1, 2];
            _localWork.Path = @"C:\Test\Unsorted\Series.Title.V01C01-C02.720p.Digital\Chapter 05-06.cbz".AsOsAgnostic();

            GivenChapters(_localWork.FileChapterInfo, _localWork.FileChapterInfo.ChapterNumbers);
            GivenChapters(_localWork.FolderChapterInfo, _localWork.FolderChapterInfo.ChapterNumbers);

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_file_and_folder_do_not_have_same_chapter()
        {
            _localWork.Path = @"C:\Test\Unsorted\Series.Title.V01C01.720p.Digital\Chapter 05.cbz".AsOsAgnostic();

            GivenChapters(_localWork.FileChapterInfo, _localWork.FileChapterInfo.ChapterNumbers);
            GivenChapters(_localWork.FolderChapterInfo, _localWork.FolderChapterInfo.ChapterNumbers);

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_file_and_folder_do_not_have_the_same_chapters()
        {
            _localWork.FileChapterInfo.ChapterNumbers = [5, 6];
            _localWork.FolderChapterInfo.ChapterNumbers = [1, 2];
            _localWork.Path = @"C:\Test\Unsorted\Series.Title.V01C01-C02.720p.Digital\Chapter 05-06.cbz".AsOsAgnostic();

            GivenChapters(_localWork.FileChapterInfo, _localWork.FileChapterInfo.ChapterNumbers);
            GivenChapters(_localWork.FolderChapterInfo, _localWork.FolderChapterInfo.ChapterNumbers);

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_file_and_folder_do_not_have_chapters_from_the_same_volume()
        {
            _localWork.FileChapterInfo.VolumeNumbers = [2];
            _localWork.FileChapterInfo.ChapterNumbers = [1];

            _localWork.FolderChapterInfo.FullVolume = true;
            _localWork.FolderChapterInfo.VolumeNumbers = [1];
            _localWork.FolderChapterInfo.ChapterNumbers = [1, 2];

            GivenChapters(_localWork.FileChapterInfo, _localWork.FileChapterInfo.ChapterNumbers);
            GivenChapters(_localWork.FolderChapterInfo, _localWork.FolderChapterInfo.ChapterNumbers);

            _localWork.Path = @"C:\Test\Unsorted\Series.Title.V01.720p.Digital\V02C01.cbz".AsOsAgnostic();

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_file_and_folder_do_not_have_chapters_from_the_same_partial_volume()
        {
            _localWork.FileChapterInfo.VolumeNumbers = [2];
            _localWork.FileChapterInfo.ChapterNumbers = [1];

            _localWork.FolderChapterInfo.VolumeNumbers = [1];
            _localWork.FolderChapterInfo.ChapterNumbers = [1, 2];

            GivenChapters(_localWork.FileChapterInfo, _localWork.FileChapterInfo.ChapterNumbers);
            GivenChapters(_localWork.FolderChapterInfo, _localWork.FolderChapterInfo.ChapterNumbers);

            _localWork.Path = @"C:\Test\Unsorted\Series.Title.V01.720p.Digital\V02C01.cbz".AsOsAgnostic();

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_accepted_if_file_and_folder_have_chapters_from_the_same_volume()
        {
            _localWork.FileChapterInfo.VolumeNumbers = [1];
            _localWork.FileChapterInfo.ChapterNumbers = [1];

            _localWork.FolderChapterInfo.FullVolume = true;
            _localWork.FolderChapterInfo.VolumeNumbers = [1];
            _localWork.FolderChapterInfo.ChapterNumbers = [1, 2];

            GivenChapters(_localWork.FileChapterInfo, _localWork.FileChapterInfo.ChapterNumbers);
            GivenChapters(_localWork.FolderChapterInfo, _localWork.FolderChapterInfo.ChapterNumbers);

            _localWork.Path = @"C:\Test\Unsorted\Series.Title.V01.720p.Digital\V01C01.cbz".AsOsAgnostic();

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_both_file_and_folder_info_map_to_same_special()
        {
            var folderTitle = "Some.Special.v02.Special.ScanHD-TestGroup";
            var fileTitle = "Some.Special.v02.Special.ScanHD-TestGroup.cbz";

            var folderInfo = Parser.Parser.ParseTitle(folderTitle);
            var fileInfo = Parser.Parser.ParseTitle(fileTitle);

            folderInfo.Should().NotBeNull("folder title should be parseable");
            fileInfo.Should().NotBeNull("file title should be parseable");

            var localWork = new LocalWork
            {
                FileChapterInfo = fileInfo,
                FolderChapterInfo = folderInfo,
                Series = new Comic.Series
                {
                    Id = 1,
                    Title = "Some Special"
                }
            };

            var chapters = new List<Work>
            {
                Builder<Work>.CreateNew()
                    .With(e => e.Id = 1)
                    .With(e => e.VolumeNumber = 2)
                    .With(e => e.Number = 1)
                    .Build()
            };

            Mocker.GetMock<IParsingService>()
                .Setup(s => s.GetWorks(fileInfo, It.IsAny<Series>(), null))
                .Returns(chapters);

            Mocker.GetMock<IParsingService>()
                .Setup(s => s.GetWorks(folderInfo, It.IsAny<Series>(), null))
                .Returns(chapters);

            Subject.IsSatisfiedBy(localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_file_has_absolute_chapter_number_and_folder_uses_standard()
        {
            _localWork.FileChapterInfo.VolumeNumbers = [1];
            _localWork.FileChapterInfo.AbsoluteChapterNumbers = [1];

            _localWork.FolderChapterInfo.VolumeNumbers = [1];
            _localWork.FolderChapterInfo.ChapterNumbers = [1, 2];

            GivenChapters(_localWork.FileChapterInfo, [1]);
            GivenChapters(_localWork.FolderChapterInfo, _localWork.FolderChapterInfo.ChapterNumbers);

            _localWork.Path = @"C:\Test\Unsorted\Series.Title.V01.720p.Digital\Chapter 001.cbz".AsOsAgnostic();

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }
    }
}
