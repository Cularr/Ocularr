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
    public class AbsoluteChapterFormatFixture : CoreTest<FileNameBuilder>
    {
        private Series _series;
        private Chapter _chapter;
        private ChapterFile _chapterFile;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>
                    .CreateNew()
                    .With(s => s.Ordering = Order.Sequential)
                    .With(s => s.Title = "Sequential Series")
                    .Build();

            _chapter = Builder<Chapter>.CreateNew()
                            .With(e => e.Title = "City Sushi")
                            .With(e => e.VolumeNumber = 15)
                            .With(e => e.ChapterNumber = 6)
                            .With(e => e.AbsoluteChapterNumber = 100)
                            .Build();

            _chapterFile = new ChapterFile { Id = 5, Quality = new QualityModel(Quality.HDTV720p), ReleaseGroup = "SonarrTest" };

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameChapters = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            Mocker.GetMock<IQualityDefinitionService>()
                  .Setup(v => v.Get(Moq.It.IsAny<Quality>()))
                  .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));

            Mocker.GetMock<ICustomFormatService>()
                  .Setup(v => v.All())
                  .Returns(new List<CustomFormat>());
        }

        [Test]
        public void should_use_standard_format_if_absolute_format_requires_absolute_chapter_number_and_it_is_missing()
        {
            _chapter.AbsoluteChapterNumber = null;
            _namingConfig.HierarchicalChapterFormat = "{Series Title} S{volume:00}E{chapter:00}";
            _namingConfig.SequentialChapterFormat = "{Series Title} {absolute:00} [{ReleaseGroup}]";

            Subject.BuildFileName(new List<Chapter> { _chapter }, _series, _chapterFile)
                   .Should().Be("Sequential Series S15E06");
        }

        [Test]
        public void should_use_absolute_format_if_absolute_format_requires_absolute_chapter_number_and_it_is_available()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} S{volume:00}E{chapter:00}";
            _namingConfig.SequentialChapterFormat = "{Series Title} {absolute:00} [{ReleaseGroup}]";

            Subject.BuildFileName(new List<Chapter> { _chapter }, _series, _chapterFile)
                   .Should().Be("Sequential Series 100 [SonarrTest]");
        }

        [Test]
        public void should_use_absolute_format_if_absolute_format_does_not_require_absolute_chapter_number_and_it_is_not_available()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} S{volume:00}E{chapter:00}";
            _namingConfig.SequentialChapterFormat = "{Series Title} S{volume:00}E{chapter:00} [{ReleaseGroup}]";

            Subject.BuildFileName(new List<Chapter> { _chapter }, _series, _chapterFile)
                   .Should().Be("Sequential Series S15E06 [SonarrTest]");
        }

        [Test]
        public void should_use_standard_format_without_absolute_numbering_if_absolute_format_requires_absolute_chapter_number_and_it_is_missing()
        {
            _chapter.AbsoluteChapterNumber = null;
            _namingConfig.HierarchicalChapterFormat = "{Series Title} S{volume:00}E{chapter:00} - {absolute:00}";
            _namingConfig.SequentialChapterFormat = "{Series Title} {absolute:00} [{ReleaseGroup}]";

            Subject.BuildFileName(new List<Chapter> { _chapter }, _series, _chapterFile)
                .Should().Be("Sequential Series S15E06");
        }
    }
}
