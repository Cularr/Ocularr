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
    public class NumberlessWorkNamingFixture : CoreTest<FileNameBuilder>
    {
        private Series _series;
        private Work _work;
        private WorkFile _workFile;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew().With(s => s.Title = "Series-Title The Complete Collection").With(s => s.SeriesType = SeriesType.OneShot).With(s => s.Ordering = Order.Hierarchical).Build();
            _work = Builder<Work>.CreateNew().With(e => e.Kind = WorkKind.Volume).With(e => e.Title = "Volume Title").With(e => e.VolumeNumber = null).With(e => e.Number = null).With(e => e.NumberLabel = null).Build();
            _workFile = new WorkFile { Quality = new QualityModel(Quality.DigitalHQ), ReleaseGroup = "OcularrTest" };

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameChapters = true;

            Mocker.GetMock<INamingConfigService>().Setup(c => c.GetConfig()).Returns(_namingConfig);

            Mocker.GetMock<IQualityDefinitionService>()
                  .Setup(v => v.Get(Moq.It.IsAny<Quality>()))
                  .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));

            Mocker.GetMock<ICustomFormatService>().Setup(v => v.All()).Returns(new List<CustomFormat>());
        }

        [TestCase("{Series Title} - Vol{volume:00} Ch{chapter:00} {Quality Full}", "Series-Title The Complete Collection Digital HQ")]
        [TestCase("{Series Title} - Vol{volume:00} Ch{chapter:00} - {Chapter Title}", "Series-Title The Complete Collection - Volume Title")]
        [TestCase("{Series.Title}.V{volume:00}C{chapter:00}", "Series-Title.The.Complete.Collection")]
        [TestCase("[{Release Group}] {Series Title} - Vol{volume:00} Ch{chapter:00}", "[OcularrTest] Series-Title The Complete Collection")]
        [TestCase("Vol{volume:00} Ch{chapter:00} - {Series Title}", "Series-Title The Complete Collection")]
        [TestCase("{Series Title} (V{volume:00}C{chapter:00}) {Quality Full}", "Series-Title The Complete Collection Digital HQ")]
        [TestCase("{Series Title} - [Vol{volume:00} Ch{chapter:00}] {Quality Full}", "Series-Title The Complete Collection Digital HQ")]
        [TestCase("{Series Title} ( Vol{volume:00} Ch{chapter:00} ) {Quality Full}", "Series-Title The Complete Collection Digital HQ")]
        [TestCase("{Series Title} - [ V{volume:00}C{chapter:00} ]", "Series-Title The Complete Collection")]
        [TestCase("{volume:00}x{chapter:00}", "Series-Title The Complete Collection")]
        public void should_name_work_without_number_by_series_title(string format, string expected)
        {
            _namingConfig.HierarchicalChapterFormat = format;

            Subject.BuildFileName(new List<Work> { _work }, _series, _workFile).Should().Be(expected);
        }

        [TestCase("Series Title: Collection", "Series Title Collection")]
        [TestCase("CON.Collection", "CON_Collection")]
        public void should_clean_series_title_of_emptied_file_name(string seriesTitle, string expected)
        {
            _series.Title = seriesTitle;
            _work.Title = null;
            _namingConfig.ColonReplacementFormat = ColonReplacementFormat.Delete;
            _namingConfig.HierarchicalChapterFormat = "V{volume:00}C{chapter:00} {Chapter Title}";

            Subject.BuildFileName(new List<Work> { _work }, _series, _workFile).Should().Be(expected);
        }

        [Test]
        public void should_not_start_path_with_folder_emptied_by_tokens()
        {
            _work.Title = null;
            _namingConfig.HierarchicalChapterFormat = "V{volume:00}C{chapter:00} {Chapter Title}/{Series Title}";

            Subject.BuildFileName(new List<Work> { _work }, _series, _workFile).Should().Be("Series-Title The Complete Collection");
        }

        [Test]
        public void should_not_start_path_with_emptied_folder()
        {
            _namingConfig.HierarchicalChapterFormat = "Vol{volume:00} Ch{chapter:00}/{Series Title}";

            Subject.BuildFileName(new List<Work> { _work }, _series, _workFile).Should().Be("Series-Title The Complete Collection");
        }

        [Test]
        public void should_keep_chapter_parts_of_work_without_number_apart()
        {
            var part1 = new WorkFile { Quality = _workFile.Quality, IsChapterPart = true, ChapterPart = 1 };
            var part2 = new WorkFile { Quality = _workFile.Quality, IsChapterPart = true, ChapterPart = 2 };

            Subject.BuildFileName(new List<Work> { _work }, _series, part1)
                   .Should().NotBe(Subject.BuildFileName(new List<Work> { _work }, _series, part2));
        }
    }
}
