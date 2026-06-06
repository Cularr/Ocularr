using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications.Search;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.DecisionEngineTests.Search
{
    [TestFixture]
    public class ChapterRequestedSpecificationFixture : CoreTest<ChapterRequestedSpecification>
    {
        private Series _series;
        private Work _volume1;
        private Work _volume2;
        private Work _omnibus;
        private Work _chapter1;
        private Work _chapter2;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1 };
            _volume1 = new Work { Id = 1, Kind = WorkKind.Volume, Number = 1 };
            _volume2 = new Work { Id = 2, Kind = WorkKind.Volume, Number = 2 };
            _omnibus = new Work { Id = 3, Kind = WorkKind.Volume, Number = 1 };
            _chapter1 = new Work { Id = 11, Kind = WorkKind.Chapter, Number = 1 };
            _chapter2 = new Work { Id = 12, Kind = WorkKind.Chapter, Number = 2 };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(_series.Id))
                  .Returns(new SeriesWorks
                  {
                      Works = new List<Work> { _volume1, _volume2, _omnibus, _chapter1, _chapter2 },
                      Bindings = new List<WorkBinding>
                      {
                          new WorkBinding { ParentWorkId = _volume1.Id, ChildWorkId = _chapter1.Id },
                          new WorkBinding { ParentWorkId = _volume2.Id, ChildWorkId = _chapter2.Id },
                          new WorkBinding { ParentWorkId = _omnibus.Id, ChildWorkId = _chapter1.Id },
                          new WorkBinding { ParentWorkId = _omnibus.Id, ChildWorkId = _chapter2.Id }
                      }
                  });
        }

        private ReleaseDecisionInformation Searching(params Work[] works)
        {
            return new ReleaseDecisionInformation(false, new VolumeSearchCriteria { Works = new List<Work>(works) });
        }

        private RemoteWork Release(params Work[] works)
        {
            return new RemoteWork { Series = _series, Works = new List<Work>(works), ParsedWorkInfo = new ParsedWorkInfo() };
        }

        [Test]
        public void should_accept_omnibus_covering_requested_volume()
        {
            Subject.IsSatisfiedBy(Release(_omnibus), Searching(_volume1, _chapter1)).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_volume_not_covering_requested_volume()
        {
            Subject.IsSatisfiedBy(Release(_volume2), Searching(_volume1, _chapter1)).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_name_unrequested_volume_in_rejection()
        {
            Subject.IsSatisfiedBy(Release(_volume2), Searching(_volume1, _chapter1)).Message.Should().Be("Volume 2 wasn't requested");
        }

        [Test]
        public void should_name_unrequested_chapter_range_in_rejection()
        {
            var chapter3 = new Work { Id = 13, Kind = WorkKind.Chapter, Number = 3 };

            Subject.IsSatisfiedBy(Release(_chapter2, chapter3), Searching(_volume1)).Message.Should().Be("Chapters 2-3 weren't requested");
        }
    }
}
