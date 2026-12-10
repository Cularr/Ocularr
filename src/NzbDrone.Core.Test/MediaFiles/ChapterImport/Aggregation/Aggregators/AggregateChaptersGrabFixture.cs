using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Download;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.ChapterImport.Aggregation.Aggregators;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Aggregation.Aggregators
{
    [TestFixture]
    public class AggregateChaptersGrabFixture : CoreTest<AggregateChapters>
    {
        private Series _series;
        private SeriesWorks _seriesWorks;
        private Work _japanese;
        private Work _english;
        private DownloadClientItem _item;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew().Build();
            _japanese = new Work { Id = 1, Kind = WorkKind.Volume, Number = 8 };
            _english = new Work { Id = 2, Kind = WorkKind.Volume, Number = 8 };
            _seriesWorks = new SeriesWorks();
            _seriesWorks.Works.AddRange(new[] { _japanese, _english });
            _seriesWorks.Collections.Add(new WorkCollection { Id = 1, Kind = WorkKind.Volume, Language = "ja", Monitored = true });
            _seriesWorks.Collections.Add(new WorkCollection { Id = 2, Kind = WorkKind.Volume, Language = "en" });
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = 1, WorkId = _japanese.Id });
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = 2, WorkId = _english.Id });
            _item = new DownloadClientItem { DownloadId = "download", Title = "Series Title" };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetWorks(It.IsAny<ParsedWorkInfo>(), _series, _seriesWorks))
                  .Returns(new List<Work> { _japanese });

            Mocker.GetMock<IDownloadTitleParser>()
                  .Setup(s => s.PreferGrabbedWorks(It.IsAny<DownloadClientItem>(), It.IsAny<Series>(), It.IsAny<SeriesWorks>(), It.IsAny<List<Work>>()))
                  .Returns<DownloadClientItem, Series, SeriesWorks, List<Work>>((_, _, _, works) => works);
        }

        private LocalWork GivenLocalWork()
        {
            return new LocalWork
            {
                FileChapterInfo = Parser.Parser.ParseTitle("Series.Title.V08"),
                Path = @"C:\Test\Unsorted Comic\Series.Title.V08.cbz".AsOsAgnostic(),
                Series = _series,
                SeriesWorks = _seriesWorks
            };
        }

        [Test]
        public void should_keep_grabbed_edition_of_volume()
        {
            Mocker.GetMock<IDownloadTitleParser>()
                  .Setup(s => s.PreferGrabbedWorks(_item, _series, _seriesWorks, It.Is<List<Work>>(w => w.Single() == _japanese)))
                  .Returns(new List<Work> { _english });

            Subject.Aggregate(GivenLocalWork(), _item).Works.Should().Equal(_english);
        }

        [Test]
        public void should_hand_grabbed_language_to_work_mapping_when_download_title_has_no_info()
        {
            Mocker.GetMock<IDownloadTitleParser>()
                  .Setup(s => s.GetGrabbedLanguage(_item))
                  .Returns(Language.English);

            Subject.Aggregate(GivenLocalWork(), _item);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetWorks(It.Is<ParsedWorkInfo>(i => i.FallbackLanguage == Language.English), _series, _seriesWorks), Times.Once());
        }

        [Test]
        public void should_hand_grabbed_language_to_edition_check_when_download_title_has_no_info()
        {
            Mocker.GetMock<IDownloadTitleParser>()
                  .Setup(s => s.GetGrabbedLanguage(_item))
                  .Returns(Language.English);

            Subject.Aggregate(GivenLocalWork(), _item).ToEditionInfo().FallbackLanguage.Should().Be(Language.English);
        }
    }
}
