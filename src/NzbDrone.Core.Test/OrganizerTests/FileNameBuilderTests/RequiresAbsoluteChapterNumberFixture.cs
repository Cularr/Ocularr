using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]
    public class RequiresAbsoluteChapterNumberFixture : CoreTest<FileNameBuilder>
    {
        private Series _series;
        private Work _chapter;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>
                    .CreateNew()
                    .With(s => s.Ordering = Order.Sequential)
                    .With(s => s.Title = "Series Title")
                    .Build();

            _chapter = Builder<Work>.CreateNew()
                            .With(e => e.NumberLabel = null)
                            .With(e => e.Title = "Chapter Title")
                            .With(e => e.VolumeNumber = 15)
                            .With(e => e.Number = 6)
                            .With(e => e.AbsoluteNumber = 100)
                            .Build();

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameChapters = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);
        }

        [Test]
        public void should_return_false_when_absolute_chapter_number_is_not_part_of_the_pattern()
        {
            _namingConfig.SequentialChapterFormat = "{Series Title} Vol.{volume:00}Ch.{chapter:00}";
            Subject.RequiresAbsoluteChapterNumber().Should().BeFalse();
        }

        [Test]
        public void should_return_true_when_absolute_chapter_number_is_part_of_the_pattern()
        {
            _namingConfig.SequentialChapterFormat = "{Series Title} {absolute:00}";
            Subject.RequiresAbsoluteChapterNumber().Should().BeTrue();
        }
    }
}
