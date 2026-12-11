using System;
using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;

namespace NzbDrone.Core.Test.WorkTests
{
    [TestFixture]
    public class YearVolumeFixture : CoreTest
    {
        private SeriesWorks _seriesWorks;
        private Work _yearVolume;
        private Work _firstIssue;
        private Work _twelfthIssue;

        [SetUp]
        public void Setup()
        {
            _yearVolume = new Work { Id = 1, Kind = WorkKind.Volume, Number = 2026 };
            _firstIssue = new Work { Id = 2, Kind = WorkKind.Magazine, Number = 1, NumberLabel = "1", ReleaseDateUtc = new DateTime(2025, 12, 29, 0, 0, 0, DateTimeKind.Utc) };
            _twelfthIssue = new Work { Id = 3, Kind = WorkKind.Magazine, Number = 12, NumberLabel = "12", ReleaseDateUtc = new DateTime(2026, 3, 16, 0, 0, 0, DateTimeKind.Utc) };

            _seriesWorks = new SeriesWorks
            {
                Works = new List<Work> { _yearVolume, _firstIssue, _twelfthIssue },
                Bindings = new List<WorkBinding>
                {
                    new() { ParentWorkId = _yearVolume.Id, ChildWorkId = _firstIssue.Id, Position = 1 },
                    new() { ParentWorkId = _yearVolume.Id, ChildWorkId = _twelfthIssue.Id, Position = 12 }
                },
                Collections = new List<WorkCollection> { new() { Id = 10, Kind = WorkKind.Magazine, Monitored = true } },
                Members = new List<WorkCollectionMember> { new() { CollectionId = 10, WorkId = _firstIssue.Id }, new() { CollectionId = 10, WorkId = _twelfthIssue.Id } }
            };
        }

        [Test]
        public void should_take_volume_number_of_issue_from_year_volume()
        {
            _seriesWorks.ApplyLayout(10);

            _firstIssue.VolumeNumber.Should().Be(2026);
        }

        [Test]
        public void should_only_list_volumes_holding_issues_as_year_volumes()
        {
            var volume = new Work { Id = 4, Kind = WorkKind.Volume, Number = 1 };
            var chapter = new Work { Id = 5, Kind = WorkKind.Chapter, Number = 1 };
            _seriesWorks.Works.AddRange(new[] { volume, chapter });
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = volume.Id, ChildWorkId = chapter.Id });

            _seriesWorks.GetYearVolumeIds().Should().BeEquivalentTo(new[] { _yearVolume.Id });
        }

        [TestCase("12/2026", true)]
        [TestCase("12/2025", false)]
        [TestCase("12", true)]
        public void should_match_issue_label_with_year_of_year_volume(string label, bool matches)
        {
            _seriesWorks.GetLabelWorks(_seriesWorks.Works, label).Contains(_twelfthIssue).Should().Be(matches);
        }

        [Test]
        public void should_match_double_issue_with_year_of_year_volume()
        {
            _twelfthIssue.NumberLabel = "12/13";

            _seriesWorks.GetLabelWorks(_seriesWorks.Works, "12-13/2026").Should().Equal(_twelfthIssue);
            _seriesWorks.GetIssuesOfYear().Should().Contain(new IssueOfYear(12, 13, 2026));
        }

        [Test]
        public void should_list_issues_of_year_with_year_of_year_volume()
        {
            _seriesWorks.GetIssuesOfYear().Should().Contain(new IssueOfYear(12, 12, 2026));
        }

        [Test]
        public void should_not_list_year_volume_as_volume_of_issue()
        {
            _seriesWorks.GetVolumeIds(new[] { _twelfthIssue }).Should().BeEmpty();
        }

        [Test]
        public void should_not_give_partial_chapter_of_issue_the_number_of_its_year_volume()
        {
            var chapter = new Work { Id = 7, Kind = WorkKind.PartialChapter, Number = 18.1m };
            _seriesWorks.Works.Add(chapter);
            _seriesWorks.Bindings.Add(new WorkBinding { ParentWorkId = _twelfthIssue.Id, ChildWorkId = chapter.Id });

            _seriesWorks.ApplyLayout(10);

            chapter.VolumeNumber.Should().BeNull();
        }
    }
}
