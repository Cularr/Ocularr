using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.MediaFiles.ChapterImport;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.ChapterImport
{
    [TestFixture]
    public class ChapterPartGroupingServiceFixture : CoreTest<ChapterPartGroupingService>
    {
        private LocalWork BuildChapterPart(int chapterNum, int chapterPart, int? chapterPartTotal = null, string releaseGroup = "TestGroup", int volumeNum = 1, int seriesId = 1)
        {
            return new LocalWork
            {
                Path = $"/media/chapter_{chapterNum}.{chapterPart}.cbz",
                ReleaseGroup = releaseGroup,
                Series = new Series { Id = seriesId },
                FileChapterInfo = new ParsedWorkInfo
                {
                    IsChapterPart = true,
                    ChapterNumbers = [chapterNum],
                    VolumeNumbers = [volumeNum],
                    ChapterPart = chapterPart,
                    ChapterPartTotal = chapterPartTotal,
                    ReleaseGroup = releaseGroup
                }
            };
        }

        private LocalWork BuildWholeChapter(int chapterNum)
        {
            return new LocalWork
            {
                Path = $"/media/chapter_{chapterNum}.cbz",
                FileChapterInfo = new ParsedWorkInfo
                {
                    IsChapterPart = false,
                    ChapterNumbers = [chapterNum],
                    VolumeNumbers = [1]
                }
            };
        }

        private LocalWork BuildChapterPartWithAbsolute(int chapterNum, int absoluteChapterNum, int chapterPart, int? chapterPartTotal = null, string releaseGroup = "TestGroup", int volumeNum = 1, int seriesId = 1)
        {
            return new LocalWork
            {
                Path = $"/media/chapter_{chapterNum}.{chapterPart}.cbz",
                ReleaseGroup = releaseGroup,
                Series = new Series { Id = seriesId },
                FileChapterInfo = new ParsedWorkInfo
                {
                    IsChapterPart = true,
                    ChapterNumbers = [chapterNum],
                    AbsoluteChapterNumbers = [absoluteChapterNum],
                    VolumeNumbers = [volumeNum],
                    ChapterPart = chapterPart,
                    ChapterPartTotal = chapterPartTotal,
                    ReleaseGroup = releaseGroup
                }
            };
        }

        private LocalWork BuildChapterPartWithFolderInfo(int chapterNum, int chapterPart, int? chapterPartTotal = null, string folderReleaseGroup = "FolderGroup", int volumeNum = 1, int seriesId = 1)
        {
            return new LocalWork
            {
                Path = $"/media/chapter_{chapterNum}.{chapterPart}.cbz",
                ReleaseGroup = folderReleaseGroup,
                Series = new Series { Id = seriesId },
                FileChapterInfo = new ParsedWorkInfo
                {
                    IsChapterPart = true,
                    ChapterNumbers = [chapterNum],
                    VolumeNumbers = [volumeNum],
                    ChapterPart = chapterPart,
                    ChapterPartTotal = chapterPartTotal,
                    ReleaseGroup = null
                },
                FolderChapterInfo = new ParsedWorkInfo
                {
                    ReleaseGroup = folderReleaseGroup
                }
            };
        }

        private LocalWork BuildChapterPartWithDownloadClientInfo(int chapterNum, int chapterPart, int? chapterPartTotal = null, string downloadClientReleaseGroup = "DownloadGroup", int volumeNum = 1, int seriesId = 1)
        {
            return new LocalWork
            {
                Path = $"/media/chapter_{chapterNum}.{chapterPart}.cbz",
                ReleaseGroup = downloadClientReleaseGroup,
                Series = new Series { Id = seriesId },
                FileChapterInfo = new ParsedWorkInfo
                {
                    IsChapterPart = true,
                    ChapterNumbers = [chapterNum],
                    VolumeNumbers = [volumeNum],
                    ChapterPart = chapterPart,
                    ChapterPartTotal = chapterPartTotal,
                    ReleaseGroup = null
                },
                DownloadClientChapterInfo = new ParsedWorkInfo
                {
                    ReleaseGroup = downloadClientReleaseGroup
                }
            };
        }

        private LocalWork BuildChapterPartWithNullReleaseGroup(int chapterNum, int chapterPart, int? chapterPartTotal = null, int volumeNum = 1, int seriesId = 1, string path = null)
        {
            return new LocalWork
            {
                Path = path ?? $"/media/chapter_{chapterNum}.{chapterPart}.cbz",
                ReleaseGroup = null,
                Series = new Series { Id = seriesId },
                FileChapterInfo = new ParsedWorkInfo
                {
                    IsChapterPart = true,
                    ChapterNumbers = [chapterNum],
                    VolumeNumbers = [volumeNum],
                    ChapterPart = chapterPart,
                    ChapterPartTotal = chapterPartTotal,
                    ReleaseGroup = null
                }
            };
        }

        private LocalWork BuildChapterPartWithReleaseTitle(int chapterNum, int chapterPart, int? chapterPartTotal, string releaseTitle, string releaseGroup = "TestGroup", int volumeNum = 1, int seriesId = 1)
        {
            return new LocalWork
            {
                Path = $"/media/chapter_{chapterNum}.{chapterPart}.cbz",
                ReleaseGroup = releaseGroup,
                Series = new Series { Id = seriesId },
                FileChapterInfo = new ParsedWorkInfo
                {
                    IsChapterPart = true,
                    ChapterNumbers = [chapterNum],
                    VolumeNumbers = [volumeNum],
                    ChapterPart = chapterPart,
                    ChapterPartTotal = chapterPartTotal,
                    ReleaseGroup = releaseGroup,
                    ReleaseTitle = releaseTitle
                }
            };
        }

        [Test]
        public void should_ignore_whole_chapters()
        {
            var chapters = new List<LocalWork>
            {
                BuildWholeChapter(1),
                BuildWholeChapter(2)
            };

            var result = Subject.GroupChapterParts(chapters);

            result.Should().BeEmpty();
        }

        [Test]
        public void should_group_parts_by_series_volume_chapter_and_release_group()
        {
            var chapters = new List<LocalWork>
            {
                BuildChapterPart(10, 1, 3),
                BuildChapterPart(10, 2, 3),
                BuildChapterPart(10, 3, 3)
            };

            var result = Subject.GroupChapterParts(chapters);

            result.Should().HaveCount(1);
            result[0].Parts.Should().HaveCount(3);
            result[0].ChapterNumber.Should().Be(10);
        }

        [Test]
        public void should_separate_different_release_groups_into_different_groups()
        {
            var chapters = new List<LocalWork>
            {
                BuildChapterPart(10, 1, releaseGroup: "GroupA"),
                BuildChapterPart(10, 1, releaseGroup: "GroupB")
            };

            var result = Subject.GroupChapterParts(chapters);

            result.Should().HaveCount(2);
        }

        [Test]
        public void should_sort_parts_ascending_by_chapter_part()
        {
            var chapters = new List<LocalWork>
            {
                BuildChapterPart(10, 3, 3),
                BuildChapterPart(10, 1, 3),
                BuildChapterPart(10, 2, 3)
            };

            var result = Subject.GroupChapterParts(chapters);

            result[0].Parts[0].FileChapterInfo.ChapterPart.Should().Be(1);
            result[0].Parts[1].FileChapterInfo.ChapterPart.Should().Be(2);
            result[0].Parts[2].FileChapterInfo.ChapterPart.Should().Be(3);
        }

        [Test]
        public void should_backfill_expected_total_from_any_part_that_has_it()
        {
            var chapters = new List<LocalWork>
            {
                BuildChapterPart(10, 1, chapterPartTotal: null),
                BuildChapterPart(10, 2, chapterPartTotal: 3)
            };

            var result = Subject.GroupChapterParts(chapters);

            result[0].ExpectedTotal.Should().Be(3);
        }

        [Test]
        public void should_mark_group_as_complete_when_all_parts_present()
        {
            var chapters = new List<LocalWork>
            {
                BuildChapterPart(10, 1, 3),
                BuildChapterPart(10, 2, 3),
                BuildChapterPart(10, 3, 3)
            };

            var result = Subject.GroupChapterParts(chapters);

            result[0].IsComplete.Should().BeTrue();
        }

        [Test]
        public void should_mark_group_as_incomplete_when_parts_missing()
        {
            var chapters = new List<LocalWork>
            {
                BuildChapterPart(10, 1, 3),
                BuildChapterPart(10, 3, 3)
            };

            var result = Subject.GroupChapterParts(chapters);

            result[0].IsComplete.Should().BeFalse();
        }

        [Test]
        public void should_return_missing_part_numbers()
        {
            var chapters = new List<LocalWork>
            {
                BuildChapterPart(10, 1, 3),
                BuildChapterPart(10, 3, 3)
            };

            var result = Subject.GroupChapterParts(chapters);

            result[0].GetMissingParts().Should().Equal(2);
        }

        [Test]
        public void should_validate_empty_group_as_invalid()
        {
            var group = new ChapterPartGroup();

            Subject.ValidateChapterPartGroup(group).Should().BeFalse();
        }

        [Test]
        public void should_validate_mismatched_release_groups_as_invalid()
        {
            var group = new ChapterPartGroup { ChapterNumber = 10, VolumeNumber = 1 };
            group.Parts.Add(BuildChapterPart(10, 1, releaseGroup: "GroupA"));
            group.Parts.Add(BuildChapterPart(10, 2, releaseGroup: "GroupB"));

            Subject.ValidateChapterPartGroup(group).Should().BeFalse();

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_validate_duplicate_chapter_part_as_invalid()
        {
            var group = new ChapterPartGroup { ChapterNumber = 10, VolumeNumber = 1 };
            group.Parts.Add(BuildChapterPart(10, 1, 2));
            group.Parts.Add(BuildChapterPart(10, 1, 2));

            Subject.ValidateChapterPartGroup(group).Should().BeFalse();

            ExceptionVerification.ExpectedWarns(1);
        }

        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        public void should_validate_complete_group_as_valid(int total)
        {
            var group = new ChapterPartGroup
            {
                ChapterNumber = 10,
                VolumeNumber = 1,
                ExpectedTotal = total
            };

            for (var part = 1; part <= total; part++)
            {
                group.Parts.Add(BuildChapterPart(10, part, total));
            }

            Subject.ValidateChapterPartGroup(group).Should().BeTrue();
        }

        [Test]
        public void should_reject_group_with_missing_part_even_when_file_count_matches_total()
        {
            var group = new ChapterPartGroup { ChapterNumber = 10, VolumeNumber = 1, ExpectedTotal = 2 };
            group.Parts.Add(BuildChapterPart(10, 1, 2));
            group.Parts.Add(BuildChapterPart(10, 3, 2));

            var valid = Subject.ValidateChapterPartGroup(group);

            valid.Should().BeFalse();
            group.IsComplete.Should().BeFalse();
            ExceptionVerification.ExpectedWarns(1);
        }

        [TestCase(5)]
        [TestCase(6)]
        [TestCase(7)]
        public void should_reject_complete_groups_exceeding_four_parts(int total)
        {
            var group = new ChapterPartGroup { ChapterNumber = 10, VolumeNumber = 1, ExpectedTotal = total };

            for (var part = 1; part <= total; part++)
            {
                group.Parts.Add(BuildChapterPart(10, part, total));
            }

            var valid = Subject.ValidateChapterPartGroup(group);

            valid.Should().BeFalse();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_group_chapters_from_same_series_but_different_volumes_separately()
        {
            var chapters = new List<LocalWork>
            {
                BuildChapterPart(1, 1, 2, volumeNum: 1),
                BuildChapterPart(1, 2, 2, volumeNum: 1),
                BuildChapterPart(1, 1, 2, volumeNum: 2),
                BuildChapterPart(1, 2, 2, volumeNum: 2)
            };

            var result = Subject.GroupChapterParts(chapters);

            result.Should().HaveCount(2);
            result.Should().Contain(g => g.VolumeNumber == 1 && g.Parts.Count == 2);
            result.Should().Contain(g => g.VolumeNumber == 2 && g.Parts.Count == 2);
        }

        [Test]
        public void should_group_chapters_from_same_volume_but_different_chapters_separately()
        {
            var chapters = new List<LocalWork>
            {
                BuildChapterPart(1, 1, 2, volumeNum: 1),
                BuildChapterPart(1, 2, 2, volumeNum: 1),
                BuildChapterPart(2, 1, 2, volumeNum: 1),
                BuildChapterPart(2, 2, 2, volumeNum: 1)
            };

            var result = Subject.GroupChapterParts(chapters);

            result.Should().HaveCount(2);
            result.Should().Contain(g => g.ChapterNumber == 1 && g.Parts.Count == 2);
            result.Should().Contain(g => g.ChapterNumber == 2 && g.Parts.Count == 2);
        }

        [Test]
        public void should_group_chapters_from_different_series_separately()
        {
            var chapters = new List<LocalWork>
            {
                BuildChapterPart(1, 1, 2, seriesId: 100),
                BuildChapterPart(1, 2, 2, seriesId: 100),
                BuildChapterPart(1, 1, 2, seriesId: 200),
                BuildChapterPart(1, 2, 2, seriesId: 200)
            };

            var result = Subject.GroupChapterParts(chapters);

            result.Should().HaveCount(2);
            result.Should().OnlyContain(g => g.Parts.Count == 2);
        }

        [Test]
        public void should_return_empty_list_when_input_is_empty()
        {
            var chapters = new List<LocalWork>();

            var result = Subject.GroupChapterParts(chapters);

            result.Should().BeEmpty();
        }

        [Test]
        public void should_return_empty_list_when_all_chapters_are_whole()
        {
            var chapters = new List<LocalWork>
            {
                BuildWholeChapter(1),
                BuildWholeChapter(2),
                BuildWholeChapter(3)
            };

            var result = Subject.GroupChapterParts(chapters);

            result.Should().BeEmpty();
        }

        [Test]
        public void should_use_absolute_chapter_numbers_for_grouping_when_available()
        {
            var chapters = new List<LocalWork>
            {
                BuildChapterPartWithAbsolute(1, 100, 1, 2),
                BuildChapterPartWithAbsolute(1, 100, 2, 2),
                BuildChapterPartWithAbsolute(2, 101, 1, 2),
                BuildChapterPartWithAbsolute(2, 101, 2, 2)
            };

            var result = Subject.GroupChapterParts(chapters);

            result.Should().HaveCount(2);
            result.Should().Contain(g => g.ChapterNumber == 1 && g.Parts.Count == 2);
            result.Should().Contain(g => g.ChapterNumber == 2 && g.Parts.Count == 2);
        }

        [Test]
        public void should_fall_back_to_folder_chapter_info_for_release_group()
        {
            var chapters = new List<LocalWork>
            {
                BuildChapterPartWithFolderInfo(10, 1, 2, "FolderGroup"),
                BuildChapterPartWithFolderInfo(10, 2, 2, "FolderGroup")
            };

            var result = Subject.GroupChapterParts(chapters);

            result.Should().HaveCount(1);
            result[0].Parts.Should().HaveCount(2);
            result[0].ReleaseGroup.Should().Be("FolderGroup");
        }

        [Test]
        public void should_fall_back_to_download_client_chapter_info_for_release_group()
        {
            var chapters = new List<LocalWork>
            {
                BuildChapterPartWithDownloadClientInfo(10, 1, 2, "DownloadGroup"),
                BuildChapterPartWithDownloadClientInfo(10, 2, 2, "DownloadGroup")
            };

            var result = Subject.GroupChapterParts(chapters);

            result.Should().HaveCount(1);
            result[0].Parts.Should().HaveCount(2);
            result[0].ReleaseGroup.Should().Be("DownloadGroup");
        }

        [Test]
        public void should_treat_null_release_groups_as_matching()
        {
            var chapters = new List<LocalWork>
            {
                BuildChapterPartWithNullReleaseGroup(10, 1, 2),
                BuildChapterPartWithNullReleaseGroup(10, 2, 2)
            };

            var result = Subject.GroupChapterParts(chapters);

            result.Should().HaveCount(1);
            result[0].Parts.Should().HaveCount(2);
        }

        [Test]
        public void should_determine_expected_total_from_highest_chapter_part_when_no_explicit_total()
        {
            var chapters = new List<LocalWork>
            {
                BuildChapterPart(10, 1, chapterPartTotal: null),
                BuildChapterPart(10, 2, chapterPartTotal: null),
                BuildChapterPart(10, 3, chapterPartTotal: null)
            };

            var result = Subject.GroupChapterParts(chapters);

            result.Should().HaveCount(1);
            result[0].ExpectedTotal.Should().BeNull();
            result[0].Parts.Should().HaveCount(3);
        }

        [Test]
        public void should_prefer_explicit_chapter_part_total_over_highest_chapter_part()
        {
            var chapters = new List<LocalWork>
            {
                BuildChapterPart(10, 1, chapterPartTotal: null),
                BuildChapterPart(10, 2, chapterPartTotal: 3),
                BuildChapterPart(10, 5, chapterPartTotal: null)
            };

            var result = Subject.GroupChapterParts(chapters);

            result.Should().HaveCount(1);
            result[0].ExpectedTotal.Should().Be(3);
        }

        [Test]
        public void should_mark_group_with_all_parts_from_same_source_as_valid()
        {
            var group = new ChapterPartGroup
            {
                ChapterNumber = 10,
                VolumeNumber = 1,
                ExpectedTotal = 2
            };
            group.Parts.Add(BuildChapterPart(10, 1, 2, releaseGroup: "SameGroup"));
            group.Parts.Add(BuildChapterPart(10, 2, 2, releaseGroup: "SameGroup"));

            group.HasAllPartsFromSameSource.Should().BeTrue();
            Subject.ValidateChapterPartGroup(group).Should().BeTrue();
        }

        [Test]
        public void should_not_mark_group_with_conflicting_totals_as_complete()
        {
            var group = new ChapterPartGroup { ChapterNumber = 10, VolumeNumber = 1, ExpectedTotal = 3 };
            group.Parts.Add(BuildChapterPart(10, 1, 2, releaseGroup: "SameGroup"));
            group.Parts.Add(BuildChapterPart(10, 2, 3, releaseGroup: "SameGroup"));
            group.Parts.Add(BuildChapterPart(10, 3, 3, releaseGroup: "SameGroup"));

            group.IsComplete.Should().BeFalse();
        }

        [Test]
        public void should_treat_release_groups_differing_only_in_case_as_same_source()
        {
            var group = new ChapterPartGroup { ChapterNumber = 10, VolumeNumber = 1, ExpectedTotal = 2 };
            group.Parts.Add(BuildChapterPart(10, 1, 2, releaseGroup: "SameGroup"));
            group.Parts.Add(BuildChapterPart(10, 2, 2, releaseGroup: "SAMEGROUP"));

            group.HasAllPartsFromSameSource.Should().BeTrue();
            group.IsComplete.Should().BeTrue();
        }

        [Test]
        public void should_mark_group_with_parts_from_different_sources_as_invalid()
        {
            var group = new ChapterPartGroup
            {
                ChapterNumber = 10,
                VolumeNumber = 1,
                ExpectedTotal = 2
            };
            group.Parts.Add(BuildChapterPart(10, 1, 2, releaseGroup: "GroupA"));
            group.Parts.Add(BuildChapterPart(10, 2, 2, releaseGroup: "GroupB"));

            group.HasAllPartsFromSameSource.Should().BeFalse();
            Subject.ValidateChapterPartGroup(group).Should().BeFalse();

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_validate_incomplete_group_with_known_total_as_valid()
        {
            var group = new ChapterPartGroup
            {
                ChapterNumber = 10,
                VolumeNumber = 1,
                ExpectedTotal = 3
            };
            group.Parts.Add(BuildChapterPart(10, 1, 3));
            group.Parts.Add(BuildChapterPart(10, 2, 3));

            group.IsComplete.Should().BeFalse();
            Subject.ValidateChapterPartGroup(group).Should().BeTrue();
        }

        [Test]
        public void should_validate_group_with_unknown_total_and_sequential_parts_as_potentially_complete()
        {
            var group = new ChapterPartGroup
            {
                ChapterNumber = 10,
                VolumeNumber = 1,
                ExpectedTotal = null
            };
            group.Parts.Add(BuildChapterPart(10, 1, chapterPartTotal: null));
            group.Parts.Add(BuildChapterPart(10, 2, chapterPartTotal: null));
            group.Parts.Add(BuildChapterPart(10, 3, chapterPartTotal: null));

            Subject.ValidateChapterPartGroup(group).Should().BeTrue();
        }

        [Test]
        public void should_not_include_chapter_part_zero_in_groups()
        {
            var chapterWithZeroPart = new LocalWork
            {
                Path = "/media/chapter_10.0.cbz",
                ReleaseGroup = "TestGroup",
                Series = new Series { Id = 1 },
                FileChapterInfo = new ParsedWorkInfo
                {
                    IsChapterPart = true,
                    ChapterNumbers = [10],
                    VolumeNumbers = [1],
                    ChapterPart = 0,
                    ChapterPartTotal = null,
                    ReleaseGroup = "TestGroup"
                }
            };

            var chapters = new List<LocalWork>
            {
                chapterWithZeroPart,
                BuildChapterPart(10, 1, 2),
                BuildChapterPart(10, 2, 2)
            };

            var result = Subject.GroupChapterParts(chapters);

            result.Should().HaveCount(1);
            result[0].Parts.Should().HaveCount(2);
            result[0].Parts.Should().OnlyContain(p => p.FileChapterInfo.ChapterPart > 0);
        }

        [Test]
        public void should_handle_null_expected_total_in_all_parts()
        {
            var chapters = new List<LocalWork>
            {
                BuildChapterPart(10, 1, chapterPartTotal: null),
                BuildChapterPart(10, 2, chapterPartTotal: null)
            };

            var result = Subject.GroupChapterParts(chapters);

            result.Should().HaveCount(1);
            result[0].Parts.Should().HaveCount(2);
            result[0].ExpectedTotal.Should().BeNull();
            result[0].IsComplete.Should().BeTrue();
        }

        [Test]
        public void should_use_absolute_chapter_number_when_chapter_numbers_missing()
        {
            var chapters = new List<LocalWork>
            {
                new LocalWork
                {
                    Path = "/media/chapter_abs_1.1.cbz",
                    ReleaseGroup = "TestGroup",
                    Series = new Series { Id = 1 },
                    FileChapterInfo = new ParsedWorkInfo
                    {
                        IsChapterPart = true,
                        ChapterNumbers = [],
                        AbsoluteChapterNumbers = [100],
                        VolumeNumbers = [1],
                        ChapterPart = 1,
                        ChapterPartTotal = 2,
                        ReleaseGroup = "TestGroup"
                    }
                },
                new LocalWork
                {
                    Path = "/media/chapter_abs_1.2.cbz",
                    ReleaseGroup = "TestGroup",
                    Series = new Series { Id = 1 },
                    FileChapterInfo = new ParsedWorkInfo
                    {
                        IsChapterPart = true,
                        ChapterNumbers = [],
                        AbsoluteChapterNumbers = [100],
                        VolumeNumbers = [1],
                        ChapterPart = 2,
                        ChapterPartTotal = 2,
                        ReleaseGroup = "TestGroup"
                    }
                }
            };

            var result = Subject.GroupChapterParts(chapters);

            result.Should().HaveCount(1);
            result[0].ChapterNumber.Should().Be(100);
        }

        [Test]
        public void should_default_chapter_number_to_zero_when_no_chapter_numbers_exist()
        {
            var chapters = new List<LocalWork>
            {
                new LocalWork
                {
                    Path = "/media/chapter_unknown.1.cbz",
                    ReleaseGroup = "TestGroup",
                    Series = new Series { Id = 1 },
                    FileChapterInfo = new ParsedWorkInfo
                    {
                        IsChapterPart = true,
                        ChapterNumbers = [],
                        AbsoluteChapterNumbers = [],
                        VolumeNumbers = [1],
                        ChapterPart = 1,
                        ChapterPartTotal = 2,
                        ReleaseGroup = "TestGroup"
                    }
                },
                new LocalWork
                {
                    Path = "/media/chapter_unknown.2.cbz",
                    ReleaseGroup = "TestGroup",
                    Series = new Series { Id = 1 },
                    FileChapterInfo = new ParsedWorkInfo
                    {
                        IsChapterPart = true,
                        ChapterNumbers = [],
                        AbsoluteChapterNumbers = [],
                        VolumeNumbers = [1],
                        ChapterPart = 2,
                        ChapterPartTotal = 2,
                        ReleaseGroup = "TestGroup"
                    }
                }
            };

            var result = Subject.GroupChapterParts(chapters);

            result.Should().HaveCount(1);
            result[0].ChapterNumber.Should().Be(0);
        }

        [Test]
        public void should_extract_naming_pattern_from_release_title()
        {
            var chapters = new List<LocalWork>
            {
                BuildChapterPartWithReleaseTitle(10, 1, 3, "Series v01 c010 Part 1 [Group]"),
                BuildChapterPartWithReleaseTitle(10, 2, 3, "Series v01 c010 Part 2 [Group]"),
                BuildChapterPartWithReleaseTitle(10, 3, 3, "Series v01 c010 Part 3 [Group]")
            };

            var result = Subject.GroupChapterParts(chapters);

            result.Should().HaveCount(1);
            result[0].NamingPattern.Should().Be("Series v01 c010 Part X [Group]");
        }

        [Test]
        public void should_validate_release_groups_case_insensitively()
        {
            var group = new ChapterPartGroup
            {
                ChapterNumber = 10,
                VolumeNumber = 1,
                ExpectedTotal = 2
            };

            group.Parts.Add(BuildChapterPart(10, 1, 2, releaseGroup: "GroupA"));
            group.Parts.Add(BuildChapterPart(10, 2, 2, releaseGroup: "groupa"));

            Subject.ValidateChapterPartGroup(group).Should().BeTrue();
        }

        [Test]
        public void should_skip_folder_chapter_part_info_when_file_chapter_info_exists_and_is_whole()
        {
            var chapter = new LocalWork
            {
                Path = "/media/chapter_10.1.cbz",
                ReleaseGroup = "TestGroup",
                Series = new Series { Id = 1 },
                FileChapterInfo = new ParsedWorkInfo
                {
                    IsChapterPart = false,
                    ChapterNumbers = [10],
                    VolumeNumbers = [1]
                },
                FolderChapterInfo = new ParsedWorkInfo
                {
                    IsChapterPart = true,
                    ChapterNumbers = [10],
                    VolumeNumbers = [1],
                    ChapterPart = 1,
                    ChapterPartTotal = 2,
                    ReleaseGroup = "FolderGroup"
                }
            };

            var result = Subject.GroupChapterParts(new List<LocalWork> { chapter });

            result.Should().BeEmpty();
        }

        [Test]
        public void should_reject_group_with_conflicting_totals()
        {
            var groups = Subject.GroupChapterParts(new List<LocalWork> { BuildChapterPart(1, 1, 2), BuildChapterPart(1, 2, 3) });

            groups.Should().ContainSingle();
            groups[0].IsComplete.Should().BeFalse();
            Subject.ValidateChapterPartGroup(groups[0]).Should().BeFalse();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_treat_sequential_parts_without_total_as_complete_group()
        {
            var group = new ChapterPartGroup { ChapterNumber = 10, VolumeNumber = 1 };
            group.Parts.Add(BuildChapterPart(10, 1, null));
            group.Parts.Add(BuildChapterPart(10, 2, null));

            group.IsComplete.Should().BeTrue();
        }

        [Test]
        public void should_not_treat_lone_part_without_total_as_complete_group()
        {
            var group = new ChapterPartGroup { ChapterNumber = 10, VolumeNumber = 1 };
            group.Parts.Add(BuildChapterPart(10, 1, null));

            group.IsComplete.Should().BeFalse();
        }

        [Test]
        public void should_keep_decimal_chapters_in_separate_groups()
        {
            var halfChapter = BuildChapterPart(12, 1, 2);
            halfChapter.FileChapterInfo.ChapterNumbers = [12.5m];
            halfChapter.Path = "/media/chapter_12.5.1.cbz";

            var result = Subject.GroupChapterParts([BuildChapterPart(12, 1, 2), halfChapter]);

            result.Should().HaveCount(2);
            result.Select(g => g.ChapterNumber).Should().BeEquivalentTo(new[] { 12m, 12.5m });
        }
    }
}
