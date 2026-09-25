using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles.ChapterImport.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Specifications
{
    [TestFixture]
    public class NotSampleSpecificationFixture : CoreTest<NotSampleSpecification>
    {
        private Series _series;
        private LocalChapter _localChapter;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                                     .With(s => s.SeriesType = SeriesTypes.Standard)
                                     .Build();

            var chapters = Builder<Chapter>.CreateListOfSize(1)
                                           .All()
                                           .With(e => e.VolumeNumber = 1)
                                           .Build()
                                           .ToList();

            _localChapter = new LocalChapter
                                {
                                    Path = @"C:\Test\30 Rock\30.rock.s01e01.avi",
                                    Chapters = chapters,
                                    Series = _series,
                                    Quality = new QualityModel(Quality.HDTV720p)
                                };
        }

        [Test]
        public void should_return_true_for_existing_file()
        {
            _localChapter.ExistingFile = true;
            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeTrue();
        }
    }
}
