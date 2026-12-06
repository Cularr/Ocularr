using System.Collections.Generic;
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
    public class RequiresChapterTitleFixture : CoreTest<FileNameBuilder>
    {
        private Series _series;
        private Work _chapter;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>
                    .CreateNew()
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
        public void should_return_false_when_chapter_title_is_not_part_of_the_pattern()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} Vol.{volume:00}Ch.{chapter:00}";
            Subject.RequiresChapterTitle(_series, new List<Work> { _chapter }).Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_renaming_chapters_is_off()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - Vol{volume:00} Ch{chapter:00} - {Chapter Title} {Quality Full}";
            _namingConfig.RenameChapters = false;
            Subject.RequiresChapterTitle(_series, new List<Work> { _chapter }).Should().BeFalse();
        }

        [Test]
        public void should_return_true_when_chapter_title_is_part_of_the_pattern()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - Vol{volume:00} Ch{chapter:00} - {Chapter Title} {Quality Full}";
            Subject.RequiresChapterTitle(_series, new List<Work> { _chapter }).Should().BeTrue();
        }
    }
}
