using System;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles.ChapterImport.Specifications;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Specifications
{
    [TestFixture]
    public class AbsoluteChapterNumberSpecificationFixture : CoreTest<AbsoluteChapterNumberSpecification>
    {
        private Series _series;
        private LocalChapter _localChapter;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew()
                                     .With(s => s.SeriesType = SeriesTypes.Anime)
                                     .With(s => s.Path = @"C:\Test\TV\30 Rock".AsOsAgnostic())
                                     .Build();

            var chapters = Builder<Chapter>.CreateListOfSize(1)
                                           .All()
                                           .With(e => e.VolumeNumber = 1)
                                           .With(e => e.ReleaseDateUtc = DateTime.UtcNow)
                                           .Build()
                                           .ToList();

            _localChapter = new LocalChapter
                                {
                                    Path = @"C:\Test\Unsorted\30 Rock\30.rock.s01e01.avi".AsOsAgnostic(),
                                    Chapters = chapters,
                                    Series = _series
                                };

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.RequiresAbsoluteChapterNumber())
                  .Returns(true);
        }

        [Test]
        public void should_reject_when_absolute_chapter_number_is_null()
        {
            _localChapter.Chapters.First().AbsoluteChapterNumber = null;

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_accept_when_did_not_air_recently_but_absolute_chapter_number_is_null()
        {
            _localChapter.Chapters.First().ReleaseDateUtc = DateTime.UtcNow.AddDays(-7);
            _localChapter.Chapters.First().AbsoluteChapterNumber = null;

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_when_absolute_chapter_number_is_not_required()
        {
            _localChapter.Chapters.First().AbsoluteChapterNumber = null;

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.RequiresAbsoluteChapterNumber())
                  .Returns(false);

            Subject.IsSatisfiedBy(_localChapter, null).Accepted.Should().BeTrue();
        }
    }
}
