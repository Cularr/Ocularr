using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]
    public class ChapterTitleCollapseFixture : CoreTest<FileNameBuilder>
    {
        private Series _series;
        private Chapter _chapter1;
        private Chapter _chapter2;
        private Chapter _chapter3;
        private ChapterFile _chapterFile;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>
                    .CreateNew()
                    .With(s => s.Title = "South Park")
                    .Build();

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameChapters = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            _chapter1 = Builder<Chapter>.CreateNew()
                            .With(e => e.Title = "City Sushi")
                            .With(e => e.VolumeNumber = 15)
                            .With(e => e.ChapterNumber = 6)
                            .With(e => e.AbsoluteChapterNumber = 100)
                            .Build();

            _chapter2 = Builder<Chapter>.CreateNew()
                            .With(e => e.Title = "City Sushi")
                            .With(e => e.VolumeNumber = 15)
                            .With(e => e.ChapterNumber = 7)
                            .With(e => e.AbsoluteChapterNumber = 101)
                            .Build();

            _chapter3 = Builder<Chapter>.CreateNew()
                            .With(e => e.Title = "City Sushi")
                            .With(e => e.VolumeNumber = 15)
                            .With(e => e.ChapterNumber = 8)
                            .With(e => e.AbsoluteChapterNumber = 102)
                            .Build();

            _chapterFile = new ChapterFile { Quality = new QualityModel(Quality.HDTV720p), ReleaseGroup = "SonarrTest" };

            Mocker.GetMock<IQualityDefinitionService>()
                .Setup(v => v.Get(Moq.It.IsAny<Quality>()))
                .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));

            Mocker.GetMock<ICustomFormatService>()
                  .Setup(v => v.All())
                  .Returns(new List<CustomFormat>());
        }

        [TestCase("Hey, Baby, What's Wrong (1)", "Hey, Baby, What's Wrong (2)", "Hey, Baby, What's Wrong")]
        [TestCase("Meet the Guys and Girls of Cycle 20 Part 1", "Meet the Guys and Girls of Cycle 20 Part 2", "Meet the Guys and Girls of Cycle 20")]
        [TestCase("Meet the Guys and Girls of Cycle 20 Part1", "Meet the Guys and Girls of Cycle 20 Part2", "Meet the Guys and Girls of Cycle 20")]
        [TestCase("Meet the Guys and Girls of Cycle 20 Part01", "Meet the Guys and Girls of Cycle 20 Part02", "Meet the Guys and Girls of Cycle 20")]
        [TestCase("Meet the Guys and Girls of Cycle 20 Part 01", "Meet the Guys and Girls of Cycle 20 Part 02", "Meet the Guys and Girls of Cycle 20")]
        [TestCase("Meet the Guys and Girls of Cycle 20 part 1", "Meet the Guys and Girls of Cycle 20 part 2", "Meet the Guys and Girls of Cycle 20")]
        [TestCase("Meet the Guys and Girls of Cycle 20 pt 1", "Meet the Guys and Girls of Cycle 20 pt 2", "Meet the Guys and Girls of Cycle 20")]
        [TestCase("Meet the Guys and Girls of Cycle 20 pt. 1", "Meet the Guys and Girls of Cycle 20 pt. 2", "Meet the Guys and Girls of Cycle 20")]
        public void should_collapse_chapter_titles_when_chapter_titles_are_the_same(string title1, string title2, string expected)
        {
            _namingConfig.HierarchicalChapterFormat = "{Chapter Title}";

            _chapter1.Title = title1;
            _chapter2.Title = title2;

            Subject.BuildFileName(new List<Chapter> { _chapter1, _chapter2 }, _series, _chapterFile)
                   .Should().Be(expected);
        }

        [Test]
        public void should_not_collapse_chapter_titles_when_chapter_titles_are_not_the_same()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - S{volume:00}E{chapter:00} - {Chapter Title}";
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Scene;

            _chapter1.Title = "Hello";
            _chapter2.Title = "World";

            Subject.BuildFileName(new List<Chapter> { _chapter1, _chapter2 }, _series, _chapterFile)
                   .Should().Be("South Park - S15E06-E07 - Hello + World");
        }

        [Test]
        public void should_not_collaspe_when_result_is_empty()
        {
            _namingConfig.HierarchicalChapterFormat = "{Chapter Title}";

            _chapter1.Title = "Part 1";
            _chapter2.Title = "Part 2";

            Subject.BuildFileName(new List<Chapter> { _chapter1, _chapter2 }, _series, _chapterFile)
                   .Should().Be("Part 1 + Part 2");
        }
    }
}
