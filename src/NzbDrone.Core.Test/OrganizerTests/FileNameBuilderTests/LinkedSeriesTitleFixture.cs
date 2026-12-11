using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]
    public class LinkedSeriesTitleFixture : CoreTest<FileNameBuilder>
    {
        private Series _magazine;
        private Series _linkedSeries;
        private Series _otherSeries;
        private Work _chapter;
        private WorkFile _workFile;
        private NamingConfig _namingConfig;
        private List<WorkLink> _links;

        [SetUp]
        public void Setup()
        {
            _magazine = new Series { Id = 1, Title = "Weekly Series Title Magazine", SeriesType = SeriesType.Magazine, Ordering = Order.Chronological, Added = new DateTime(2020, 1, 1) };
            _linkedSeries = new Series { Id = 2, Title = "Series Title", SeriesType = SeriesType.Manga, Added = new DateTime(2022, 1, 1) };
            _otherSeries = new Series { Id = 3, Title = "Other Series", SeriesType = SeriesType.Manga, Added = new DateTime(2021, 1, 1) };

            _chapter = new Work { Id = 823, SeriesId = 1, Kind = WorkKind.Chapter, Number = 823, VolumeNumber = 2016, ReleaseDate = "2016-03-14", ReleaseDateUtc = new DateTime(2016, 3, 14) };
            _workFile = new WorkFile { Quality = new QualityModel(Quality.ScanMQ), ReleaseGroup = "OcularrTest" };
            _links = new List<WorkLink> { new() { WorkId = 823, SeriesId = 1 }, new() { WorkId = 823, SeriesId = 2 } };

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameChapters = true;
            _namingConfig.ChronologicalChapterFormat = "{Series Title} - {Linked Series Title }Ch{chapter:000}";

            Mocker.GetMock<INamingConfigService>().Setup(c => c.GetConfig()).Returns(_namingConfig);

            Mocker.GetMock<IQualityDefinitionService>()
                  .Setup(v => v.Get(It.IsAny<Quality>()))
                  .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));

            Mocker.GetMock<ICustomFormatService>().Setup(v => v.All()).Returns(new List<CustomFormat>());

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorkLinks(It.IsAny<IEnumerable<int>>()))
                  .Returns<IEnumerable<int>>(ids => _links.Where(l => ids.Contains(l.WorkId)).ToList());

            Mocker.GetMock<ISeriesRepository>()
                  .Setup(s => s.FindByIds(It.IsAny<List<int>>()))
                  .Returns<List<int>>(ids => new[] { _magazine, _linkedSeries, _otherSeries }.Where(s => ids.Contains(s.Id)).ToList());
        }

        private string Name(Series series)
        {
            return Subject.BuildFileName(new List<Work> { _chapter }, series, _workFile);
        }

        [Test]
        public void should_name_a_magazine_chapter_by_the_series_it_belongs_to()
        {
            Name(_magazine).Should().Be("Weekly Series Title Magazine - Series Title Ch823");
        }

        [Test]
        public void should_be_empty_in_the_series_itself()
        {
            _linkedSeries.Ordering = Order.Chronological;
            _chapter.SeriesId = 2;

            Name(_linkedSeries).Should().Be("Series Title - Ch823");
        }

        [Test]
        public void should_be_empty_for_a_work_only_the_magazine_links()
        {
            _links.RemoveAll(l => l.SeriesId == 2);

            Name(_magazine).Should().Be("Weekly Series Title Magazine - Ch823");
        }

        [Test]
        public void should_use_the_series_added_first()
        {
            _links.Add(new WorkLink { WorkId = 823, SeriesId = 3 });

            Name(_magazine).Should().Be("Weekly Series Title Magazine - Other Series Ch823");
        }

        [Test]
        public void should_use_the_series_the_work_belongs_to()
        {
            _linkedSeries.ForeignSeriesId = Guid.NewGuid();
            _chapter.ForeignSeriesId = _linkedSeries.ForeignSeriesId;
            _links.Add(new WorkLink { WorkId = 823, SeriesId = 3 });

            Name(_magazine).Should().Be("Weekly Series Title Magazine - Series Title Ch823");
        }

        [Test]
        public void should_use_the_token_in_the_default_chronological_format()
        {
            _namingConfig.ChronologicalChapterFormat = NamingConfig.Default.ChronologicalChapterFormat;

            Name(_magazine).Should().Be("Weekly Series Title Magazine - 2016-03-14 - Series Title Vol2016 Ch823 Scan MQ");
        }

        [Test]
        public void should_not_look_up_links_for_a_series_that_is_not_a_magazine()
        {
            _linkedSeries.Ordering = Order.Chronological;
            _chapter.SeriesId = 2;

            Name(_linkedSeries);

            Mocker.GetMock<IWorkService>().Verify(v => v.GetWorkLinks(It.IsAny<IEnumerable<int>>()), Times.Never());
        }

        [Test]
        public void should_use_the_series_linking_the_file_work_not_its_children()
        {
            var issue = new Work { Id = 900, SeriesId = 1, Kind = WorkKind.Volume, Number = 11, VolumeNumber = 2016, ReleaseDate = "2016-03-14" };

            _links.Add(new WorkLink { WorkId = 900, SeriesId = 2 });
            _links.Add(new WorkLink { WorkId = 823, SeriesId = 3 });
            _links.RemoveAll(l => l.WorkId == 823 && l.SeriesId == 2);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(1))
                  .Returns(new SeriesWorks
                  {
                      Works = new List<Work> { issue, _chapter },
                      Bindings = new List<WorkBinding> { new WorkBinding { ParentWorkId = 900, ChildWorkId = 823 } }
                  });

            Subject.BuildFileName(new List<Work> { issue }, _magazine, _workFile).Should().Be("Weekly Series Title Magazine - Series Title Ch823");
        }

        [Test]
        public void should_skip_a_linked_series_that_was_just_deleted()
        {
            _links.Add(new WorkLink { WorkId = 823, SeriesId = 9 });

            Name(_magazine).Should().Be("Weekly Series Title Magazine - Series Title Ch823");
        }
    }
}
