using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Comic.AlternativeTitles;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.ParserTests.ParsingServiceTests
{
    [TestFixture]
    public class GetWorksFixture : CoreTest<ParsingService>
    {
        private Series _series;
        private SeriesWorks _seriesWorks;
        private WorkCollection _jaVolumes;
        private WorkCollection _enVolumes;
        private WorkCollection _jaChapters;
        private WorkCollection _enChapters;
        private int _nextId;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1, Title = "Series" };
            _seriesWorks = new SeriesWorks();
            _nextId = 0;

            _jaVolumes = GivenCollection(WorkKind.Volume, "ja");
            _enVolumes = GivenCollection(WorkKind.Volume, "en");
            _jaChapters = GivenCollection(WorkKind.Chapter, "ja");
            _enChapters = GivenCollection(WorkKind.Chapter, "en");

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(_series.Id))
                  .Returns(_seriesWorks);
        }

        private WorkCollection GivenCollection(WorkKind kind, string language)
        {
            var collection = new WorkCollection { Id = ++_nextId, SeriesId = 1, Kind = kind, Language = language, ForeignCollectionId = Guid.NewGuid() };
            _seriesWorks.Collections.Add(collection);

            return collection;
        }

        private Work GivenWork(WorkCollection collection, decimal number, WorkCountType countType = WorkCountType.Main)
        {
            var work = new Work { Id = ++_nextId, SeriesId = 1, Kind = collection.Kind, Number = number, CountType = countType };
            _seriesWorks.Works.Add(work);
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = collection.Id, WorkId = work.Id });

            return work;
        }

        private Work GivenPartialChapter(Work chapter, decimal number)
        {
            var partial = GivenWork(_enChapters, number);
            partial.Kind = WorkKind.PartialChapter;
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = chapter.Id, ChildWorkId = partial.Id });

            return partial;
        }

        private static ParsedWorkInfo Chapters(params decimal[] numbers)
        {
            return new ParsedWorkInfo { SeriesTitle = "Series", ChapterNumbers = numbers, Languages = new List<Language> { Language.Unknown } };
        }

        private static ParsedWorkInfo Volume(int number, Language language)
        {
            return new ParsedWorkInfo { SeriesTitle = "Series", VolumeNumbers = [number], FullVolume = true, Languages = new List<Language> { language } };
        }

        private static ParsedWorkInfo VolumeTitle()
        {
            return new ParsedWorkInfo { SeriesTitle = "Series", VolumeNumbers = [], FullVolume = true, IsVolumeTitle = true, ChapterNumbers = [], AbsoluteChapterNumbers = [], Languages = new List<Language> { Language.Unknown } };
        }

        [Test]
        public void should_prefer_absolute_number_over_volume_relative_chapter()
        {
            GivenWork(_jaChapters, 5m);
            var absolute = GivenWork(_jaChapters, 105m);
            var info = Chapters(5m);
            info.AbsoluteChapterNumbers = new[] { 105m };

            Subject.GetWorks(info, _series).Should().Equal(absolute);
        }

        [Test]
        public void should_fall_back_to_chapter_number_when_absolute_number_is_unknown()
        {
            var chapter = GivenWork(_jaChapters, 5m);
            var info = Chapters(5m);
            info.AbsoluteChapterNumbers = new[] { 105m };

            Subject.GetWorks(info, _series).Should().Equal(chapter);
        }

        [Test]
        public void should_match_chapter_by_release_date()
        {
            GivenWork(_jaChapters, 1m).ReleaseDate = "2024-08-04";
            var chapter = GivenWork(_jaChapters, 2m);
            chapter.ReleaseDate = "2024-08-05";
            var info = Chapters();
            info.ReleaseDate = "2024-08-05";

            Subject.GetWorks(info, _series).Should().Equal(chapter);
        }

        [TestCase(2)]
        [TestCase(7)]
        [TestCase(14)]
        public void should_match_early_chronological_release_to_known_release_date(int days)
        {
            var releaseDate = DateTime.Today.AddDays(days).ToString(Work.RELEASE_DATE_FORMAT);
            var chapter = GivenWork(_jaChapters, 1m);
            chapter.ReleaseDate = releaseDate;
            var parsed = Parser.Parser.ParseTitle($"Weekly.Series.Series.{releaseDate}.Chapter.Title.Digital-MW");
            parsed.Should().NotBeNull();

            Subject.GetWorks(parsed, _series).Should().ContainSingle().Which.Should().Be(chapter);
        }

        [Test]
        public void should_not_match_early_chronological_release_without_matching_release_date()
        {
            GivenWork(_jaChapters, 1m).ReleaseDate = DateTime.Today.ToString(Work.RELEASE_DATE_FORMAT);
            var releaseDate = DateTime.Today.AddDays(7).ToString(Work.RELEASE_DATE_FORMAT);
            var parsed = Parser.Parser.ParseTitle($"Weekly.Series.Series.{releaseDate}.Chapter.Title.Digital-MW");
            parsed.Should().NotBeNull();

            Subject.GetWorks(parsed, _series).Should().BeEmpty();
        }

        [Test]
        public void should_not_guess_between_chapters_with_same_release_date()
        {
            GivenWork(_jaChapters, 1m).ReleaseDate = "2024-08-05";
            GivenWork(_jaChapters, 2m).ReleaseDate = "2024-08-05";
            var info = Chapters();
            info.ReleaseDate = "2024-08-05";

            Subject.GetWorks(info, _series).Should().BeEmpty();
        }

        [Test]
        public void should_match_release_date_in_release_language_edition()
        {
            GivenWork(_jaChapters, 2m).ReleaseDate = "2024-08-05";
            var english = GivenWork(_enChapters, 2m);
            english.ReleaseDate = "2024-08-05";
            var info = Chapters();
            info.ReleaseDate = "2024-08-05";
            info.Languages = new List<Language> { Language.English };

            Subject.GetWorks(info, _series).Should().Equal(english);
        }

        [Test]
        public void should_match_release_date_in_release_language_edition_when_numbers_differ()
        {
            GivenWork(_jaChapters, 10m).ReleaseDate = "2024-08-05";
            var english = GivenWork(_enChapters, 2m);
            english.ReleaseDate = "2024-08-05";
            var info = Chapters();
            info.ReleaseDate = "2024-08-05";
            info.Languages = new List<Language> { Language.English };

            Subject.GetWorks(info, _series).Should().Equal(english);
        }

        private RemoteWork MapForSearch(ParsedWorkInfo info, params Work[] searched)
        {
            _series.ForeignSeriesId = new Guid("00000000-0000-0000-0000-000000000010");
            _series.CleanTitle = "series";

            Mocker.GetMock<IAlternativeTitleService>()
                  .Setup(s => s.FindSeriesIdsByCleanTitles(It.IsAny<List<string>>()))
                  .Returns(new List<int>());

            var criteria = new SingleChapterSearchCriteria { Series = _series, SeriesWorks = _seriesWorks, Works = searched.ToList() };

            return Subject.Map(info, _series.ForeignSeriesId, criteria);
        }

        [Test]
        public void should_prefer_searched_work_over_selected_edition()
        {
            GivenWork(_jaChapters, 5m);
            var english = GivenWork(_enChapters, 5m);
            _series.SelectedCollectionId = _jaChapters.Id;

            var result = MapForSearch(Chapters(5m), english);

            result.Works.Should().Equal(english);
            result.ChapterRequested.Should().BeTrue();
        }

        [Test]
        public void should_not_prefer_searched_chapter_from_other_volume()
        {
            var first = GivenWork(_enChapters, 5m);
            first.VolumeNumber = 1;
            var second = GivenWork(_enChapters, 5m);
            second.VolumeNumber = 2;
            var info = Chapters(5m);
            info.VolumeNumbers = [2];

            MapForSearch(info, first).Works.Should().Equal(second);
        }

        [Test]
        public void should_not_prefer_searched_collected_volume_for_plain_release()
        {
            var deluxe = GivenCollection(WorkKind.Volume, "en");
            deluxe.EditionName = "Deluxe Edition";
            var regular = GivenWork(_enVolumes, 1m);
            var deluxeVolume = GivenWork(deluxe, 1m);

            MapForSearch(Volume(1, Language.English), deluxeVolume).Works.Should().Equal(regular);
        }

        [Test]
        public void should_prefer_searched_chapter_on_shared_release_date()
        {
            var first = GivenWork(_enChapters, 1m);
            first.ReleaseDate = "2015-09-07";
            GivenWork(_enChapters, 2m).ReleaseDate = "2015-09-07";
            var info = Chapters();
            info.ReleaseDate = "2015-09-07";
            _series.Ordering = Order.Chronological;

            MapForSearch(info, first).Works.Should().Equal(first);
        }

        [Test]
        public void should_match_release_date_in_selected_edition_of_same_language()
        {
            var otherEnglish = GivenCollection(WorkKind.Chapter, "en");
            GivenWork(otherEnglish, 10m).ReleaseDate = "2024-08-05";
            var english = GivenWork(_enChapters, 2m);
            english.ReleaseDate = "2024-08-05";
            _series.SelectedCollectionId = _enChapters.Id;
            var info = Chapters();
            info.ReleaseDate = "2024-08-05";
            info.Languages = new List<Language> { Language.English };

            Subject.GetWorks(info, _series).Should().Equal(english);
        }

        [Test]
        public void should_not_match_ambiguous_release_date_within_one_edition()
        {
            GivenWork(_enChapters, 2m).ReleaseDate = "2024-08-05";
            GivenWork(_enChapters, 3m).ReleaseDate = "2024-08-05";
            var info = Chapters();
            info.ReleaseDate = "2024-08-05";
            info.Languages = new List<Language> { Language.English };

            Subject.GetWorks(info, _series).Should().BeEmpty();
        }

        [Test]
        public void should_match_chapter_part_to_published_decimal_chapter()
        {
            GivenWork(_enChapters, 49.1m, WorkCountType.Extra);
            var part2 = GivenWork(_enChapters, 49.2m, WorkCountType.Extra);
            var info = Chapters(49m);
            info.IsChapterPart = true;
            info.IsDecimalChapterPart = true;
            info.ChapterPart = 2;

            Subject.GetWorks(info, _series).Should().Equal(part2);
            info.ChapterNumbers.Should().Equal(49m);
            info.IsChapterPart.Should().BeTrue();
        }

        [Test]
        public void should_match_decimal_partial_chapter()
        {
            var chapter = GivenWork(_enChapters, 180m);
            var partial = GivenPartialChapter(chapter, 180.1m);

            Subject.GetWorks(Chapters(180.1m), _series).Should().Equal(partial);
        }

        [Test]
        public void should_not_expand_chapter_range_into_partial_chapters()
        {
            var chapter180 = GivenWork(_enChapters, 180m);
            var chapter181 = GivenWork(_enChapters, 181m);
            GivenPartialChapter(chapter180, 180.1m);

            Subject.GetWorks(Chapters(180m, 181m), _series).Should().Equal(chapter180, chapter181);
        }

        [Test]
        public void should_match_chapter_part_to_partial_chapter()
        {
            var chapter = GivenWork(_enChapters, 180m);
            GivenPartialChapter(chapter, 180.1m);
            var part2 = GivenPartialChapter(chapter, 180.2m);
            var info = Chapters(180m);
            info.IsChapterPart = true;
            info.IsDecimalChapterPart = true;
            info.ChapterPart = 2;

            Subject.GetWorks(info, _series).Should().Equal(part2);
        }

        [Test]
        public void should_prefer_published_decimal_chapter_over_whole_chapter()
        {
            GivenWork(_enChapters, 700m);
            var decimalChapter = GivenWork(_enChapters, 700.1m);
            var info = Chapters(700m);
            info.IsChapterPart = true;
            info.IsDecimalChapterPart = true;
            info.ChapterPart = 1;

            Subject.GetWorks(info, _series).Should().Equal(decimalChapter);
            info.ChapterNumbers.Should().Equal(700m);
            info.IsChapterPart.Should().BeTrue();
        }

        [Test]
        public void should_prefer_searched_decimal_chapter_over_selected_edition()
        {
            GivenWork(_jaChapters, 700m);
            GivenWork(_jaChapters, 700.1m);
            var english = GivenWork(_enChapters, 700.1m);
            _series.SelectedCollectionId = _jaChapters.Id;
            var info = Chapters(700m);
            info.IsChapterPart = true;
            info.IsDecimalChapterPart = true;
            info.ChapterPart = 1;

            var result = MapForSearch(info, english);

            result.Works.Should().Equal(english);
            result.ChapterRequested.Should().BeTrue();
        }

        [Test]
        public void should_not_map_explicit_chapter_part_to_decimal_chapter()
        {
            GivenWork(_enChapters, 49.2m, WorkCountType.Extra);
            var info = Chapters(49m);
            info.IsChapterPart = true;
            info.ChapterPart = 2;
            info.ChapterPartTotal = 3;

            Subject.GetWorks(info, _series).Should().BeEmpty();
            info.IsChapterPart.Should().BeTrue();
        }

        [Test]
        public void should_keep_chapter_part_when_whole_chapter_exists()
        {
            var chapter = GivenWork(_enChapters, 49m);
            GivenWork(_enChapters, 49.2m, WorkCountType.Extra);
            var info = Chapters(49m);
            info.IsChapterPart = true;
            info.ChapterPart = 2;

            Subject.GetWorks(info, _series).Should().Equal(chapter);
            info.IsChapterPart.Should().BeTrue();
        }

        [Test]
        public void should_match_decimal_chapter()
        {
            GivenWork(_jaChapters, 7m);
            var chapter = GivenWork(_jaChapters, 7.5m);

            Subject.GetWorks(Chapters(7.5m), _series).Should().Equal(chapter);
        }

        [Test]
        public void should_include_decimal_main_chapters_but_not_extras_in_range()
        {
            var works = Enumerable.Range(1, 3).Select(n => GivenWork(_jaChapters, n)).ToList();
            var decimalChapter = GivenWork(_jaChapters, 2.5m);
            GivenWork(_jaChapters, 2.6m, WorkCountType.Extra);
            GivenWork(_jaChapters, 4m);

            Subject.GetWorks(Chapters(1, 2, 3), _series).Should().Equal(works[0], works[1], decimalChapter, works[2]);
        }

        [Test]
        public void should_prefer_chapter_in_release_language()
        {
            GivenWork(_jaChapters, 5m);
            var english = GivenWork(_enChapters, 5m);

            var info = Chapters(5m);
            info.Languages = new List<Language> { Language.English };

            Subject.GetWorks(info, _series).Should().Equal(english);
        }

        [Test]
        public void should_prefer_selected_collection_without_language()
        {
            GivenWork(_jaVolumes, 3m);
            var english = GivenWork(_enVolumes, 3m);
            _series.SelectedCollectionId = _enVolumes.Id;

            Subject.GetWorks(Volume(3, Language.Unknown), _series).Should().Equal(english);
        }

        [Test]
        public void should_prefer_release_language_over_selected_collection()
        {
            var japanese = GivenWork(_jaVolumes, 3m);
            GivenWork(_enVolumes, 3m);
            _jaVolumes.Monitored = true;
            _enVolumes.Monitored = true;
            _series.SelectedCollectionId = _enVolumes.Id;

            Subject.GetWorks(Volume(3, Language.Japanese), _series).Should().Equal(japanese);
        }

        [Test]
        public void should_prefer_chapter_over_volume_when_both_parsed()
        {
            GivenWork(_jaVolumes, 3m);
            var chapter = GivenWork(_jaChapters, 17m);

            var info = Chapters(17m);
            info.VolumeNumbers = [3];

            Subject.GetWorks(info, _series).Should().Equal(chapter);
        }

        [Test]
        public void should_prefer_chapter_in_parsed_volume_when_numbers_repeat()
        {
            var first = GivenWork(_jaChapters, 5m);
            first.VolumeNumber = 1;
            var second = GivenWork(_jaChapters, 5m);
            second.VolumeNumber = 2;

            var info = Chapters(5m);
            info.VolumeNumbers = [2];

            Subject.GetWorks(info, _series).Should().Equal(second);
        }

        [Test]
        public void should_ignore_mini_series_volume_when_mapping_chapters()
        {
            GivenWork(_jaVolumes, 1m);
            var chapters = Enumerable.Range(1, 4).Select(n => GivenWork(_jaChapters, n)).ToList();
            chapters.ForEach(c => c.VolumeNumber = 3);

            var info = Chapters(1m, 2m, 3m, 4m);
            info.VolumeNumbers = [1];
            info.IsMiniSeries = true;

            Subject.GetWorks(info, _series).Should().Equal(chapters);
        }

        [Test]
        public void should_not_match_volume_release_without_volume_works()
        {
            GivenWork(_jaChapters, 1m);

            Subject.GetWorks(Volume(1, Language.Japanese), _series).Should().BeEmpty();
        }

        private void Bind(Work parent, params Work[] children)
        {
            foreach (var child in children)
            {
                _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = parent.Id, ChildWorkId = child.Id });
            }
        }

        private static ParsedWorkInfo Volumes(params int[] numbers)
        {
            return new ParsedWorkInfo { SeriesTitle = "Series", VolumeNumbers = numbers.ToList(), FullVolume = true, Languages = new List<Language> { Language.Unknown } };
        }

        [Test]
        public void should_match_every_volume_of_a_range()
        {
            var volume1 = GivenWork(_enVolumes, 1);
            var volume2 = GivenWork(_enVolumes, 2);
            var volume3 = GivenWork(_enVolumes, 3);

            Subject.GetWorks(Volumes(1, 2, 3), _series).Should().Equal(volume1, volume2, volume3);
        }

        [Test]
        public void should_match_omnibus_covering_the_range()
        {
            var omnibusCollection = GivenCollection(WorkKind.Volume, "en");
            var chapter1 = GivenWork(_enChapters, 1);
            var chapter2 = GivenWork(_enChapters, 2);
            var volume1 = GivenWork(_enVolumes, 1);
            var volume2 = GivenWork(_enVolumes, 2);
            var omnibus = GivenWork(omnibusCollection, 10);
            Bind(volume1, chapter1);
            Bind(volume2, chapter2);
            Bind(omnibus, chapter1, chapter2);

            Subject.GetWorks(Volumes(1, 2), _series).Should().Equal(omnibus);
        }

        [Test]
        public void should_keep_volumes_of_monitored_edition_instead_of_omnibus()
        {
            var omnibusCollection = GivenCollection(WorkKind.Volume, "en");
            var chapter1 = GivenWork(_enChapters, 1);
            var chapter2 = GivenWork(_enChapters, 2);
            var volume1 = GivenWork(_enVolumes, 1);
            var volume2 = GivenWork(_enVolumes, 2);
            var omnibus = GivenWork(omnibusCollection, 10);
            Bind(volume1, chapter1);
            Bind(volume2, chapter2);
            Bind(omnibus, chapter1, chapter2);
            _enVolumes.Monitored = true;

            Subject.GetWorks(Volumes(1, 2), _series).Should().Equal(volume1, volume2);
        }

        [Test]
        public void should_keep_volumes_of_matching_edition_instead_of_omnibus()
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.EditionImportMode).Returns(EditionImportMode.MatchingEdition);
            var omnibusCollection = GivenCollection(WorkKind.Volume, "en");
            var chapter1 = GivenWork(_jaChapters, 1);
            var chapter2 = GivenWork(_jaChapters, 2);
            var volume1 = GivenWork(_jaVolumes, 1);
            var volume2 = GivenWork(_jaVolumes, 2);
            var omnibus = GivenWork(omnibusCollection, 10);
            Bind(volume1, chapter1);
            Bind(volume2, chapter2);
            Bind(omnibus, chapter1, chapter2);
            _series.SelectedCollectionId = omnibusCollection.Id;

            var info = Volumes(1, 2);
            info.Languages = new List<Language> { Language.Japanese };

            Subject.GetWorks(info, _series).Should().Equal(volume1, volume2);
        }

        [Test]
        public void should_match_regular_volume_in_indexer_language_for_colored_release_without_language()
        {
            _jaVolumes.EditionName = "Full Color Edition";
            GivenWork(_jaVolumes, 1);
            var english = GivenWork(_enVolumes, 1);

            var info = Volume(1, Language.Unknown);
            info.ColoredEdition = true;
            info.FallbackLanguage = Language.English;

            Subject.GetWorks(info, _series).Should().Equal(english);
        }

        [Test]
        public void should_not_match_colored_omnibus_for_plain_release()
        {
            var coloredCollection = GivenCollection(WorkKind.Volume, "en");
            coloredCollection.EditionName = "Full Color Edition";
            var chapter1 = GivenWork(_enChapters, 1);
            var chapter2 = GivenWork(_enChapters, 2);
            var volume1 = GivenWork(_enVolumes, 1);
            var volume2 = GivenWork(_enVolumes, 2);
            var coloredOmnibus = GivenWork(coloredCollection, 10);
            Bind(volume1, chapter1);
            Bind(volume2, chapter2);
            Bind(coloredOmnibus, chapter1, chapter2);

            Subject.GetWorks(Volumes(1, 2), _series).Should().Equal(volume1, volume2);
        }

        [Test]
        public void should_not_replace_colored_volumes_with_plain_omnibus()
        {
            var coloredCollection = GivenCollection(WorkKind.Volume, "en");
            coloredCollection.EditionName = "Full Color Edition";
            var omnibusCollection = GivenCollection(WorkKind.Volume, "en");
            var chapter1 = GivenWork(_enChapters, 1);
            var chapter2 = GivenWork(_enChapters, 2);
            var colored1 = GivenWork(coloredCollection, 1);
            var colored2 = GivenWork(coloredCollection, 2);
            var plainOmnibus = GivenWork(omnibusCollection, 10);
            Bind(colored1, chapter1);
            Bind(colored2, chapter2);
            Bind(plainOmnibus, chapter1, chapter2);

            var info = Volumes(1, 2);
            info.ColoredEdition = true;

            Subject.GetWorks(info, _series).Should().Equal(colored1, colored2);
        }

        [Test]
        public void should_prefer_colored_omnibus_for_colored_release()
        {
            var coloredCollection = GivenCollection(WorkKind.Volume, "en");
            coloredCollection.EditionName = "Full Color Edition";
            var omnibusCollection = GivenCollection(WorkKind.Volume, "en");
            var chapter1 = GivenWork(_enChapters, 1);
            var chapter2 = GivenWork(_enChapters, 2);
            var volume1 = GivenWork(_enVolumes, 1);
            var volume2 = GivenWork(_enVolumes, 2);
            var plainOmnibus = GivenWork(omnibusCollection, 10);
            var coloredOmnibus = GivenWork(coloredCollection, 10);
            Bind(volume1, chapter1);
            Bind(volume2, chapter2);
            Bind(plainOmnibus, chapter1, chapter2);
            Bind(coloredOmnibus, chapter1, chapter2);
            _series.SelectedCollectionId = omnibusCollection.Id;

            var info = Volumes(1, 2);
            info.ColoredEdition = true;

            Subject.GetWorks(info, _series).Should().Equal(coloredOmnibus);
        }

        [Test]
        public void should_map_volume_pack_with_loose_chapters()
        {
            var chapter1 = GivenWork(_enChapters, 1);
            var chapter2 = GivenWork(_enChapters, 2);
            var chapter3 = GivenWork(_enChapters, 3);
            var chapter4 = GivenWork(_enChapters, 4);
            var volume1 = GivenWork(_enVolumes, 1);
            Bind(volume1, chapter1, chapter2);

            var info = Volume(1, Language.English);
            info.PackChapterNumbers = [2, 3, 4, 5];

            Subject.GetWorks(info, _series).Should().Equal(volume1, chapter3, chapter4);
        }

        [Test]
        public void should_keep_volumes_when_no_pack_chapter_is_known()
        {
            var chapter1 = GivenWork(_enChapters, 1);
            var volume1 = GivenWork(_enVolumes, 1);
            Bind(volume1, chapter1);

            var info = Volume(1, Language.English);
            info.PackChapterNumbers = [10, 11];

            Subject.GetWorks(info, _series).Should().Equal(volume1);
        }

        [Test]
        public void should_map_main_decimal_chapters_inside_pack_span()
        {
            var volume1 = GivenWork(_enVolumes, 1);
            var chapter5 = GivenWork(_enChapters, 5);
            var chapter6 = GivenWork(_enChapters, 6);
            GivenWork(_enChapters, 6.5m, WorkCountType.Extra);
            var chapter7 = GivenWork(_enChapters, 7);
            var chapter73 = GivenWork(_enChapters, 7.3m);
            var chapter76 = GivenWork(_enChapters, 7.6m);

            var info = Volume(1, Language.English);
            info.PackChapterNumbers = [5, 6, 7, 7.6m];

            Subject.GetWorks(info, _series).Should().Equal(volume1, chapter5, chapter6, chapter7, chapter73, chapter76);
        }

        [Test]
        public void should_prefer_searched_pack_chapter_outside_pack_volumes()
        {
            GivenWork(_jaVolumes, 1);
            GivenWork(_jaChapters, 150m).VolumeNumber = 18;
            var english = GivenWork(_enChapters, 150m);
            english.VolumeNumber = 18;

            var info = Volume(1, Language.Japanese);
            info.PackChapterNumbers = [150];

            MapForSearch(info, english).Works.Should().Contain(english);
        }

        [Test]
        public void should_match_nothing_when_range_is_not_fully_known()
        {
            GivenWork(_enVolumes, 1);

            Subject.GetWorks(Volumes(1, 2), _series).Should().BeEmpty();
        }

        [Test]
        public void should_not_match_omnibus_when_a_volume_has_no_chapters()
        {
            var omnibusCollection = GivenCollection(WorkKind.Volume, "en");
            var chapter1 = GivenWork(_enChapters, 1);
            var volume1 = GivenWork(_enVolumes, 1);
            var volume2 = GivenWork(_enVolumes, 2);
            var omnibus = GivenWork(omnibusCollection, 10);
            Bind(volume1, chapter1);
            Bind(omnibus, chapter1);

            Subject.GetWorks(Volumes(1, 2), _series).Should().Equal(volume1, volume2);
        }

        [Test]
        public void should_map_numberless_release_to_one_shot_volume()
        {
            _series.SeriesType = SeriesType.OneShot;
            GivenWork(_jaChapters, 1m);
            var volume = GivenWork(_jaVolumes, 1m);

            Subject.GetWorks(VolumeTitle(), _series).Should().Equal(volume);
        }

        [Test]
        public void should_map_numberless_file_with_embedded_number_to_one_shot_volume()
        {
            _series.SeriesType = SeriesType.OneShot;
            var volume = GivenWork(_jaVolumes, 1m);
            var info = VolumeTitle();
            info.ChapterNumbers = [1m];

            Subject.GetWorks(info, _series).Should().Equal(volume);
        }

        [Test]
        public void should_map_numberless_file_with_embedded_partial_number_to_partial_chapter()
        {
            _series.SeriesType = SeriesType.OneShot;
            var chapter = GivenWork(_enChapters, 1m);
            var partial = GivenPartialChapter(chapter, 1.1m);
            var info = VolumeTitle();
            info.ChapterNumbers = [1.1m];

            Subject.GetWorks(info, _series).Should().Equal(partial);
        }

        [Test]
        public void should_map_colored_numberless_release_to_colored_one_shot_volume()
        {
            _series.SeriesType = SeriesType.OneShot;
            var coloredCollection = GivenCollection(WorkKind.Volume, "en");
            coloredCollection.EditionName = "Full Color Edition";
            GivenWork(_enVolumes, 1m);
            var colored = GivenWork(coloredCollection, 1m);
            var info = VolumeTitle();
            info.ColoredEdition = true;

            Subject.GetWorks(info, _series).Should().Equal(colored);
        }

        [Test]
        public void should_map_title_matched_work_by_id()
        {
            GivenWork(_jaChapters, 1m);
            var extra = GivenWork(_jaChapters, 0m, WorkCountType.Extra);
            extra.Number = null;
            var info = Chapters();
            info.WorkId = extra.Id;

            Subject.GetWorks(info, _series).Should().Equal(extra);
        }

        [Test]
        public void should_pick_edition_of_title_matched_work()
        {
            var coloredCollection = GivenCollection(WorkKind.Volume, "en");
            coloredCollection.EditionName = "Full Color Edition";
            var plain = GivenWork(_enVolumes, 0m, WorkCountType.Extra);
            var colored = GivenWork(coloredCollection, 0m, WorkCountType.Extra);
            plain.Number = null;
            colored.Number = null;
            plain.Title = "Origins";
            colored.Title = "Origins";
            var info = Volume(1, Language.English);
            info.VolumeNumbers = [];
            info.WorkId = plain.Id;
            info.ColoredEdition = true;

            Subject.GetWorks(info, _series).Should().Equal(colored);
        }

        [Test]
        public void should_map_numberless_release_to_one_shot_chapter()
        {
            _series.SeriesType = SeriesType.OneShot;
            var chapter = GivenWork(_jaChapters, 1m);
            GivenWork(_jaChapters, 1.5m, WorkCountType.Extra);

            Subject.GetWorks(VolumeTitle(), _series).Should().Equal(chapter);
        }

        [Test]
        public void should_map_collected_edition_release_to_collected_volume()
        {
            var deluxe = GivenCollection(WorkKind.Volume, "en");
            deluxe.EditionName = "Deluxe Edition";
            GivenWork(_enVolumes, 1m);
            var deluxeVolume = GivenWork(deluxe, 1m);

            var info = Volume(1, Language.English);
            info.CollectedEdition = true;

            Subject.GetWorks(info, _series).Should().Equal(deluxeVolume);
        }

        [Test]
        public void should_not_map_plain_release_to_collected_volume()
        {
            var deluxe = GivenCollection(WorkKind.Volume, "en");
            deluxe.EditionName = "Deluxe Edition";
            var regular = GivenWork(_enVolumes, 1m);
            GivenWork(deluxe, 1m);
            _series.SelectedCollectionId = deluxe.Id;

            Subject.GetWorks(Volume(1, Language.English), _series).Should().Equal(regular);
        }

        [Test]
        public void should_not_map_plain_release_when_only_collected_volume_exists()
        {
            var deluxe = GivenCollection(WorkKind.Volume, "en");
            deluxe.EditionName = "Deluxe Edition";
            GivenWork(deluxe, 1m);

            Subject.GetWorks(Volume(1, Language.English), _series).Should().BeEmpty();
        }

        [Test]
        public void should_not_map_collected_edition_release_without_collected_volume()
        {
            GivenWork(_enVolumes, 1m);

            var info = Volume(1, Language.English);
            info.CollectedEdition = true;

            Subject.GetWorks(info, _series).Should().BeEmpty();
        }

        [Test]
        public void should_map_colored_release_to_colored_volume()
        {
            var colored = GivenCollection(WorkKind.Volume, "en");
            colored.EditionName = "Full Color Edition";
            GivenWork(_enVolumes, 1m);
            var coloredVolume = GivenWork(colored, 1m);

            var info = Volume(1, Language.English);
            info.ColoredEdition = true;

            Subject.GetWorks(info, _series).Should().Equal(coloredVolume);
        }

        [Test]
        public void should_map_colored_release_to_regular_volume_in_release_language()
        {
            var colored = GivenCollection(WorkKind.Volume, "ja");
            colored.EditionName = "Full Color Edition";
            var regular = GivenWork(_enVolumes, 1m);
            GivenWork(colored, 1m);

            var info = Volume(1, Language.English);
            info.ColoredEdition = true;

            Subject.GetWorks(info, _series).Should().Equal(regular);
        }

        [Test]
        public void should_map_colored_release_without_language_to_colored_volume()
        {
            var colored = GivenCollection(WorkKind.Volume, "ja");
            colored.EditionName = "Full Color Edition";
            GivenWork(_enVolumes, 1m);
            var coloredVolume = GivenWork(colored, 1m);

            var info = Volume(1, Language.Unknown);
            info.ColoredEdition = true;

            Subject.GetWorks(info, _series).Should().Equal(coloredVolume);
        }

        [Test]
        public void should_not_map_plain_release_to_colored_volume()
        {
            var colored = GivenCollection(WorkKind.Volume, "en");
            colored.EditionName = "Full Color Edition";
            var regular = GivenWork(_enVolumes, 1m);
            GivenWork(colored, 1m);
            _series.SelectedCollectionId = colored.Id;

            Subject.GetWorks(Volume(1, Language.English), _series).Should().Equal(regular);
        }

        [Test]
        public void should_map_colored_release_to_regular_volume_without_colored_edition()
        {
            var regular = GivenWork(_enVolumes, 1m);

            var info = Volume(1, Language.English);
            info.ColoredEdition = true;

            Subject.GetWorks(info, _series).Should().Equal(regular);
        }

        [Test]
        public void should_not_map_numberless_release_when_one_shot_has_several_works()
        {
            _series.SeriesType = SeriesType.OneShot;
            GivenWork(_jaChapters, 1m);
            GivenWork(_jaChapters, 2m);

            Subject.GetWorks(VolumeTitle(), _series).Should().BeEmpty();
        }

        [Test]
        public void should_not_map_numberless_release_when_not_one_shot()
        {
            GivenWork(_jaVolumes, 1m);

            Subject.GetWorks(VolumeTitle(), _series).Should().BeEmpty();
        }

        private Work GivenLabelledWork(WorkCollection collection, decimal? position, string label)
        {
            var work = GivenWork(collection, 0);
            work.Number = position;
            work.NumberLabel = label;

            return work;
        }

        private List<Work> GivenRenumberedRun()
        {
            var run = Enumerable.Range(1, 22).Select(n => GivenLabelledWork(_enChapters, n, n.ToString())).ToList();
            run.Add(GivenLabelledWork(_enChapters, 23, "1.MU"));
            run.AddRange(Enumerable.Range(23, 3).Select(n => GivenLabelledWork(_enChapters, n + 1, n.ToString())));

            return run;
        }

        [Test]
        public void should_match_issue_by_label_in_renumbered_run()
        {
            var run = GivenRenumberedRun();

            Subject.GetWorks(Chapters(23), _series).Should().Equal(run.Single(w => w.NumberLabel == "23"));
        }

        [Test]
        public void should_match_issue_range_by_label_in_renumbered_run()
        {
            var run = GivenRenumberedRun();

            Subject.GetWorks(Chapters(22, 23, 24), _series).Select(w => w.NumberLabel).Should().Equal("22", "23", "24");
        }

        [Test]
        public void should_not_match_plain_number_to_non_numeric_label()
        {
            GivenLabelledWork(_jaChapters, 5.5m, "Bonus");

            Subject.GetWorks(Chapters(5.5m), _series).Should().BeEmpty();
        }

        [Test]
        public void should_match_negative_issue_label()
        {
            var negative = GivenLabelledWork(_enChapters, 1, "-1");
            GivenLabelledWork(_enChapters, 2, "1");

            Subject.GetWorks(Chapters(-1), _series).Should().Equal(negative);
        }

        [Test]
        public void should_match_volume_by_label()
        {
            GivenLabelledWork(_jaVolumes, 3, "2.5");
            var volume = GivenLabelledWork(_jaVolumes, 4, "3");

            Subject.GetWorks(Volume(3, Language.Unknown), _series).Should().Equal(volume);
        }

        private static ParsedWorkInfo Label(string label)
        {
            return new ParsedWorkInfo { SeriesTitle = "Series", IssueLabel = label, Languages = new List<Language> { Language.Unknown } };
        }

        [TestCase("1.MU", "1.MU")]
        [TestCase("1.mu", "1.MU")]
        [TestCase("078.BEY", "78.BEY")]
        [TestCase("1 MU", "1.MU")]
        [TestCase("Alpha", "alpha")]
        [TestCase("B01", "B1")]
        [TestCase("007B", "7B")]
        [TestCase("½", "½")]
        [TestCase("½", "1/2")]
        [TestCase("1/2", "½")]
        public void should_match_issue_label(string parsed, string label)
        {
            GivenLabelledWork(_enChapters, 1, "1");
            var labelled = GivenLabelledWork(_enChapters, 23, label);

            Subject.GetWorks(Label(parsed), _series).Should().Equal(labelled);
        }

        [Test]
        public void should_not_match_issue_label_to_plain_number()
        {
            GivenWork(_enChapters, 1);

            Subject.GetWorks(Label("1.MU"), _series).Should().BeEmpty();
        }

        [Test]
        public void should_match_volume_label_only_to_volumes()
        {
            GivenLabelledWork(_jaChapters, 5, "Bonus");
            var volume = GivenLabelledWork(_jaVolumes, 5, "Bonus");
            var info = Label("Bonus");
            info.FullVolume = true;

            Subject.GetWorks(info, _series).Should().Equal(volume);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void should_pick_labelled_volume_of_matching_edition(bool colored)
        {
            var coloredCollection = GivenCollection(WorkKind.Volume, "ja");
            coloredCollection.EditionName = "Full Color Edition";
            var plain = GivenLabelledWork(_jaVolumes, 5, "Bonus");
            var coloredVolume = GivenLabelledWork(coloredCollection, 5, "Bonus");
            var info = Label("Bonus");
            info.FullVolume = true;
            info.ColoredEdition = colored;

            Subject.GetWorks(info, _series).Should().Equal(colored ? coloredVolume : plain);
        }

        [Test]
        public void should_not_prefer_searched_label_from_other_volume()
        {
            var first = GivenLabelledWork(_enChapters, 5, "Bonus");
            first.VolumeNumber = 1;
            var second = GivenLabelledWork(_jaChapters, 5, "Bonus");
            second.VolumeNumber = 2;
            var info = Label("Bonus");
            info.VolumeNumbers = [2];

            MapForSearch(info, first).Works.Should().Equal(second);
        }

        [Test]
        public void should_not_return_duplicate_works_when_volume_numbers_resolve_to_the_same_volume()
        {
            var volume = GivenWork(_enVolumes, 2);
            var info = Volume(2, Language.English);
            info.VolumeNumbers = [2, 2];

            Subject.GetWorks(info, _series).Should().Equal(volume);
        }
    }
}
