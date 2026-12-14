using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class PartialChapterAbsoluteNumberFixture : CoreTest
    {
        private SeriesWorks _seriesWorks;
        private Work _chapter;
        private Work _firstPart;
        private Work _secondPart;

        [SetUp]
        public void Setup()
        {
            _chapter = new Work { Id = 2, Kind = WorkKind.Chapter, Number = 10 };
            _firstPart = new Work { Id = 4, Kind = WorkKind.PartialChapter, Number = 10.1m };
            _secondPart = new Work { Id = 5, Kind = WorkKind.PartialChapter, Number = 10.2m };

            _seriesWorks = new SeriesWorks
            {
                Works = new List<Work>
                {
                    new Work { Id = 1, Kind = WorkKind.Chapter, Number = 9 },
                    _chapter,
                    new Work { Id = 3, Kind = WorkKind.Chapter, Number = 11 },
                    _firstPart,
                    _secondPart
                },
                Bindings = new List<WorkBinding>
                {
                    new WorkBinding { ParentWorkId = _chapter.Id, ChildWorkId = _firstPart.Id },
                    new WorkBinding { ParentWorkId = _chapter.Id, ChildWorkId = _secondPart.Id }
                }
            };
        }

        [Test]
        public void should_give_partial_chapters_absolute_number_of_their_chapter()
        {
            _seriesWorks.ApplyLayout(null);

            _chapter.AbsoluteNumber.Should().Be(2);
            _firstPart.AbsoluteNumber.Should().Be(2);
            _secondPart.AbsoluteNumber.Should().Be(2);
            _firstPart.GetAbsoluteNumber().Should().Be(2.1m);
        }

        [Test]
        public void should_give_partial_chapters_position_of_their_chapter_in_selected_edition()
        {
            var edition = new WorkCollection { Id = 10, Monitored = true };
            _seriesWorks.Collections.Add(edition);
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = edition.Id, WorkId = _chapter.Id, Position = 7 });

            _seriesWorks.ApplyLayout(edition.Id);

            _firstPart.AbsoluteNumber.Should().Be(7);
            _secondPart.AbsoluteNumber.Should().Be(7);
        }

        [Test]
        public void should_not_number_partial_chapter_without_chapter()
        {
            _seriesWorks.Bindings.Clear();

            _seriesWorks.ApplyLayout(null);

            _firstPart.AbsoluteNumber.Should().BeNull();
            _firstPart.GetAbsoluteNumber().Should().BeNull();
        }
    }
}
