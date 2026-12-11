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
    public class SpecialsNamingFixture : CoreTest<FileNameBuilder>
    {
        private Series _series;
        private Work _special1;
        private Work _special2;
        private Work _special3;
        private WorkFile _workFile;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>.CreateNew().With(s => s.Title = "Series Title").With(s => s.Ordering = Order.Hierarchical).Build();
            _special1 = Builder<Work>.CreateNew().With(e => e.Title = "Extra").With(e => e.VolumeNumber = 0).With(e => e.Number = 5).With(e => e.NumberLabel = null).Build();
            _special2 = Builder<Work>.CreateNew().With(e => e.Title = "Bonus").With(e => e.VolumeNumber = 0).With(e => e.Number = 6).With(e => e.NumberLabel = null).Build();
            _special3 = Builder<Work>.CreateNew().With(e => e.Title = "Omake").With(e => e.VolumeNumber = 0).With(e => e.Number = 7).With(e => e.NumberLabel = null).Build();
            _workFile = new WorkFile { Quality = new QualityModel(Quality.DigitalHQ), ReleaseGroup = "OcularrTest", VolumeNumber = 0 };

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameChapters = true;

            Mocker.GetMock<INamingConfigService>().Setup(c => c.GetConfig()).Returns(_namingConfig);

            Mocker.GetMock<IQualityDefinitionService>()
                  .Setup(v => v.Get(Moq.It.IsAny<Quality>()))
                  .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));

            Mocker.GetMock<ICustomFormatService>().Setup(v => v.All()).Returns(new List<CustomFormat>());
        }

        [Test]
        public void should_name_special_with_sp_marker()
        {
            Subject.BuildFileName(new List<Work> { _special1 }, _series, _workFile)
                   .Should().Be("Series Title - SP05 Digital HQ");
        }

        [Test]
        public void should_name_multi_chapter_special_as_range()
        {
            Subject.BuildFileName(new List<Work> { _special1, _special2 }, _series, _workFile)
                   .Should().Be("Series Title - SP05-SP06 Digital HQ");
        }

        [TestCase("Series Title", "{Series.Title}.V{volume:00}C{chapter:00}", "Series.Title - SP05", "Series Title")]
        [TestCase("SERIES4TITLE", "{Series Title - }Vol{volume:00} Ch{chapter:00}", "SERIES4TITLE - SP05", "SERIES4TITLE")]
        [TestCase("Series Title", "[{Release Group}] {Series Title} - Vol{volume:00} Ch{chapter:00}", "[OcularrTest] Series Title - SP05", "Series Title")]
        public void should_parse_series_title_of_special_back(string seriesTitle, string format, string expected, string parsedTitle)
        {
            _series.Title = seriesTitle;
            _namingConfig.HierarchicalChapterFormat = format;

            var name = Subject.BuildFileName(new List<Work> { _special1 }, _series, _workFile);
            var parsed = Parser.Parser.ParseTitle(name + ".cbz");

            name.Should().Be(expected);
            parsed.SeriesTitle.Should().Be(parsedTitle);
            parsed.ChapterNumbers.Should().Equal(5m);
        }

        [Test]
        public void should_keep_title_text_of_special_works()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - Vol{volume:00} Ch{chapter:00} - {Chapter Title}";
            _special1.Title = "- SP01";

            Subject.BuildFileName(new List<Work> { _special1 }, _series, _workFile).Should().Be("Series Title - SP05 - - SP01");
        }

        [Test]
        public void should_keep_title_text_of_regular_works()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - Vol{volume:00} Ch{chapter:00} - {Chapter Title}";
            _special1.VolumeNumber = 1;
            _special1.Title = "- SP01";

            Subject.BuildFileName(new List<Work> { _special1 }, _series, _workFile).Should().Be("Series Title - Vol01 Ch05 - - SP01");
        }

        [Test]
        public void should_keep_volume_and_chapter_for_regular_works()
        {
            _special1.VolumeNumber = 2;

            Subject.BuildFileName(new List<Work> { _special1 }, _series, _workFile)
                   .Should().Be("Series Title - Vol02 Ch05 Digital HQ");
        }

        [TestCase(MultiChapterStyle.Extend)]
        [TestCase(MultiChapterStyle.Duplicate)]
        [TestCase(MultiChapterStyle.Repeat)]
        [TestCase(MultiChapterStyle.Scene)]
        [TestCase(MultiChapterStyle.Range)]
        [TestCase(MultiChapterStyle.PrefixedRange)]
        public void should_parse_every_multi_chapter_style_back(MultiChapterStyle style)
        {
            _namingConfig.MultiChapterStyle = style;

            var name = Subject.BuildFileName(new List<Work> { _special1, _special2, _special3 }, _series, _workFile);
            var parsed = Parser.Parser.ParseTitle(name + ".cbz");

            parsed.Should().NotBeNull(name);
            parsed.VolumeNumbers.Should().Equal(0);
            parsed.ChapterNumbers.Should().Equal(5m, 6m, 7m);
        }

        [TestCase("{Series Title} Vol{volume:00} Ch{chapter:00} {Quality Full}", "Series Title - SP05 Digital HQ")]
        [TestCase("{Series Title}.V{volume:00}C{chapter:00}", "Series Title - SP05")]
        [TestCase("Vol{volume:00} Ch{chapter:00} {Series Title}", "SP05 Series Title")]
        [TestCase("{Release Hash }Vol{volume:00} Ch{chapter:00} {Series Title}", "SP05 Series Title")]
        [TestCase("{Series Title} - Vol{volume:00}Ch{chapter:00000}", "Series Title - SP00005")]
        [TestCase("{Series.Title}.V{volume:00}C{chapter:00}.{Chapter.Title}", "Series.Title - SP05 Extra")]
        [TestCase("{Series Title}.(V{volume:00}C{chapter:00}).{Quality Full}", "Series Title - SP05 Digital HQ")]
        [TestCase("{Series Title} - Vol{volume:00} Ch{chapter:00}{.Quality Full}", "Series Title - SP05 Digital HQ")]
        [TestCase("(V{volume:00}C{chapter:00}) {Series Title}", "SP05 Series Title")]
        [TestCase("{Series Title} - ( Vol{volume:00} Ch{chapter:00} )", "Series Title - SP05")]
        [TestCase("{Series Title} - (V{volume:00}C{chapter:00} {Chapter Title})", "Series Title - (SP05 Extra)")]
        [TestCase("[{Series Title} - V{volume:00}C{chapter:00}]", "[Series Title - SP05]")]
        [TestCase("{Series Title} (V{volume:00}C{chapter:00} {Quality Full})", "Series Title - (SP05 Digital HQ)")]
        [TestCase("(V{volume:00}C{chapter:00} {Series Title})", "(SP05 Series Title)")]
        [TestCase("{Series Title - }Vol{volume:00} Ch{chapter:00}", "Series Title - SP05")]
        public void should_put_dash_before_special_marker_in_custom_formats(string format, string expected)
        {
            _namingConfig.HierarchicalChapterFormat = format;

            var name = Subject.BuildFileName(new List<Work> { _special1 }, _series, _workFile);
            var parsed = Parser.Parser.ParseTitle(name + ".cbz");

            name.Should().Be(expected);
            parsed.VolumeNumbers.Should().Equal(0);
            parsed.ChapterNumbers.Should().Equal(5m);
        }

        [TestCase("{Series Title} (V{volume:00}C{chapter:00}) {Chapter Title}", "Series Title - SP05 Extra", "Series Title - SP05-SP06 Extra + Bonus")]
        [TestCase("{Series Title} [V{volume:00}C{chapter:00}] {Chapter Title}", "Series Title - SP05 Extra", "Series Title - SP05-SP06 Extra + Bonus")]
        public void should_name_and_parse_wrapped_specials(string format, string single, string multi)
        {
            _namingConfig.HierarchicalChapterFormat = format;

            var singleName = Subject.BuildFileName(new List<Work> { _special1 }, _series, _workFile);
            var multiName = Subject.BuildFileName(new List<Work> { _special1, _special2 }, _series, _workFile);

            singleName.Should().Be(single);
            multiName.Should().Be(multi);
            Parser.Parser.ParseTitle(singleName + ".cbz").ChapterNumbers.Should().Equal(5m);
            Parser.Parser.ParseTitle(multiName + ".cbz").ChapterNumbers.Should().Equal(5m, 6m);
        }

        [TestCase("{Series Title} (V{volume:00}C{chapter:00}) {Chapter Title}", "Series Title - SP05 SP06 Extra + Bonus")]
        [TestCase("{Series Title} [V{volume:00}C{chapter:00}] {Chapter Title}", "Series Title - SP05 SP06 Extra + Bonus")]
        public void should_separate_duplicated_wrapped_specials(string format, string expected)
        {
            _namingConfig.HierarchicalChapterFormat = format;
            _namingConfig.MultiChapterStyle = MultiChapterStyle.Duplicate;

            var name = Subject.BuildFileName(new List<Work> { _special1, _special2 }, _series, _workFile);

            name.Should().Be(expected);
            Parser.Parser.ParseTitle(name + ".cbz").ChapterNumbers.Should().Equal(5m, 6m);
        }

        [Test]
        public void should_not_read_title_starting_with_digit_as_chapter_part()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - Vol{volume:00} Ch{chapter:00}.{Chapter Title}";
            _special1.Title = "2 Years Later";

            var name = Subject.BuildFileName(new List<Work> { _special1 }, _series, _workFile);
            var parsed = Parser.Parser.ParseTitle(name + ".cbz");

            name.Should().Be("Series Title - SP05 2 Years Later");
            parsed.ChapterNumbers.Should().Equal(5m);
            parsed.IsChapterPart.Should().BeFalse();
        }

        [Test]
        public void should_keep_labels_of_special_works()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - Vol{volume:00} Ch{chapter:00}.{Quality Full}";
            _special1.NumberLabel = "1.MU";

            Subject.BuildFileName(new List<Work> { _special1 }, _series, _workFile).Should().Contain("SP1.MU");
        }

        [Test]
        public void should_parse_custom_format_special_back()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} Vol{volume:00} Ch{chapter:00} {Quality Full}";

            var parsed = Parser.Parser.ParseTitle(Subject.BuildFileName(new List<Work> { _special1 }, _series, _workFile) + ".cbz");

            parsed.Should().NotBeNull();
            parsed.VolumeNumbers.Should().Equal(0);
            parsed.ChapterNumbers.Should().Equal(5m);
        }

        [Test]
        public void should_parse_chapter_part_special_back()
        {
            _workFile.IsChapterPart = true;
            _workFile.ChapterPart = 2;

            var name = Subject.BuildFileName(new List<Work> { _special1 }, _series, _workFile);
            var parsed = Parser.Parser.ParseTitle(name + ".cbz");

            name.Should().Be("Series Title - SP05.2 Digital HQ");
            parsed.Should().NotBeNull();
            parsed.VolumeNumbers.Should().Equal(0);
            parsed.ChapterNumbers.Should().Equal(5m);
            parsed.IsChapterPart.Should().BeTrue();
            parsed.ChapterPart.Should().Be(2);
        }

        [Test]
        public void should_parse_built_special_name_back()
        {
            var name = Subject.BuildFileName(new List<Work> { _special1, _special2 }, _series, _workFile);
            var parsed = Parser.Parser.ParseTitle(name + ".cbz");

            parsed.SeriesTitle.Should().Be("Series Title");
            parsed.VolumeNumbers.Should().Equal(0);
            parsed.ChapterNumbers.Should().Equal(5m, 6m);
            parsed.Special.Should().BeTrue();
        }
    }
}
