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
    public class ReleaseDateSpecificationFixture : CoreTest<ReleaseDateSpecification>
    {
        private RemoteChapter _remoteChapter;

        [SetUp]
        public void Setup()
        {
            _remoteChapter = new RemoteChapter
                           {
                               Series = new Series
                                        {
                                            Tags = new HashSet<int>()
                                        },
                               Chapters = Builder<Chapter>.CreateListOfSize(1)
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

            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_true_if_release_date_is_after_release_date()
        {
            _remoteChapter.Chapters.First().ReleaseDateUtc = DateTime.UtcNow;
            _remoteChapter.Release.PublishDate = DateTime.UtcNow.AddDays(1);

            GivenSettings(true, 0);

            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_true_if_release_date_with_grace_period_is_after_release_date()
        {
            _remoteChapter.Chapters.First().ReleaseDateUtc = DateTime.UtcNow;
            _remoteChapter.Release.PublishDate = DateTime.UtcNow.AddDays(1);

            GivenSettings(true, -2);

            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_true_if_release_date_is_the_same_as_release_date()
        {
            var releaseDate = DateTime.UtcNow;
            _remoteChapter.Chapters.First().ReleaseDateUtc = releaseDate;
            _remoteChapter.Release.PublishDate = releaseDate;

            GivenSettings(true, 0);

            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_true_if_release_date_is_null()
        {
            _remoteChapter.Chapters.First().ReleaseDateUtc = null;

            GivenSettings(true, -2);

            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_false_if_any_chapter_is_before_release_date()
        {
            _remoteChapter.Chapters = Builder<Chapter>.CreateListOfSize(2)
                                           .All()
                                           .With(e => e.ReleaseDateUtc = DateTime.UtcNow)
                                           .Build()
                                           .ToList();

            _remoteChapter.Chapters[0].ReleaseDateUtc = null;
            _remoteChapter.Chapters[1].ReleaseDateUtc = DateTime.UtcNow;
            _remoteChapter.Release.PublishDate = DateTime.UtcNow.AddDays(-1);

            GivenSettings(true, 0);

            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_false_if_release_date_is_before_release_date()
        {
            _remoteChapter.Chapters.First().ReleaseDateUtc = DateTime.UtcNow;
            _remoteChapter.Release.PublishDate = DateTime.UtcNow.AddDays(-1);

            GivenSettings(true, 0);

            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_false_if_release_date_with_grace_period_is_before_release_date()
        {
            _remoteChapter.Chapters.First().ReleaseDateUtc = DateTime.UtcNow;
            _remoteChapter.Release.PublishDate = DateTime.UtcNow.AddDays(-3);

            GivenSettings(true, -2);

            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_false_if_release_date_is_after_release_date_and_grace_period_is_positive()
        {
            _remoteChapter.Chapters.First().ReleaseDateUtc = DateTime.UtcNow;
            _remoteChapter.Release.PublishDate = DateTime.UtcNow.AddDays(1);

            GivenSettings(true, 2);

            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_false_if_release_date_with_highest_grace_period_is_before_release_date()
        {
            _remoteChapter.Chapters.First().ReleaseDateUtc = DateTime.UtcNow;
            _remoteChapter.Release.PublishDate = DateTime.UtcNow.AddDays(-1);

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

            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_false_if_one_release_profile_does_not_allow_grabbing_before_release_date()
        {
            _remoteChapter.Chapters.First().ReleaseDateUtc = DateTime.UtcNow;
            _remoteChapter.Release.PublishDate = DateTime.UtcNow.AddDays(-1);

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

            Subject.IsSatisfiedBy(_remoteChapter, new()).Accepted.Should().BeFalse();
        }
    }
}
