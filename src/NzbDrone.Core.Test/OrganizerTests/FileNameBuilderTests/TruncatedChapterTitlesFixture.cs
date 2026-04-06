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
    public class TruncatedChapterTitlesFixture : CoreTest<FileNameBuilder>
    {
        private Series _series;
        private List<Chapter> _chapters;
        private ChapterFile _chapterFile;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _series = Builder<Series>
                    .CreateNew()
                    .With(s => s.Title = "Series Title")
                    .Build();

            _namingConfig = NamingConfig.Default;
            _namingConfig.MultiChapterStyle = 0;
            _namingConfig.RenameChapters = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            _chapters = new List<Chapter>
                        {
                            Builder<Chapter>.CreateNew()
                                            .With(e => e.Title = "Chapter Title 1")
                                            .With(e => e.VolumeNumber = 1)
                                            .With(e => e.ChapterNumber = 1)
                                            .Build(),

                            Builder<Chapter>.CreateNew()
                                            .With(e => e.Title = "Another Chapter Title")
                                            .With(e => e.VolumeNumber = 1)
                                            .With(e => e.ChapterNumber = 2)
                                            .Build(),

                            Builder<Chapter>.CreateNew()
                                            .With(e => e.Title = "Yet Another Chapter Title")
                                            .With(e => e.VolumeNumber = 1)
                                            .With(e => e.ChapterNumber = 3)
                                            .Build(),

                            Builder<Chapter>.CreateNew()
                                            .With(e => e.Title = "Yet Another Chapter Title Take 2")
                                            .With(e => e.VolumeNumber = 1)
                                            .With(e => e.ChapterNumber = 4)
                                            .Build(),

                            Builder<Chapter>.CreateNew()
                                            .With(e => e.Title = "Yet Another Chapter Title Take 3")
                                            .With(e => e.VolumeNumber = 1)
                                            .With(e => e.ChapterNumber = 5)
                                            .Build(),

                            Builder<Chapter>.CreateNew()
                                            .With(e => e.Title = "Yet Another Chapter Title Take 4")
                                            .With(e => e.VolumeNumber = 1)
                                            .With(e => e.ChapterNumber = 6)
                                            .Build(),

                            Builder<Chapter>.CreateNew()
                                            .With(e => e.Title = "A Really Really Really Really Long Chapter Title")
                                            .With(e => e.VolumeNumber = 1)
                                            .With(e => e.ChapterNumber = 7)
                                            .Build()
                        };

            _chapterFile = new ChapterFile { Quality = new QualityModel(Quality.ScanHD), ReleaseGroup = "SonarrTest" };

            Mocker.GetMock<IQualityDefinitionService>()
                .Setup(v => v.Get(Moq.It.IsAny<Quality>()))
                .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));

            Mocker.GetMock<ICustomFormatService>()
                  .Setup(v => v.All())
                  .Returns(new List<CustomFormat>());
        }

        private void GivenProper()
        {
            _chapterFile.Quality.Revision.Version = 2;
        }

        [Test]
        public void should_truncate_with_extension()
        {
            _series.Title = "The Fantastic Life of Mr. Sisko";

            _chapters[0].VolumeNumber = 2;
            _chapters[0].ChapterNumber = 18;
            _chapters[0].Title = "This title has to be 199 characters in length, combined with the series title, quality and chapter number it becomes 254ish and the extension puts it above the 255 limit and triggers the truncation!!";
            _chapterFile.Quality.Quality = Quality.HybridFHD;
            _chapters = _chapters.Take(1).ToList();
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title} {Quality Full}";

            var result = Subject.BuildFileName(_chapters, _series, _chapterFile, ".cbz");
            result.Length.Should().BeLessOrEqualTo(255);
            result.Should().Be("The Fantastic Life of Mr. Sisko - V02C18 - This title has to be 199 characters in length, combined with the series title, quality and chapter number it becomes 254ish and the extension puts it above the 255 limit and triggers the truncat... Hybrid FHD.cbz");
        }

        [Test]
        public void should_truncate_with_ellipsis_between_first_and_last_chapter_titles()
        {
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title} {Quality Full}";

            var result = Subject.BuildFileName(_chapters, _series, _chapterFile);
            result.Length.Should().BeLessOrEqualTo(255);
            result.Should().Be("Series Title - V01C01-02-03-04-05-06-07 - Chapter Title 1...A Really Really Really Really Long Chapter Title Scan HD");
        }

        [Test]
        public void should_truncate_with_ellipsis_if_only_first_chapter_title_fits()
        {
            _series.Title = "Lorem ipsum dolor sit amet, consectetur adipiscing elit Maecenas et magna sem Morbi vitae volutpat quam, id porta arcu Orci varius natoque penatibus et magnis dis parturient montes";
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title} {Quality Full}";

            var result = Subject.BuildFileName(_chapters, _series, _chapterFile);
            result.Length.Should().BeLessOrEqualTo(255);
            result.Should().Be("Lorem ipsum dolor sit amet, consectetur adipiscing elit Maecenas et magna sem Morbi vitae volutpat quam, id porta arcu Orci varius natoque penatibus et magnis dis parturient montes - V01C01-02-03-04-05-06-07 - Chapter Title 1... Scan HD");
        }

        [Test]
        public void should_truncate_first_chapter_title_with_ellipsis_if_only_partially_fits()
        {
            _series.Title = "Lorem ipsum dolor sit amet, consectetur adipiscing elit Maecenas et magna sem Morbi vitae volutpat quam, id porta arcu Orci varius natoque penatibus et magnis dis parturient montes nascetur ridiculus musu Cras vestibulum";
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title} {Quality Full}";

            var result = Subject.BuildFileName(new List<Chapter> { _chapters.First() }, _series, _chapterFile);
            result.Length.Should().BeLessOrEqualTo(255);
            result.Should().Be("Lorem ipsum dolor sit amet, consectetur adipiscing elit Maecenas et magna sem Morbi vitae volutpat quam, id porta arcu Orci varius natoque penatibus et magnis dis parturient montes nascetur ridiculus musu Cras vestibulum - V01C01 - Chapter Title 1 Scan HD");
        }

        [Test]
        public void should_truncate_titles_measuring_series_title_bytes()
        {
            _series.Title = "Lor\u00E9m ipsum dolor sit amet, consectetur adipiscing elit Maecenas et magna sem Morbi vitae volutpat quam, id porta arcu Orci varius natoque penatibus et magnis dis parturient montes nascetur ridiculus musu Cras vestibulum";
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title} {Quality Full}";

            var result = Subject.BuildFileName(new List<Chapter> { _chapters.First() }, _series, _chapterFile);
            result.GetByteCount().Should().BeLessOrEqualTo(255);

            result.Should().Be("Lor\u00E9m ipsum dolor sit amet, consectetur adipiscing elit Maecenas et magna sem Morbi vitae volutpat quam, id porta arcu Orci varius natoque penatibus et magnis dis parturient montes nascetur ridiculus musu Cras vestibulum - V01C01 - Chapter Tit... Scan HD");
        }

        [Test]
        public void should_truncate_titles_measuring_chapter_title_bytes()
        {
            _series.Title = "Lorem ipsum dolor sit amet, consectetur adipiscing elit Maecenas et magna sem Morbi vitae volutpat quam, id porta arcu Orci varius natoque penatibus et magnis dis parturient montes nascetur ridiculus musu Cras vestibulum";
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title} {Quality Full}";

            _chapters.First().Title = "Chapte\u00E9 Title";

            var result = Subject.BuildFileName(new List<Chapter> { _chapters.First() }, _series, _chapterFile);
            result.GetByteCount().Should().BeLessOrEqualTo(255);

            result.Should().Be("Lorem ipsum dolor sit amet, consectetur adipiscing elit Maecenas et magna sem Morbi vitae volutpat quam, id porta arcu Orci varius natoque penatibus et magnis dis parturient montes nascetur ridiculus musu Cras vestibulum - V01C01 - Chapte\u00E9 Title Scan HD");
        }

        [Test]
        public void should_truncate_titles_measuring_chapter_title_bytes_middle()
        {
            _series.Title = "Lorem ipsum dolor sit amet, consectetur adipiscing elit Maecenas et magna sem Morbi vitae volutpat quam, id porta arcu Orci varius natoque penatibus et magnis dis parturient montes nascetur ridiculus musu Cras vestibulum";
            _namingConfig.HierarchicalChapterFormat = "{Series Title} - V{volume:00}C{chapter:00} - {Chapter Title} {Quality Full}";

            _chapters.First().Title = "Chapter T\u00E9tle";

            var result = Subject.BuildFileName(new List<Chapter> { _chapters.First() }, _series, _chapterFile);
            result.GetByteCount().Should().BeLessOrEqualTo(255);

            result.Should().Be("Lorem ipsum dolor sit amet, consectetur adipiscing elit Maecenas et magna sem Morbi vitae volutpat quam, id porta arcu Orci varius natoque penatibus et magnis dis parturient montes nascetur ridiculus musu Cras vestibulum - V01C01 - Chapter T\u00E9tle Scan HD");
        }
    }
}
