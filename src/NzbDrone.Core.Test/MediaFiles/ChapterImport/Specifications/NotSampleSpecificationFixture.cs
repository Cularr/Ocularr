using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles.ChapterImport.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Specifications
{
    [TestFixture]
    public class NotSampleSpecificationFixture : CoreTest<NotSampleSpecification>
    {
        private Series _series;
        private LocalWork _localWork;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                                     .With(s => s.Ordering = Order.Hierarchical)
                                     .Build();

            var chapters = Builder<Work>.CreateListOfSize(1)
                                        .All()
                                        .With(e => e.VolumeNumber = 1)
                                        .Build()
                                        .ToList();

            _localWork = new LocalWork
            {
                Path = @"C:\Test\30 Series Title\30.series.title.v01c01.pdf",
                Works = chapters,
                Series = _series,
                Quality = new QualityModel(Quality.ScanMQ)
            };
        }

        [Test]
        public void should_return_true_for_existing_file()
        {
            _localWork.ExistingFile = true;
            Subject.IsSatisfiedBy(_localWork, null).Accepted.Should().BeTrue();
        }
    }
}
