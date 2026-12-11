using System;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.ParserTests.ParsingServiceTests
{
    [TestFixture]
    public class NumberedSpecialWorksFixture : CoreTest<ParsingService>
    {
        private Series _series;
        private SeriesWorks _seriesWorks;
        private WorkCollection _chapters;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1, Title = "Series Title" };
            _seriesWorks = new SeriesWorks();
            _chapters = new WorkCollection { Id = 1, SeriesId = 1, Kind = WorkKind.Chapter, Language = "en", ForeignCollectionId = Guid.NewGuid() };
            _seriesWorks.Collections.Add(_chapters);

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(_series.Id))
                  .Returns(_seriesWorks);
        }

        private Work GivenChapter(int id, int volume, decimal number)
        {
            var work = new Work { Id = id, SeriesId = 1, Kind = WorkKind.Chapter, VolumeNumber = volume, Number = number, CountType = WorkCountType.Main };
            _seriesWorks.Works.Add(work);
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = _chapters.Id, WorkId = work.Id });

            return work;
        }

        [Test]
        public void should_map_numbered_special_to_volume_zero_work()
        {
            GivenChapter(1, 1, 5);
            var special = GivenChapter(2, 0, 5);

            Subject.GetWorks(Parser.Parser.ParseTitle("Series Title - SP05 Digital HQ.cbz"), _series)
                   .Should().ContainSingle().Which.Should().Be(special);
        }

        [Test]
        public void should_load_series_works_without_a_snapshot()
        {
            var special = GivenChapter(2, 0, 5);

            Subject.GetWorks(Parser.Parser.ParseTitle("Series Title - SP05 Digital HQ.cbz"), _series, null)
                   .Should().ContainSingle().Which.Should().Be(special);
        }

        [Test]
        public void should_map_numbered_special_to_standalone_special_volume()
        {
            var volumes = new WorkCollection { Id = 2, SeriesId = 1, Kind = WorkKind.Volume, Language = "en", ForeignCollectionId = Guid.NewGuid() };
            var prequel = new Work { Id = 3, SeriesId = 1, Kind = WorkKind.Volume, VolumeNumber = 0, Number = 0, Title = "Prequel", CountType = WorkCountType.Main };
            _seriesWorks.Collections.Add(volumes);
            _seriesWorks.Works.Add(prequel);
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = volumes.Id, WorkId = prequel.Id });
            GivenChapter(1, 1, 0);

            Subject.GetWorks(Parser.Parser.ParseTitle("Series Title - SP00 - Prequel.cbz"), _series)
                   .Should().ContainSingle().Which.Should().Be(prequel);
        }

        [Test]
        public void should_map_numbered_special_to_chapter_bound_under_special_volume()
        {
            var chapter = GivenChapter(1, 1, 5);
            var special = new Work { Id = 3, SeriesId = 1, Kind = WorkKind.Volume, VolumeNumber = 0, Number = 0, CountType = WorkCountType.Main };
            _seriesWorks.Works.Add(special);
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = special.Id, ChildWorkId = chapter.Id });

            Subject.GetWorks(Parser.Parser.ParseTitle("Series Title - SP05.cbz"), _series)
                   .Should().ContainSingle().Which.Should().Be(chapter);
        }

        [Test]
        public void should_map_chapter_part_special_to_partial_chapter_under_special_volume()
        {
            var chapter = GivenChapter(1, 1, 5);
            var partial = new Work { Id = 2, SeriesId = 1, Kind = WorkKind.PartialChapter, VolumeNumber = 1, Number = 5.2m, CountType = WorkCountType.Main };
            var special = new Work { Id = 3, SeriesId = 1, Kind = WorkKind.Volume, VolumeNumber = 0, Number = 0, CountType = WorkCountType.Main };
            _seriesWorks.Works.Add(partial);
            _seriesWorks.Works.Add(special);
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = _chapters.Id, WorkId = partial.Id });
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = special.Id, ChildWorkId = chapter.Id });
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = chapter.Id, ChildWorkId = partial.Id });

            Subject.GetWorks(Parser.Parser.ParseTitle("Series Title - SP05.2.cbz"), _series)
                   .Should().ContainSingle().Which.Should().Be(partial);
        }

        [Test]
        public void should_map_chapter_part_special_to_fractional_special_volume()
        {
            var volumes = new WorkCollection { Id = 2, SeriesId = 1, Kind = WorkKind.Volume, Language = "en", ForeignCollectionId = Guid.NewGuid() };
            var whole = new Work { Id = 3, SeriesId = 1, Kind = WorkKind.Volume, VolumeNumber = 0, Number = 0, CountType = WorkCountType.Main };
            var fraction = new Work { Id = 4, SeriesId = 1, Kind = WorkKind.Volume, VolumeNumber = 0, Number = 0.2m, CountType = WorkCountType.Main };
            _seriesWorks.Collections.Add(volumes);
            _seriesWorks.Works.Add(whole);
            _seriesWorks.Works.Add(fraction);
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = volumes.Id, WorkId = whole.Id });
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = volumes.Id, WorkId = fraction.Id });

            var parsed = Parser.Parser.ParseTitle("Series Title - SP00.2.cbz");

            Subject.GetWorks(parsed, _series).Should().ContainSingle().Which.Should().Be(fraction);
            parsed.IsChapterPart.Should().BeFalse();
        }

        [Test]
        public void should_map_regular_chapter_without_special_marker()
        {
            var regular = GivenChapter(1, 1, 5);
            GivenChapter(2, 0, 5);

            Subject.GetWorks(Parser.Parser.ParseTitle("Series Title - Vol01 Ch05 Digital HQ.cbz"), _series)
                   .Should().ContainSingle().Which.Should().Be(regular);
        }
    }
}
