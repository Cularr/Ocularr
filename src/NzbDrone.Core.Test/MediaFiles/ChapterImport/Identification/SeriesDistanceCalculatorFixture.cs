using System;
using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.ChapterImport.Identification;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport.Identification
{
    [TestFixture]
    public class SeriesDistanceCalculatorFixture : TestBase
    {
        private Series _series;
        private CandidateSeries _candidate;

        [SetUp]
        public void Setup()
        {
            _series = new Series
            {
                Id = 1,
                Title = "A Centaur's Life",
                OriginalTitle = "Centaur no Nayami",
                Year = 2011,
                FirstReleased = new DateTime(2011, 1, 1),
                LastReleased = new DateTime(2023, 1, 1),
                OriginalLanguage = Language.Japanese,
                Creators = new List<Creator> { new Creator { Name = "Kei Murayama" } },
                Publishers = new List<SeriesPublisher> { new SeriesPublisher { Name = "Seven Seas" } }
            };

            _candidate = new CandidateSeries(_series)
            {
                Links = new List<ExternalLink> { new ExternalLink { Name = "MangaDex", ExternalId = "abc" } },
                Languages = new List<Language> { Language.Japanese, Language.English }
            };
        }

        private static LocalWorkEvidence File(string name)
        {
            return new LocalWorkEvidence { Path = "/downloads/" + name, FileInfo = Parser.Parser.ParsePath(name) };
        }

        private Distance SeriesDistance(params LocalWorkEvidence[] files)
        {
            return SeriesDistanceCalculator.SeriesDistance(files, _candidate);
        }

        [Test]
        public void should_match_link_id()
        {
            var file = File("Centaur 01.cbz");
            file.Links.Add(new ExternalLink { Name = "MangaDex", ExternalId = "abc" });

            SeriesDistance(file).Penalties["series_id"].Should().Equal(0.0);
        }

        [Test]
        public void should_penalise_other_id_of_same_source()
        {
            var file = File("Centaur 01.cbz");
            file.Links.Add(new ExternalLink { Name = "MangaDex", ExternalId = "xyz" });

            SeriesDistance(file).Penalties["series_id"].Should().Equal(1.0);
        }

        [Test]
        public void should_prefer_file_ids_over_folder_ids()
        {
            var file = File("Centaur 01.cbz");
            file.Links.Add(new ExternalLink { Name = "MangaDex", ExternalId = "xyz" });
            file.FolderLinks.Add(new ExternalLink { Name = "MangaDex", ExternalId = "abc" });

            SeriesDistance(file).Penalties["series_id"].Should().Equal(1.0);
        }

        [Test]
        public void should_not_add_id_key_for_unknown_source()
        {
            var file = File("Centaur 01.cbz");
            file.Links.Add(new ExternalLink { Name = "ComicVine", ExternalId = "1" });

            SeriesDistance(file).Penalties.Should().NotContainKey("series_id");
        }

        [Test]
        public void should_score_isbn_match_as_id_match()
        {
            _candidate.IsbnMatch = true;

            SeriesDistance(File("Centaur 01.cbz")).Penalties["series_id"].Should().Equal(0.0);
        }

        [Test]
        public void should_match_title_against_original_title()
        {
            var file = File("x.cbz");
            file.SeriesTitle = "Centaur no Nayami";

            SeriesDistance(file).Penalties["title"].Should().Equal(0.0);
        }

        [Test]
        public void should_use_parsed_title_without_tags()
        {
            SeriesDistance(File("A Centaur's Life v01.cbz")).Penalties["title"].Should().Equal(0.0);
        }

        [Test]
        public void should_ignore_folder_title_when_tags_exist()
        {
            var file = File("x.cbz");
            file.SeriesTitle = "Monster Musume";
            file.FolderTitle = "A Centaur's Life";

            SeriesDistance(file).Penalties["title"][0].Should().BeGreaterThan(0.3);
        }

        [Test]
        public void should_use_folder_title_without_tags()
        {
            var file = new LocalWorkEvidence { Path = "/x/001.cbz", FolderTitle = "A Centaur's Life" };

            SeriesDistance(file).Penalties["title"].Should().Equal(0.0);
        }

        [Test]
        public void should_ignore_folder_title_when_file_name_has_title()
        {
            var file = File("Monster Musume 001.cbz");
            file.FolderTitle = "A Centaur's Life";

            SeriesDistance(file).Penalties["title"][0].Should().BeGreaterThan(0.3);
        }

        [Test]
        public void should_match_any_parsed_title_component()
        {
            _series.Title = "Attack on Titan";
            _candidate = new CandidateSeries(_series);

            SeriesDistance(File("Shingeki no Kyojin (Attack on Titan) v01.cbz")).Penalties["title"].Should().Equal(0.0);
        }

        [Test]
        public void should_not_penalise_issue_url_on_series_host()
        {
            _candidate.Links.Add(new ExternalLink { Name = "ComicVine", Url = "https://comicvine.gamespot.com/saga/4050-43561/" });
            var file = File("Centaur 01.cbz");
            file.Links.Add(new ExternalLink { Url = "https://comicvine.gamespot.com/saga-1/4000-329427/" });

            SeriesDistance(file).Penalties.Should().NotContainKey("series_id");
        }

        [Test]
        public void should_score_creators_share()
        {
            var file = File("A Centaur's Life v01.cbz");
            file.Creators = new List<string> { "Kei Murayama", "Somebody Else" };

            SeriesDistance(file).Penalties["creators"].Should().Equal(0.5);
        }

        [Test]
        public void should_match_publisher_or_imprint()
        {
            var file = File("A Centaur's Life v01.cbz");
            file.Publisher = "Ghost Ship";
            file.Imprint = "Seven Seas";

            SeriesDistance(file).Penalties["publisher"].Should().Equal(0.0);

            file.Imprint = null;
            SeriesDistance(file).Penalties["publisher"].Should().Equal(1.0);
        }

        [Test]
        public void should_score_release_year_inside_run_as_zero()
        {
            var file = File("A Centaur's Life v05.cbz");
            file.Year = 2015;

            SeriesDistance(file).Penalties["year"].Should().Equal(0.0);
        }

        [TestCase(2016, false)]
        [TestCase(2018, true)]
        [TestCase(2020, false)]
        public void should_match_release_year_of_first_volume_with_start_of_edition(int start, bool expected)
        {
            var file = File("Demon Slayer - Kimetsu no Yaiba v01 (2018).cbz");
            file.Year = 2018;
            _series.Year = start;
            _series.FirstReleased = new DateTime(start, 1, 1);
            _series.LastReleased = new DateTime(2024, 1, 1);

            SeriesDistance(file).Penalties["year"].Should().Equal(expected ? 0.0 : 0.2);
        }

        [Test]
        public void should_prefer_closer_edition_start_for_first_volume_of_recent_release()
        {
            var year = DateTime.UtcNow.Year;
            var file = File("Series v01.cbz");
            file.Year = year - 1;

            double Penalty(int start)
            {
                _series.Year = start;
                _series.FirstReleased = new DateTime(start, 1, 1);
                _series.LastReleased = null;

                return SeriesDistance(file).Penalties["year"][0];
            }

            Penalty(year).Should().BeLessThan(Penalty(year - 3));
        }

        [Test]
        public void should_use_tagged_first_volume_when_file_name_has_no_number()
        {
            var file = File("Saga - The First Collection.cbz");
            file.FileInfo = Parser.Parser.ParseVolumeTitle("Saga - The First Collection.cbz");
            file.Year = 2018;
            file.Volume = 1;

            file.FileInfo.Should().NotBeNull();
            _series.Year = 2016;
            _series.FirstReleased = new DateTime(2016, 1, 1);
            _series.LastReleased = new DateTime(2024, 1, 1);

            SeriesDistance(file).Penalties["year"][0].Should().BeGreaterThan(0);
        }

        [Test]
        public void should_not_treat_first_chapter_of_tagged_later_volume_as_first_work()
        {
            var file = File("Saga c01 (2020).cbz");
            file.Year = 2020;
            file.Volume = 2;
            _series.Year = 2018;
            _series.FirstReleased = new DateTime(2018, 1, 1);
            _series.LastReleased = new DateTime(2024, 1, 1);

            SeriesDistance(file).Penalties["year"].Should().Equal(0.0);
        }

        [Test]
        public void should_not_treat_later_chapter_of_first_volume_as_first_work()
        {
            var file = File("Demon Slayer - Kimetsu no Yaiba v01 c10 (2020).cbz");
            file.Year = 2020;
            _series.Year = 2018;
            _series.FirstReleased = new DateTime(2018, 1, 1);
            _series.LastReleased = new DateTime(2024, 1, 1);

            file.FileInfo.ChapterNumbers.Should().Equal(10m);
            SeriesDistance(file).Penalties["year"].Should().Equal(0.0);
        }

        [Test]
        public void should_use_release_year_of_first_volume_when_later_volumes_come_first()
        {
            var later = File("Demon Slayer - Kimetsu no Yaiba v05 (2022).cbz");
            later.Year = 2022;
            var first = File("Demon Slayer - Kimetsu no Yaiba v01 (2018).cbz");
            first.Year = 2018;
            _series.Year = 2016;
            _series.FirstReleased = new DateTime(2016, 1, 1);
            _series.LastReleased = new DateTime(2024, 1, 1);

            SeriesDistance(later, first).Penalties["year"][0].Should().BeGreaterThan(0);
        }

        [Test]
        public void should_match_release_year_of_first_absolute_chapter_with_start_of_edition()
        {
            var file = File("Demon Slayer - Kimetsu no Yaiba 001 (2018).cbz");
            file.Year = 2018;
            _series.Year = 2016;
            _series.FirstReleased = new DateTime(2016, 1, 1);
            _series.LastReleased = new DateTime(2024, 1, 1);

            file.FileInfo.AbsoluteChapterNumbers.Should().Equal(1m);
            SeriesDistance(file).Penalties["year"][0].Should().BeGreaterThan(0);
        }

        [Test]
        public void should_score_release_year_of_later_volume_inside_run_as_zero()
        {
            var file = File("Demon Slayer - Kimetsu no Yaiba v10 (2020).cbz");
            file.Year = 2020;
            _series.Year = 2016;
            _series.FirstReleased = new DateTime(2016, 1, 1);
            _series.LastReleased = new DateTime(2024, 1, 1);

            SeriesDistance(file).Penalties["year"].Should().Equal(0.0);
        }

        [Test]
        public void should_penalise_start_year_of_reboot()
        {
            var file = File("x.cbz");
            file.SeriesTitle = "A Centaur's Life";
            file.SeriesStartYear = 2024;

            SeriesDistance(file).Penalties["year"][0].Should().BeGreaterThan(0.5);
        }

        [Test]
        public void should_not_add_language_key_for_untagged_files()
        {
            SeriesDistance(File("A Centaur's Life v01.cbz")).Penalties.Should().NotContainKey("language");
        }

        [Test]
        public void should_match_collection_language()
        {
            var file = File("A Centaur's Life v01.cbz");
            file.Sources = EvidenceSources.Tags;
            file.Language = "en";

            SeriesDistance(file).Penalties["language"].Should().Equal(0.0);

            file.Language = "fr";
            SeriesDistance(file).Penalties["language"].Should().Equal(1.0);
        }

        [Test]
        public void should_add_unmatched_works_for_unmapped_files()
        {
            var mapped = File("A Centaur's Life v01.cbz");
            var unmapped = File("A Centaur's Life v99.cbz");

            _candidate.MappedWorks = new Dictionary<string, List<Work>>
            {
                { mapped.Path, new List<Work> { new Work { VolumeNumber = 1 } } }
            };

            var distance = SeriesDistance(mapped, unmapped);

            distance.Penalties.Should().NotContainKey("works");
            distance.Penalties["unmatched_works"].Should().Equal(0.5);
        }

        [Test]
        public void should_weigh_works_once_whatever_the_batch_size()
        {
            var files = new[] { File("A Centaur's Life v01.cbz"), File("A Centaur's Life v02.cbz"), File("A Centaur's Life v03.cbz") };
            files[0].PageCount = 180;
            files[1].PageCount = 180;

            _candidate.MappedWorks = new Dictionary<string, List<Work>>
            {
                { files[0].Path, new List<Work> { new Work { VolumeNumber = 1, PageCount = 180 } } },
                { files[1].Path, new List<Work> { new Work { VolumeNumber = 2, PageCount = 96 } } },
                { files[2].Path, new List<Work> { new Work { VolumeNumber = 3 } } }
            };

            SeriesDistance(files).Penalties["works"].Should().ContainSingle().Which.Should().BeApproximately(0.5, 0.0001);
        }

        [Test]
        public void should_compare_tag_volume_of_absolute_chapter_with_chapter_number()
        {
            var file = File("One Piece Ch.1000.cbz");
            file.Volume = 96;
            file.Number = "1000";

            SeriesDistanceCalculator.WorkDistance(file, new List<Work> { new Work { Number = 1000, VolumeNumber = 96 } }).Penalties["work_number"].Should().Equal(0.0);
        }

        [Test]
        public void should_compare_page_count_of_published_decimal_label()
        {
            var file = File("A Centaur's Life v01 Ch49.2.cbz");
            file.PageCount = 20;

            SeriesDistanceCalculator.WorkDistance(file, new List<Work> { new Work { Number = 49, NumberLabel = "49.2", PageCount = 20 } }).Penalties["page_count"].Should().Equal(0.0);
        }

        [TestCase(182, 180, 0.0)]
        [TestCase(185, 180, 0.0)]
        [TestCase(96, 180, 1.0)]
        public void should_apply_page_count_grace(int local, int stored, double expected)
        {
            var file = File("A Centaur's Life v01.cbz");
            file.PageCount = local;

            var distance = SeriesDistanceCalculator.WorkDistance(file, new List<Work> { new Work { VolumeNumber = 1, PageCount = stored } });

            distance.Penalties["page_count"].Should().Equal(expected);
        }

        [Test]
        public void should_not_compare_page_count_of_split_part_with_whole_work()
        {
            var file = File("A Centaur's Life Ch.001.Part.1.of.2.cbz");
            file.PageCount = 20;

            file.FileInfo.IsSplitChapter.Should().BeTrue();
            SeriesDistanceCalculator.WorkDistance(file, new List<Work> { new Work { PageCount = 40 } }).Penalties.Should().NotContainKey("page_count");
        }

        [Test]
        public void should_sum_page_counts_of_multi_work_files()
        {
            var file = File("A Centaur's Life v01.cbz");
            file.PageCount = 60;

            var distance = SeriesDistanceCalculator.WorkDistance(file, new List<Work> { new Work { PageCount = 30 }, new Work { PageCount = 31 } });

            distance.Penalties["page_count"].Should().Equal(0.0);
        }

        [Test]
        public void should_not_add_page_count_without_stored_count()
        {
            var file = File("A Centaur's Life v01.cbz");
            file.PageCount = 60;

            SeriesDistanceCalculator.WorkDistance(file, new List<Work> { new Work() }).Penalties.Should().NotContainKey("page_count");
        }

        [Test]
        public void should_ignore_unknown_tag_volume()
        {
            var file = File("A Centaur's Life v01.cbz");
            file.Volume = -1;

            SeriesDistanceCalculator.WorkDistance(file, new List<Work> { new Work { VolumeNumber = 1 } }).Penalties.Should().NotContainKey("work_number");
        }

        [Test]
        public void should_compare_page_count_of_published_decimal_chapter()
        {
            var file = File("A Centaur's Life v01 Ch49.2.cbz");
            file.PageCount = 20;

            file.FileInfo.IsSplitChapter.Should().BeTrue();
            SeriesDistanceCalculator.WorkDistance(file, new List<Work> { new Work { Number = 49.2m, PageCount = 20 } }).Penalties["page_count"].Should().Equal(0.0);
        }

        [Test]
        public void should_penalise_tag_number_disagreeing_with_file_name()
        {
            var file = File("A Centaur's Life v01.cbz");
            file.Volume = 2;

            SeriesDistanceCalculator.WorkDistance(file, new List<Work> { new Work { VolumeNumber = 1 } }).Penalties["work_number"].Should().Equal(1.0);
        }

        [Test]
        public void should_accept_decimal_tag_number_of_split_chapter()
        {
            var file = File("A Centaur's Life v01 Ch12.1.cbz");
            file.Number = "12.1";

            SeriesDistanceCalculator.WorkDistance(file, new List<Work> { new Work { Number = 12 } }).Penalties["work_number"].Should().Equal(0.0);
        }

        [Test]
        public void should_compare_real_work_titles_only()
        {
            var file = File("Saga 001.cbz");
            file.WorkTitle = "Chapter One";

            SeriesDistanceCalculator.WorkDistance(file, new List<Work> { new Work { Title = "Chapter 1" } }).Penalties.Should().NotContainKey("work_title");

            file.WorkTitle = "The Beginning";
            SeriesDistanceCalculator.WorkDistance(file, new List<Work> { new Work { Title = "The Beginning" } }).Penalties["work_title"].Should().Equal(0.0);
        }

        [Test]
        public void should_compare_work_title_in_any_stored_language()
        {
            var file = File("One Piece 001.cbz");
            file.WorkTitle = "Romance Dawn";
            var work = new Work { Title = "Romance Dawn - Der Beginn", MainTitle = "Romance Dawn", Titles = new List<WorkTitle> { new() { Language = Language.German, Title = "Romance Dawn - Der Beginn" } } };

            SeriesDistanceCalculator.WorkDistance(file, new List<Work> { work }).Penalties["work_title"].Should().Equal(0.0);
        }

        [TestCase(2015, 0.0)]
        [TestCase(2016, 0.5)]
        [TestCase(2019, 1.0)]
        public void should_score_work_date(int year, double expected)
        {
            var file = File("Saga 001.cbz");
            file.Year = year;

            SeriesDistanceCalculator.WorkDistance(file, new List<Work> { new Work { ReleaseDate = "2015-03-01" } }).Penalties["work_date"].Should().Equal(expected);
        }
    }
}
