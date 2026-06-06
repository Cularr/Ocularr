using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Releases;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class FullVolumeSpecificationFixture : CoreTest<FullVolumeSpecification>
    {
        private RemoteWork _remoteWork;

        [SetUp]
        public void Setup()
        {
            GivenOwnFileCoverage();

            Mocker.GetMock<IReleaseProfileService>()
                  .Setup(s => s.EnabledForTags(It.IsAny<HashSet<int>>(), It.IsAny<int>()))
                  .Returns(new List<ReleaseProfile>());

            var show = Builder<Series>.CreateNew().With(s => s.Id = 1234).Build();
            _remoteWork = new RemoteWork
            {
                ParsedWorkInfo = new ParsedWorkInfo
                {
                    FullVolume = true
                },
                Works = Builder<Work>.CreateListOfSize(3)
                                     .All()
                                     .With(e => e.ReleaseDateUtc = DateTime.UtcNow.AddDays(-8))
                                     .With(e => e.FileState = WorkFileState.Missing)
                                     .With(s => s.SeriesId = show.Id)
                                     .BuildList(),
                Series = show,
                Release = new ReleaseInfo
                {
                    Title = "Series.Title.V01.720p.Hybrid.Drake"
                }
            };
        }

        [Test]
        public void should_return_true_if_is_not_a_full_volume()
        {
            _remoteWork.ParsedWorkInfo.FullVolume = false;
            _remoteWork.Works.Last().ReleaseDateUtc = DateTime.UtcNow.AddDays(+2);
            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_all_chapters_are_released()
        {
            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_all_chapters_will_are_released_in_the_next_24_hours()
        {
            _remoteWork.Works.Last().ReleaseDateUtc = DateTime.UtcNow.AddHours(23);

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_one_chapter_has_not_been_released()
        {
            _remoteWork.Works.Last().ReleaseDateUtc = DateTime.UtcNow.AddDays(+2);
            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_an_chapter_does_not_have_an_release_date()
        {
            _remoteWork.Works.Last().ReleaseDateUtc = null;
            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_one_chapter_has_not_released_and_release_profile_allows_it()
        {
            Mocker.GetMock<IReleaseProfileService>()
                  .Setup(s => s.EnabledForTags(It.IsAny<HashSet<int>>(), It.IsAny<int>()))
                  .Returns(new List<ReleaseProfile>
                  {
                      new()
                      {
                          AllowVolumePackWithoutAllChaptersReleased = true
                      }
                  });

            _remoteWork.Works.Last().ReleaseDateUtc = DateTime.UtcNow.AddDays(+2);
            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_one_release_profile_does_not_allow_it()
        {
            Mocker.GetMock<IReleaseProfileService>()
                  .Setup(s => s.EnabledForTags(It.IsAny<HashSet<int>>(), It.IsAny<int>()))
                  .Returns(new List<ReleaseProfile>
                  {
                      new()
                      {
                          AllowVolumePackWithoutAllChaptersReleased = true
                      },
                      new()
                      {
                          AllowVolumePackWithoutAllChaptersReleased = false
                      }
                  });

            _remoteWork.Works.Last().ReleaseDateUtc = DateTime.UtcNow.AddDays(+2);
            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_a_chapter_bound_to_the_volume_has_not_been_released()
        {
            var volume = new Work { Id = 1, Kind = WorkKind.Volume, ReleaseDateUtc = DateTime.UtcNow.AddDays(-8) };
            var released = new Work { Id = 2, Kind = WorkKind.Chapter, ReleaseDateUtc = DateTime.UtcNow.AddDays(-8) };
            var upcoming = new Work { Id = 3, Kind = WorkKind.Chapter, ReleaseDateUtc = DateTime.UtcNow.AddDays(2) };

            var seriesWorks = new SeriesWorks
            {
                Works = new List<Work> { volume, released, upcoming },
                Bindings = new List<WorkBinding>
                {
                    new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = released.Id },
                    new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = upcoming.Id }
                }
            };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetCoverage(It.IsAny<List<Work>>()))
                  .Returns<List<Work>>(works => WorkCoverage.Build(works, seriesWorks, f => new List<Work>()));

            _remoteWork.Works = new List<Work> { volume };

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeFalse();
        }
    }
}
