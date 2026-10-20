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
    public class ReleaseDateSpecificationFixture : CoreTest<ReleaseDateSpecification>
    {
        private RemoteWork _remoteWork;

        [SetUp]
        public void Setup()
        {
            _remoteWork = new RemoteWork
                           {
                               Series = new Series
                                        {
                                            Tags = new HashSet<int>()
                                        },
                               Works = Builder<Work>.CreateListOfSize(1)
                                   .All()
                                   .With(e => e.ReleaseDateUtc = DateTime.UtcNow)
                                   .Build()
                                   .ToList(),
                               Release = new ReleaseInfo
                               {
                                   PublishDate = DateTime.UtcNow.AddDays(-1)
                               }
                           };
        }

        private void GivenSettings(bool releaseDateRestriction, int gracePeriod)
        {
            Mocker.GetMock<IReleaseProfileService>()
                .Setup(s => s.EnabledForTags(It.IsAny<HashSet<int>>(), It.IsAny<int>()))
                .Returns(new List<ReleaseProfile>
                {
                    new()
                    {
                        ReleaseDateRestriction = releaseDateRestriction,
                        ReleaseDateGracePeriod = gracePeriod
                    }
                });
        }

        [Test]
        public void should_be_true_if_profile_does_not_enforce_release_date_restriction()
        {
            GivenSettings(false, 0);

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_true_if_release_date_is_after_release_date()
        {
            _remoteWork.Works.First().ReleaseDateUtc = DateTime.UtcNow;
            _remoteWork.Release.PublishDate = DateTime.UtcNow.AddDays(1);

            GivenSettings(true, 0);

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_true_if_release_date_with_grace_period_is_after_release_date()
        {
            _remoteWork.Works.First().ReleaseDateUtc = DateTime.UtcNow;
            _remoteWork.Release.PublishDate = DateTime.UtcNow.AddDays(1);

            GivenSettings(true, -2);

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_true_if_release_date_is_the_same_as_release_date()
        {
            var releaseDate = DateTime.UtcNow;
            _remoteWork.Works.First().ReleaseDateUtc = releaseDate;
            _remoteWork.Release.PublishDate = releaseDate;

            GivenSettings(true, 0);

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_true_if_release_date_is_null()
        {
            _remoteWork.Works.First().ReleaseDateUtc = null;

            GivenSettings(true, -2);

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_false_if_any_chapter_is_before_release_date()
        {
            _remoteWork.Works = Builder<Work>.CreateListOfSize(2)
                                             .All()
                                             .With(e => e.ReleaseDateUtc = DateTime.UtcNow)
                                             .Build()
                                             .ToList();

            _remoteWork.Works[0].ReleaseDateUtc = null;
            _remoteWork.Works[1].ReleaseDateUtc = DateTime.UtcNow;
            _remoteWork.Release.PublishDate = DateTime.UtcNow.AddDays(-1);

            GivenSettings(true, 0);

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_false_if_release_date_is_before_release_date()
        {
            _remoteWork.Works.First().ReleaseDateUtc = DateTime.UtcNow;
            _remoteWork.Release.PublishDate = DateTime.UtcNow.AddDays(-1);

            GivenSettings(true, 0);

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_true_if_release_date_is_within_grace_period()
        {
            _remoteWork.Works.First().ReleaseDateUtc = DateTime.UtcNow;
            _remoteWork.Release.PublishDate = DateTime.UtcNow.AddHours(-1);

            GivenSettings(true, -2);

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_false_if_release_date_with_grace_period_is_before_release_date()
        {
            _remoteWork.Works.First().ReleaseDateUtc = DateTime.UtcNow;
            _remoteWork.Release.PublishDate = DateTime.UtcNow.AddHours(-3);

            GivenSettings(true, -2);

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_false_if_release_date_is_after_release_date_and_grace_period_is_positive()
        {
            _remoteWork.Works.First().ReleaseDateUtc = DateTime.UtcNow;
            _remoteWork.Release.PublishDate = DateTime.UtcNow.AddHours(1);

            GivenSettings(true, 2);

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_false_if_release_date_with_highest_grace_period_is_before_release_date()
        {
            _remoteWork.Works.First().ReleaseDateUtc = DateTime.UtcNow;
            _remoteWork.Release.PublishDate = DateTime.UtcNow.AddDays(-1);

            Mocker.GetMock<IReleaseProfileService>()
                .Setup(s => s.EnabledForTags(It.IsAny<HashSet<int>>(), It.IsAny<int>()))
                .Returns(new List<ReleaseProfile>
                {
                    new()
                    {
                        ReleaseDateRestriction = true,
                        ReleaseDateGracePeriod = 0
                    },
                    new()
                    {
                        ReleaseDateRestriction = true,
                        ReleaseDateGracePeriod = -5
                    }
                });

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_false_if_one_release_profile_does_not_allow_grabbing_before_release_date()
        {
            _remoteWork.Works.First().ReleaseDateUtc = DateTime.UtcNow;
            _remoteWork.Release.PublishDate = DateTime.UtcNow.AddDays(-1);

            Mocker.GetMock<IReleaseProfileService>()
                .Setup(s => s.EnabledForTags(It.IsAny<HashSet<int>>(), It.IsAny<int>()))
                .Returns(new List<ReleaseProfile>
                {
                    new()
                    {
                        ReleaseDateRestriction = true,
                        ReleaseDateGracePeriod = 0
                    },
                    new()
                    {
                        ReleaseDateRestriction = false,
                        ReleaseDateGracePeriod = 0
                    }
                });

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeFalse();
        }

        [TestCase(2025, 6, 15, false)]
        [TestCase(2026, 1, 1, true)]
        public void should_only_allow_year_dated_work_after_the_year_has_passed(int year, int month, int day, bool expected)
        {
            _remoteWork.Works.First().ReleaseDate = "2025";
            _remoteWork.Works.First().ReleaseDateUtc = new DateTime(2025, 12, 31, 0, 0, 0, DateTimeKind.Utc);
            _remoteWork.Release.PublishDate = new DateTime(year, month, day, 0, 0, 0, DateTimeKind.Utc);

            GivenSettings(true, 0);

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().Be(expected);
        }
    }
}
