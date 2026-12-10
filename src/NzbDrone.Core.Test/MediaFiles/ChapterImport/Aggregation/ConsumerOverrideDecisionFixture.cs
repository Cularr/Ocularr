using System;
using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NLog;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.MediaFiles.ChapterImport.Specifications;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Aggregation
{
    [TestFixture]
    public class ConsumerOverrideDecisionFixture : CoreTest
    {
        private Series _series;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew().Build();
        }

        private LocalWork GivenLocalWork(string name, int? volume = null, string number = null, EvidenceOverrides overrides = EvidenceOverrides.None)
        {
            var path = $@"C:\Downloads\Release\{name}".AsOsAgnostic();

            return new LocalWork
            {
                Path = path,
                Series = _series,
                FileChapterInfo = Parser.Parser.ParsePath(path),
                Evidence = new LocalWorkEvidence { Path = path, Volume = volume, Number = number, Overrides = overrides }
            };
        }

        [Test]
        public void should_take_volume_of_consumer_for_untagged_file()
        {
            var localWork = GivenLocalWork("scan_xyz.cbz", 10, overrides: EvidenceOverrides.Volume);

            new AggregateComicInfo().Aggregate(localWork, null);

            localWork.FileChapterInfo.VolumeNumbers.Should().Equal(10);
        }

        [Test]
        public void should_let_consumer_volume_win_over_file_name()
        {
            var localWork = GivenLocalWork("Series Title v03.cbz", 12, overrides: EvidenceOverrides.Volume);
            localWork.MediaInfo = new ComicMediaInfoModel { Volume = 3 };

            new AggregateComicInfo().Aggregate(localWork, null);

            localWork.FileChapterInfo.VolumeNumbers.Should().Equal(12);
        }

        [Test]
        public void should_let_consumer_number_win_over_file_name()
        {
            var localWork = GivenLocalWork("Series Title c005.cbz", number: "7", overrides: EvidenceOverrides.Number);

            new AggregateComicInfo().Aggregate(localWork, null);

            localWork.FileChapterInfo.ChapterNumbers.Should().Equal(7m);
            localWork.FileChapterInfo.AbsoluteChapterNumbers.Should().BeEmpty();
        }

        [Test]
        public void should_keep_file_name_when_consumer_overrides_nothing()
        {
            var localWork = GivenLocalWork("Series Title v03.cbz", 12);

            new AggregateComicInfo().Aggregate(localWork, null);

            localWork.FileChapterInfo.VolumeNumbers.Should().Equal(3);
        }

        [Test]
        public void should_map_works_from_file_info_with_consumer_override_over_folder_info()
        {
            var localWork = GivenLocalWork("Series Title v03.cbz", 12, overrides: EvidenceOverrides.Volume);
            localWork.FolderChapterInfo = new ParsedWorkInfo { SeriesTitle = "Series Title", ChapterNumbers = [5], AbsoluteChapterNumbers = [] };
            new AggregateComicInfo().Aggregate(localWork, null);

            Mocker.GetMock<IParsingService>().Setup(s => s.GetWorks(It.IsAny<ParsedWorkInfo>(), _series, null)).Returns(new List<Work>());
            new AggregateChapters(Mocker.GetMock<IParsingService>().Object, Mocker.GetMock<IEvidenceReader>().Object, Mocker.GetMock<IDownloadTitleParser>().Object).Aggregate(localWork, null);

            Mocker.GetMock<IParsingService>().Verify(s => s.GetWorks(localWork.FileChapterInfo, _series, null), Times.Once());
        }

        [Test]
        public void should_not_fail_to_parse_file_with_consumer_override()
        {
            var localWork = GivenLocalWork("scan_xyz.cbz", 10, overrides: EvidenceOverrides.Volume);
            localWork.FileChapterInfo = null;
            Mocker.GetMock<IDiskProvider>().Setup(s => s.FileExists(It.IsAny<string>())).Returns(true);
            var service = new AggregationService(new List<IAggregateLocalWork>(), Mocker.GetMock<IDiskProvider>().Object, Mocker.GetMock<IComicFileInfoReader>().Object, Mocker.GetMock<NzbDrone.Core.Configuration.IConfigService>().Object, Mocker.Resolve<Logger>());

            Action augment = () => service.Augment(localWork, null);

            augment.Should().NotThrow();
        }

        [Test]
        public void should_accept_comic_info_number_superseded_by_consumer()
        {
            var localWork = GivenLocalWork("Series Title c012.cbz", number: "12", overrides: EvidenceOverrides.Number);
            localWork.MediaInfo = new ComicMediaInfoModel { Number = "7" };

            new MatchesComicInfoSpecification(Mocker.Resolve<Logger>()).IsSatisfiedBy(localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_treat_consumer_volume_without_chapters_as_full_volume()
        {
            var localWork = GivenLocalWork("scan_xyz.cbz", 10, overrides: EvidenceOverrides.Volume);

            new AggregateComicInfo().Aggregate(localWork, null);

            localWork.FileChapterInfo.FullVolume.Should().BeTrue();
        }

        [Test]
        public void should_replace_issue_label_of_file_name_with_consumer_number()
        {
            var localWork = GivenLocalWork("Series Title 027.cbz", number: "28", overrides: EvidenceOverrides.Number);
            localWork.FileChapterInfo = new ParsedWorkInfo { SeriesTitle = "Series Title", IssueLabel = "27AU", AbsoluteChapterNumbers = [27], ChapterNumbers = [] };

            new AggregateComicInfo().Aggregate(localWork, null);

            localWork.FileChapterInfo.IssueLabel.Should().BeNull();
            localWork.FileChapterInfo.ChapterNumbers.Should().Equal(28m);
        }

        [Test]
        public void should_take_issue_label_of_consumer()
        {
            var localWork = GivenLocalWork("Series Title 027.cbz", number: "27AU", overrides: EvidenceOverrides.Number);

            new AggregateComicInfo().Aggregate(localWork, null);

            localWork.FileChapterInfo.IssueLabel.Should().Be("27AU");
            localWork.FileChapterInfo.AbsoluteChapterNumbers.Should().BeEmpty();
        }

        [Test]
        public void should_drop_chapter_of_file_name_when_consumer_clears_number()
        {
            var localWork = GivenLocalWork("Series Title c005.cbz", 7, overrides: EvidenceOverrides.Volume | EvidenceOverrides.Number);

            new AggregateComicInfo().Aggregate(localWork, null);

            localWork.FileChapterInfo.ChapterNumbers.Should().BeEmpty();
            localWork.FileChapterInfo.VolumeNumbers.Should().Equal(7);
            localWork.FileChapterInfo.FullVolume.Should().BeTrue();
        }

        [Test]
        public void should_drop_volume_of_file_name_when_consumer_clears_volume()
        {
            var localWork = GivenLocalWork("Series Title v03 c005.cbz", overrides: EvidenceOverrides.Volume);

            new AggregateComicInfo().Aggregate(localWork, null);

            localWork.FileChapterInfo.VolumeNumbers.Should().BeEmpty();
            localWork.FileChapterInfo.FullVolume.Should().BeFalse();
        }

        [Test]
        public void should_keep_issue_label_of_consumer_for_unparsed_file()
        {
            var localWork = GivenLocalWork("scan_xyz.cbz", number: "Alpha", overrides: EvidenceOverrides.Number);
            localWork.FileChapterInfo = null;

            new AggregateComicInfo().Aggregate(localWork, null);

            localWork.FileChapterInfo.IssueLabel.Should().Be("Alpha");
        }

        [Test]
        public void should_drop_release_date_of_file_name_when_consumer_sets_number()
        {
            var localWork = GivenLocalWork("Series Title 2024-08-05.cbz", number: "12", overrides: EvidenceOverrides.Number);
            localWork.FileChapterInfo = new ParsedWorkInfo { SeriesTitle = "Series Title", ReleaseDate = "2024-08-05", ChapterNumbers = [], AbsoluteChapterNumbers = [] };

            new AggregateComicInfo().Aggregate(localWork, null);

            localWork.FileChapterInfo.IsChronological.Should().BeFalse();
            localWork.FileChapterInfo.ChapterNumbers.Should().Equal(12m);
        }

        [Test]
        public void should_not_add_tag_number_to_volume_set_by_consumer()
        {
            var localWork = GivenLocalWork("scan_xyz.cbz", 12, "12", EvidenceOverrides.Volume);
            localWork.FileChapterInfo = null;
            localWork.MediaInfo = new ComicMediaInfoModel { Number = "12" };

            new AggregateComicInfo().Aggregate(localWork, null);

            localWork.FileChapterInfo.ChapterNumbers.Should().BeNullOrEmpty();
            localWork.FileChapterInfo.FullVolume.Should().BeTrue();
        }

        [Test]
        public void should_not_add_tag_number_cleared_by_consumer()
        {
            var localWork = GivenLocalWork("scan_xyz.cbz", overrides: EvidenceOverrides.Number);
            localWork.FileChapterInfo = new ParsedWorkInfo { VolumeNumbers = [], ChapterNumbers = [], AbsoluteChapterNumbers = [] };
            localWork.MediaInfo = new ComicMediaInfoModel { Number = "12" };

            new AggregateComicInfo().Aggregate(localWork, null);

            localWork.FileChapterInfo.ChapterNumbers.Should().BeEmpty();
        }

        [Test]
        public void should_accept_folder_numbers_superseded_by_consumer()
        {
            var localWork = GivenLocalWork("Series Title c005.cbz", number: "7", overrides: EvidenceOverrides.Number);
            localWork.FolderChapterInfo = new ParsedWorkInfo { SeriesTitle = "Series Title", ChapterNumbers = [5], AbsoluteChapterNumbers = [] };
            new AggregateComicInfo().Aggregate(localWork, null);

            Mocker.Resolve<MatchesFolderSpecification>().IsSatisfiedBy(localWork, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_take_release_type_of_consumer_numbers()
        {
            var localWork = GivenLocalWork("Series Title c005.cbz", 7, overrides: EvidenceOverrides.Volume | EvidenceOverrides.Number);
            localWork.ReleaseType = ReleaseType.SingleChapter;

            new AggregateComicInfo().Aggregate(localWork, null);

            localWork.ReleaseType.Should().Be(ReleaseType.VolumePack);
        }

        [Test]
        public void should_drop_release_date_of_file_name_when_consumer_sets_volume()
        {
            var localWork = GivenLocalWork("Series Title 2024-08-05.cbz", 3, overrides: EvidenceOverrides.Volume);
            localWork.FileChapterInfo = new ParsedWorkInfo { SeriesTitle = "Series Title", ReleaseDate = "2024-08-05", ChapterNumbers = [], AbsoluteChapterNumbers = [] };

            new AggregateComicInfo().Aggregate(localWork, null);

            localWork.FileChapterInfo.IsChronological.Should().BeFalse();
            localWork.FileChapterInfo.FullVolume.Should().BeTrue();
        }

        [Test]
        public void should_drop_pack_chapters_of_file_name_when_consumer_sets_number()
        {
            var localWork = GivenLocalWork("Series Title v01.cbz", 1, overrides: EvidenceOverrides.Number);
            localWork.FileChapterInfo = new ParsedWorkInfo { SeriesTitle = "Series Title", VolumeNumbers = [1], FullVolume = true, PackChapterNumbers = [10, 11], ChapterNumbers = [], AbsoluteChapterNumbers = [] };

            new AggregateComicInfo().Aggregate(localWork, null);

            localWork.FileChapterInfo.PackChapterNumbers.Should().BeEmpty();
        }

        [Test]
        public void should_treat_consumer_volume_zero_as_full_volume()
        {
            var localWork = GivenLocalWork("scan_xyz.cbz", 0, overrides: EvidenceOverrides.Volume);

            new AggregateComicInfo().Aggregate(localWork, null);

            localWork.FileChapterInfo.VolumeNumbers.Should().Equal(0);
            localWork.FileChapterInfo.FullVolume.Should().BeTrue();
        }

        [Test]
        public void should_treat_tag_volume_as_full_volume_after_consumer_cleared_number()
        {
            var localWork = GivenLocalWork("Series Title 003.cbz", overrides: EvidenceOverrides.Number);
            localWork.MediaInfo = new ComicMediaInfoModel { Volume = 3, Number = "3" };

            new AggregateComicInfo().Aggregate(localWork, null);

            localWork.FileChapterInfo.VolumeNumbers.Should().Equal(3);
            localWork.FileChapterInfo.FullVolume.Should().BeTrue();
        }
    }
}
