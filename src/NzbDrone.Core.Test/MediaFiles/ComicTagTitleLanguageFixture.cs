using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.AlternativeTitles;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class ComicTagTitleLanguageFixture : ComicTagFixtureBase<ComicTagBuilder>
    {
        [SetUp]
        public void SetUpTitles()
        {
            var work = _file.Works.Value[0];
            work.Title = "Alternate Chapter Title DE";
            work.MainTitle = "Chapter Title";
            work.Titles = new List<WorkTitle>
            {
                new() { Language = Language.English, Title = "Chapter Title" },
                new() { Language = Language.German, Title = "Alternate Chapter Title DE" }
            };
        }

        [Test]
        public void should_write_title_in_language_of_file()
        {
            BuildComicInfo(_file).Title.Should().Be("Chapter Title");
        }

        [Test]
        public void should_write_title_of_embedded_file_language()
        {
            _file.Languages = new List<Language> { Language.Unknown };
            _file.MediaInfo.LanguageISO = "de";

            BuildComicInfo(_file).Title.Should().Be("Alternate Chapter Title DE");
        }

        [Test]
        public void should_not_write_title_of_another_language()
        {
            _file.Languages = new List<Language> { Language.French };
            _file.MediaInfo.LanguageISO = "fr";

            BuildComicInfo(_file).Title.Should().Be("Chapter 1");
        }

        [Test]
        public void should_write_title_that_is_also_in_language_of_file()
        {
            _file.Works.Value[0].Titles[0].AlsoIn = new List<Language> { Language.French };
            _file.Languages = new List<Language> { Language.French };
            _file.MediaInfo.LanguageISO = "fr";

            BuildComicInfo(_file).Title.Should().Be("Chapter Title");
            BuildTag().Stories.Should().Equal("Chapter Title");
        }

        [Test]
        public void should_not_write_plain_title_of_unknown_language_into_file_of_known_language()
        {
            _file.Works.Value[0].Titles.Clear();
            _file.Works.Value[0].Title = "“章タイトル”";

            BuildComicInfo(_file).Title.Should().Be("Chapter 1");
        }

        [Test]
        public void should_write_plain_title_when_file_language_is_unknown()
        {
            _file.Works.Value[0].Titles.Clear();
            _file.Works.Value[0].Title = "“章タイトル”";
            _file.LanguageDetected = false;
            _file.MediaInfo.LanguageISO = null;

            BuildComicInfo(_file).Title.Should().Be("“章タイトル”");
        }

        [Test]
        public void should_write_selected_language_title_when_file_language_is_unknown()
        {
            _file.Languages = new List<Language> { Language.Original };
            _file.MediaInfo.LanguageISO = null;

            var comicInfo = BuildComicInfo(_file);

            comicInfo.Title.Should().Be("Alternate Chapter Title DE");
            comicInfo.LanguageISO.Should().BeNull();
        }

        [Test]
        public void should_not_trust_fallback_file_language()
        {
            _file.Languages = new List<Language> { Language.Japanese };
            _file.LanguageDetected = false;
            _file.MediaInfo.LanguageISO = null;

            var comicInfo = BuildComicInfo(_file);

            comicInfo.Title.Should().Be("Alternate Chapter Title DE");
            comicInfo.LanguageISO.Should().BeNull();
        }

        private ComicTag BuildTag()
        {
            var builder = Mocker.Resolve<IComicTagBuilder>();

            return builder.BuildTag(_file, builder.GetTagSeries(_file));
        }

        [Test]
        public void should_write_chapter_title_as_story()
        {
            BuildTag().Stories.Should().Equal("Chapter Title");
        }

        [Test]
        public void should_not_write_fallback_title_as_story()
        {
            _file.Languages = new List<Language> { Language.French };
            _file.MediaInfo.LanguageISO = "fr";

            BuildTag().Stories.Should().BeEmpty();
        }

        private static Work English(int id, WorkKind kind, decimal number, string title)
        {
            return new Work { Id = id, Kind = kind, Number = number, Title = title, Titles = new List<WorkTitle> { new() { Language = Language.English, Title = title } } };
        }

        private void GivenPrinted(Work parent, params Work[] extra)
        {
            _file.Series.Value.Id = 1;
            _file.Works = new List<Work> { parent };

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(1))
                  .Returns(new SeriesWorks
                  {
                      Works = new List<Work>
                      {
                          parent,
                          English(12, WorkKind.Chapter, 2, "Other Chapter Title"),
                          English(11, WorkKind.Chapter, 1, "Chapter Title"),
                          new() { Id = 13, Kind = WorkKind.Chapter, Number = 3, Title = "“1章タイトル”" },
                          English(14, WorkKind.Chapter, 4, "Chapter 4")
                      }.Concat(extra).ToList(),
                      Bindings = new[] { 12, 11, 13, 14 }.Concat(extra.Select(e => e.Id)).Select(c => new WorkBinding { ParentWorkId = parent.Id, ChildWorkId = c }).ToList()
                  });
        }

        [Test]
        public void should_write_titles_of_chapters_in_volume_as_stories()
        {
            GivenPrinted(English(10, WorkKind.Volume, 1, "Chapter Title"));

            var tag = BuildTag();

            tag.Stories.Should().Equal("Chapter Title", "Other Chapter Title");
            tag.CollectionTitle.Should().Be("Chapter Title");
        }

        [Test]
        public void should_write_titles_of_chapters_printed_in_magazine_issue_as_stories()
        {
            GivenPrinted(English(20, WorkKind.Magazine, 34, "Weekly Series Title Magazine 1997 #34"), English(15, WorkKind.PartialChapter, 5, "Third Chapter Title"));

            var tag = BuildTag();

            tag.Stories.Should().Equal("Chapter Title", "Other Chapter Title", "Third Chapter Title");
            tag.CollectionTitle.Should().BeNull();
        }

        [Test]
        public void should_not_write_placeholder_title_as_story()
        {
            _file.Works = new List<Work> { English(14, WorkKind.Chapter, 4, "Chapter 4") };

            BuildTag().Stories.Should().BeEmpty();
        }

        [Test]
        public void should_write_every_alternative_title_with_known_language()
        {
            _file.Series.Value.Id = 1;
            _file.Series.Value.Language = Language.English;

            Mocker.GetMock<IAlternativeTitleService>()
                  .Setup(s => s.GetAllTitlesForSeries(1))
                  .Returns(new List<AlternativeTitle>
                  {
                      new("Test Manga", AlternativeTitleType.Primary, Language.English),
                      new("Tesuto Manga", AlternativeTitleType.Romanized, Language.Japanese),
                      new("テストマンガ", AlternativeTitleType.Native, Language.Japanese),
                      new("Test Manga", AlternativeTitleType.Primary, Language.German),
                      new("Test Manga", AlternativeTitleType.Translation, Language.German),
                      new("Mystery", AlternativeTitleType.Translation, Language.Unknown)
                  });
            Mocker.GetMock<ISeriesTranslationService>()
                  .Setup(s => s.GetTranslations(1))
                  .Returns(new List<SeriesTranslation>
                  {
                      new() { Language = Language.English, Title = "Test Manga" },
                      new() { Language = Language.Japanese, Title = "Test Manga" },
                      new() { Language = Language.PortugueseBrazil, Title = "Test Manga" }
                  });

            BuildTag().AlternativeNames.Select(n => (n.Name, n.Language)).Should().Equal(
                ("Test Manga", "de"),
                ("Test Manga", "en"),
                ("Test Manga", "ja"),
                ("テストマンガ", "ja"),
                ("Tesuto Manga", "ja-Latn"),
                ("Test Manga", "pt-BR"));
        }

        [Test]
        public void should_keep_chapter_part_in_story()
        {
            _file.IsChapterPart = true;
            _file.ChapterPart = 1;
            _file.ChapterPartTotal = 3;

            BuildTag().Stories.Should().Equal("Chapter Title (Part 1 of 3)");
        }

        [Test]
        public void should_write_region_of_detected_language()
        {
            _file.Languages = new List<Language> { Language.PortugueseBrazil };
            _file.MediaInfo.LanguageISO = null;
            _file.Works.Value[0].Titles.Add(new WorkTitle { Language = Language.PortugueseBrazil, Title = "Alternate Chapter Title PT" });

            var comicInfo = BuildComicInfo(_file);

            comicInfo.LanguageISO.Should().Be("pt-BR");
            comicInfo.Title.Should().Be("Alternate Chapter Title PT");
        }

        [Test]
        public void should_not_write_title_of_another_language_when_detected_language_is_unsupported()
        {
            _file.Languages = new List<Language> { Language.Unknown };
            _file.MediaInfo.LanguageISO = "bn";

            var comicInfo = BuildComicInfo(_file);

            comicInfo.LanguageISO.Should().Be("bn");
            comicInfo.Title.Should().Be("Chapter 1");
        }

        [Test]
        public void should_keep_chapter_part_of_untitled_chapter_in_story()
        {
            _file.Languages = new List<Language> { Language.French };
            _file.MediaInfo.LanguageISO = "fr";
            _file.IsChapterPart = true;
            _file.ChapterPart = 1;
            _file.ChapterPartTotal = 3;

            BuildTag().Stories.Should().Equal("Chapter 1 (Part 1 of 3)");
        }
    }
}
