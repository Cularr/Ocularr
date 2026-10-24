using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class MultiVolumeSpecificationFixture : CoreTest<MultiVolumeSpecification>
    {
        private RemoteWork _remoteWork;

        [SetUp]
        public void Setup()
        {
            var series = Builder<Series>.CreateNew().With(s => s.Id = 1234).Build();
            _remoteWork = new RemoteWork
            {
                ParsedWorkInfo = new ParsedWorkInfo
                {
                    FullVolume = true,
                    VolumeNumbers = [1, 2, 3, 4, 5]
                },
                Works = Builder<Work>.CreateListOfSize(3)
                                     .All()
                                     .With(s => s.SeriesId = series.Id)
                                     .BuildList(),
                Series = series,
                Release = new ReleaseInfo
                {
                    Title = "Series.Title.V01-05.720p.BluRay.X264-RlsGrp"
                }
            };
        }

        [Test]
        public void should_return_true_if_is_not_a_multi_volume_release()
        {
            _remoteWork.ParsedWorkInfo.VolumeNumbers = [1];
            _remoteWork.Works.Last().ReleaseDateUtc = DateTime.UtcNow.AddDays(+2);
            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_is_a_multi_volume_release()
        {
            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_every_volume_matched_a_volume_work()
        {
            _remoteWork.Works = Builder<Work>.CreateListOfSize(5)
                                            .All()
                                            .With(w => w.Kind = WorkKind.Volume)
                                            .BuildList();

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_volumes_matched_and_pack_chapters_were_added()
        {
            _remoteWork.ParsedWorkInfo.PackChapterNumbers = [10, 11];
            _remoteWork.Works = Builder<Work>.CreateListOfSize(5)
                                            .All()
                                            .With(w => w.Kind = WorkKind.Volume)
                                            .BuildList()
                                            .Concat(Builder<Work>.CreateListOfSize(2).All().With(w => w.Kind = WorkKind.Chapter).BuildList())
                                            .ToList();

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_chapters_matched_without_pack_chapters()
        {
            _remoteWork.Works = Builder<Work>.CreateListOfSize(5)
                                            .All()
                                            .With(w => w.Kind = WorkKind.Volume)
                                            .BuildList()
                                            .Concat(Builder<Work>.CreateListOfSize(2).All().With(w => w.Kind = WorkKind.Chapter).BuildList())
                                            .ToList();

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_release_matched_an_omnibus()
        {
            _remoteWork.Works = new List<Work> { new Work { Kind = WorkKind.Volume, Number = 1 } };

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_release_matched_no_works()
        {
            _remoteWork.Works = new List<Work>();

            Subject.IsSatisfiedBy(_remoteWork, new()).Accepted.Should().BeFalse();
        }
    }
}
