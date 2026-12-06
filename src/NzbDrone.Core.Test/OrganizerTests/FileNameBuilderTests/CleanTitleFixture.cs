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
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]
    public class CleanTitleFixture : CoreTest<FileNameBuilder>
    {
        private Series _series;
        private Work _chapter;
        private WorkFile _workFile;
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

            _workFile = new WorkFile { Quality = new QualityModel(Quality.ScanMQ), ReleaseGroup = "OcularrTest" };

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

        [TestCase("Series + the Title", "Series + the Title")]
        [TestCase("Séries Title X10", "Series Title X10")]
        [TestCase("Series Title's Chapter Title", "Series Titles Chapter Title")]
        [TestCase("Series #23: Chapter Title", "Series #23 Chapter Title")]
        [TestCase("Series Title/Other + The Series", "Series Title Other + The Series")]
        [TestCase("Series Title/Other Series", "Series Title Other Series")]
        [TestCase("Series's a CHAPTER*title!", "Seriess a CHAPTER-title!")]
        [TestCase("Series$Title: Chapter Title", "Series$Title Chapter Title")]
        [TestCase("$#*! Series Title", "$#-! Series Title")]
        [TestCase("Series! - Chapter Title", "Series! Chapter Title")]
        [TestCase("Series Title: $$ Chapter Title", "Series Title $$ Chapter Title")]
        [TestCase("Series Title's T.I.T.L.E.", "Series Titles T.I.T.L.E")]
        [TestCase("Series Title (2009)", "Series Title 2009")]
        [TestCase("Series & Title (UK)", "Series and Title UK")]
        [TestCase("Is this okay?", "Is this okay")]
        [TestCase("[a] title", "a title")]
        [TestCase("backslash \\ backlash", "backslash backlash")]
        [TestCase("I'm the Boss", "Im the Boss")]
        [TestCase("The Title's", "The Title's")]
        [TestCase("I'm after I'm", "Im after I'm")]
        [TestCase("I've Been Caught", "Ive Been Caught")]
        [TestCase("I'm Lost", "Im Lost")]
        [TestCase("That'll Be The Day", "Thatll Be The Day")]
        [TestCase("I'd Rather Be Alone", "Id Rather Be Alone")]
        [TestCase("I Can't Die", "I Cant Die")]
        [TestCase("Won`t Get Fooled Again", "Wont Get Fooled Again")]
        [TestCase("Don’t Blink", "Dont Blink")]
        [TestCase("The ` Legend of Kings", "The Legend of Kings")]
        [TestCase("Series: Title à Title", "Series Title a Title")]
        public void should_get_expected_title_back(string title, string expected)
        {
            _series.Title = title;
            _namingConfig.HierarchicalChapterFormat = "{Series CleanTitle}";

            Subject.BuildFileName(new List<Work> { _chapter }, _series, _workFile)
                   .Should().Be(expected);
        }

        [Test]
        public void should_use_and_as_separator_for_multiple_chapters()
        {
            var chapters = Builder<Work>.CreateListOfSize(2)
                                        .All()
                                        .With(e => e.NumberLabel = null)
                                        .TheFirst(1)
                                        .With(e => e.Title = "Surrender Benson")
                                        .TheNext(1)
                                        .With(e => e.Title = "Imprisoned Lives")
                                        .Build()
                                        .ToList();

            _namingConfig.HierarchicalChapterFormat = "{Chapter CleanTitle}";

            Subject.BuildFileName(chapters, _series, _workFile)
                   .Should().Be(chapters.First().Title + " and " + chapters.Last().Title);
        }
    }
}
