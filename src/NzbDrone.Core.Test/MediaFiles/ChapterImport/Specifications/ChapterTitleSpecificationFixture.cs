using System;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.MediaFiles.ChapterImport.Specifications;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Specifications
{
    [TestFixture]
    public class ChapterTitleSpecificationFixture : CoreTest<ChapterTitleSpecification>
    {
        private Series _series;
        private LocalWork _localWork;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                                     .With(s => s.Ordering = Order.Hierarchical)
                                     .With(s => s.Path = @"C:\Test\Series\30 Series Title".AsOsAgnostic())
                                     .Build();

            var chapters = Builder<Work>.CreateListOfSize(1)
                                        .All()
                                        .With(e => e.VolumeNumber = 1)
                                        .With(e => e.ReleaseDateUtc = DateTime.UtcNow)
                                        .Build()
                                        .ToList();

            _localWork = new LocalWork
            {
                Path = @"C:\Test\Unsorted\30 Series Title\30.series.title.v01c01.pdf".AsOsAgnostic(),
                Works = chapters,
                Series = _series
            };

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.RequiresChapterTitle(_series, chapters))
                  .Returns(true);
        }

        [Test]
        public void should_reject_when_title_is_null()
        {
            _localWork.Works.First().Title = null;

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_reject_when_title_is_TBA()
        {
            _localWork.Works.First().Title = "TBA";

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_accept_when_file_is_in_series_folder()
        {
            _localWork.ExistingFile = true;
            _localWork.Works.First().Title = "TBA";

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_when_did_not_air_recently_but_title_is_TBA()
        {
            _localWork.Works.First().ReleaseDateUtc = DateTime.UtcNow.AddDays(-7);
            _localWork.Works.First().Title = "TBA";

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_when_chapter_title_is_not_required()
        {
            _localWork.Works.First().Title = "TBA";

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.RequiresChapterTitle(_series, _localWork.Works))
                  .Returns(false);

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_when_chapter_title_is_never_required()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.ChapterTitleRequired)
                  .Returns(ChapterTitleRequiredType.Never);

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_if_chapter_title_is_required_for_bulk_volume_releases_and_not_bulk_volume()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.ChapterTitleRequired)
                  .Returns(ChapterTitleRequiredType.BulkVolumeReleases);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksByVolume(It.IsAny<int>(), It.IsAny<int>()))
                  .Returns(Builder<Work>.CreateListOfSize(5).BuildList());

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_if_chapter_title_is_required_for_bulk_volume_releases()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.ChapterTitleRequired)
                  .Returns(ChapterTitleRequiredType.BulkVolumeReleases);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksByVolume(It.IsAny<int>(), It.IsAny<int>()))
                  .Returns(Builder<Work>.CreateListOfSize(5)
                                        .All()
                                        .With(e => e.ReleaseDateUtc == _localWork.Works.First().ReleaseDateUtc)
                                        .BuildList());

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_not_treat_partial_release_dates_as_same_day_release()
        {
            var endOfYear = new DateTime(DateTime.UtcNow.Year, 12, 31, 0, 0, 0, DateTimeKind.Utc);

            _localWork.Works.First().Title = "TBA";
            _localWork.Works.First().ReleaseDate = endOfYear.ToString("yyyy");
            _localWork.Works.First().ReleaseDateUtc = endOfYear;

            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.ChapterTitleRequired)
                  .Returns(ChapterTitleRequiredType.BulkVolumeReleases);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksByVolume(It.IsAny<int>(), It.IsAny<int>()))
                  .Returns(Builder<Work>.CreateListOfSize(2)
                                        .All()
                                        .With(e => e.ReleaseDate = endOfYear.ToString("yyyy"))
                                        .With(e => e.ReleaseDateUtc = endOfYear)
                                        .BuildList());

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_not_count_partial_release_dates_toward_bulk_release()
        {
            var endOfYear = new DateTime(DateTime.UtcNow.Year, 12, 31, 0, 0, 0, DateTimeKind.Utc);
            var chapter = _localWork.Works.First();

            chapter.Title = "TBA";
            chapter.ReleaseDate = endOfYear.ToString("yyyy-MM-dd");
            chapter.ReleaseDateUtc = endOfYear;

            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.ChapterTitleRequired)
                  .Returns(ChapterTitleRequiredType.BulkVolumeReleases);

            var volume = Builder<Work>.CreateListOfSize(3)
                                      .All()
                                      .With(e => e.ReleaseDate = endOfYear.ToString("yyyy"))
                                      .With(e => e.ReleaseDateUtc = endOfYear)
                                      .BuildList();
            volume.Add(chapter);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksByVolume(It.IsAny<int>(), It.IsAny<int>()))
                  .Returns(volume);

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_not_treat_exact_and_partial_release_dates_as_same_day()
        {
            var endOfYear = new DateTime(DateTime.UtcNow.Year, 12, 31, 0, 0, 0, DateTimeKind.Utc);
            var first = _localWork.Works.First();

            first.Title = "TBA";
            first.ReleaseDate = endOfYear.ToString("yyyy-MM-dd");
            first.ReleaseDateUtc = endOfYear;

            _localWork.Works.Add(new Work { VolumeNumber = 1, Title = "TBA", ReleaseDate = endOfYear.ToString("yyyy"), ReleaseDateUtc = endOfYear });

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.RequiresChapterTitle(_series, _localWork.Works))
                  .Returns(true);

            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.ChapterTitleRequired)
                  .Returns(ChapterTitleRequiredType.BulkVolumeReleases);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksByVolume(It.IsAny<int>(), It.IsAny<int>()))
                  .Returns(_localWork.Works);

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_reject_if_chapter_title_is_required_for_bulk_volume_releases_and_it_is_missing()
        {
            _localWork.Works.First().Title = "TBA";

            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.ChapterTitleRequired)
                  .Returns(ChapterTitleRequiredType.BulkVolumeReleases);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksByVolume(It.IsAny<int>(), It.IsAny<int>()))
                  .Returns(Builder<Work>.CreateListOfSize(5)
                                        .All()
                                        .With(e => e.ReleaseDateUtc = _localWork.Works.First().ReleaseDateUtc)
                                        .BuildList());

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_reject_if_chapter_title_is_required_for_bulk_volume_releases_and_some_chapters_do_not_have_release_date()
        {
            _localWork.Works.First().Title = "TBA";

            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.ChapterTitleRequired)
                  .Returns(ChapterTitleRequiredType.BulkVolumeReleases);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetWorksByVolume(It.IsAny<int>(), It.IsAny<int>()))
                  .Returns(Builder<Work>.CreateListOfSize(5)
                                        .All()
                                        .With(e => e.Title = "TBA")
                                        .With(e => e.ReleaseDateUtc = null)
                                        .TheFirst(1)
                                        .With(e => e.ReleaseDateUtc = _localWork.Works.First().ReleaseDateUtc)
                                        .BuildList());

            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeFalse();
        }
    }
}
