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

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class FullVolumeSpecificationFixture : CoreTest<FullVolumeSpecification>
    {
        private RemoteChapter _remoteChapter;

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IReleaseProfileService>()
                  .Setup(s => s.EnabledForTags(It.IsAny<HashSet<int>>(), It.IsAny<int>()))
                  .Returns(new List<ReleaseProfile>());

            var show = Builder<Series>.CreateNew().With(s => s.Id = 1234).Build();
            _remoteChapter = new RemoteChapter
            {
                ParsedChapterInfo = new ParsedChapterInfo
                {
                    FullVolume = true
                },
                Chapters = Builder<Chapter>.CreateListOfSize(3)
                                           .All()
                                           .With(e => e.ReleaseDateUtc = DateTime.UtcNow.AddDays(-8))
                                           .With(s => s.SeriesId = show.Id)
                                           .BuildList(),
                Series = show,
                Release = new ReleaseInfo
                {
                    Title = "Series.Title.S01.720p.BluRay.X264-RlsGrp"
                }
            };
        }

        [Test]
        public void should_return_true_if_is_not_a_full_volume()
        {
            _remoteChapter.ParsedChapterInfo.FullVolume = false;
            _remoteChapter.Chapters.Last().ReleaseDateUtc = DateTime.UtcNow.AddDays(+2);
            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_all_chapters_have_released()
        {
            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_all_chapters_will_have_released_in_the_next_24_hours()
        {
            _remoteChapter.Chapters.Last().ReleaseDateUtc = DateTime.UtcNow.AddHours(23);

            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_one_chapter_has_not_released()
        {
            _remoteChapter.Chapters.Last().ReleaseDateUtc = DateTime.UtcNow.AddDays(+2);
            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_an_chapter_does_not_have_an_release_date()
        {
            _remoteChapter.Chapters.Last().ReleaseDateUtc = null;
            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeFalse();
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

            _remoteChapter.Chapters.Last().ReleaseDateUtc = DateTime.UtcNow.AddDays(+2);
            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeTrue();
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

            _remoteChapter.Chapters.Last().ReleaseDateUtc = DateTime.UtcNow.AddDays(+2);
            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeFalse();
        }
    }
}
