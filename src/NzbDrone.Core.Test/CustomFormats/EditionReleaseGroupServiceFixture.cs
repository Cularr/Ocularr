using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Core.Works.Events;

namespace NzbDrone.Core.Test.CustomFormats
{
    [TestFixture]
    public class EditionReleaseGroupServiceFixture : CoreTest<EditionReleaseGroupService>
    {
        private Series _series;
        private SeriesWorks _seriesWorks;
        private int[] _workIds;

        [SetUp]
        public void Setup()
        {
            _series = new Series { Id = 1 };
            _workIds = new[] { 11 };

            _seriesWorks = new SeriesWorks();
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = 3, WorkId = 11 });
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = 3, WorkId = 12 });
            _seriesWorks.Members.Add(new WorkCollectionMember { CollectionId = 4, WorkId = 21 });

            Mocker.GetMock<IWorkEditionService>()
                  .Setup(s => s.GetEdition(_series, _seriesWorks, It.Is<IEnumerable<int>>(ids => ids.SequenceEqual(new[] { 11 }) || ids.SequenceEqual(new[] { 12 }))))
                  .Returns(new WorkCollection { Id = 3, SeriesId = 1 });

            Mocker.GetMock<IWorkService>()
                  .Setup(s => s.GetSeriesWorks(1))
                  .Returns(_seriesWorks);
        }

        private void GivenFiles(params WorkFile[] files)
        {
            Mocker.GetMock<IMediaFileRepository>()
                  .Setup(s => s.GetFilesByWorks(It.Is<List<int>>(ids => ids.OrderBy(i => i).SequenceEqual(new[] { 11, 12 }))))
                  .Returns(new List<WorkFile>(files));
        }

        private static WorkFile GivenFile(string releaseGroup, int year)
        {
            return new WorkFile { Id = year, SeriesId = 1, ReleaseGroup = releaseGroup, DateAdded = new DateTime(year, 1, 1) };
        }

        [Test]
        public void should_return_most_used_release_group_of_edition()
        {
            GivenFiles(GivenFile("1r0n", 2023), GivenFile("1r0n", 2024), GivenFile("MangaRead", 2025));

            Subject.GetReleaseGroup(_series, _workIds, EditionReleaseGroupMode.MostUsed).Should().Be("1r0n");
        }

        [Test]
        public void should_return_newest_of_equally_used_release_groups()
        {
            GivenFiles(GivenFile("1r0n", 2023), GivenFile("MangaRead", 2025));

            Subject.GetReleaseGroup(_series, _workIds, EditionReleaseGroupMode.MostUsed).Should().Be("MangaRead");
        }

        [Test]
        public void should_return_last_used_release_group_of_edition()
        {
            GivenFiles(GivenFile("1r0n", 2023), GivenFile("1r0n", 2024), GivenFile("MangaRead", 2025));

            Subject.GetReleaseGroup(_series, _workIds, EditionReleaseGroupMode.LastUsed).Should().Be("MangaRead");
        }

        [Test]
        public void should_skip_files_without_release_group()
        {
            GivenFiles(GivenFile("MangaRead", 2025), GivenFile(null, 2026));

            Subject.GetReleaseGroup(_series, _workIds, EditionReleaseGroupMode.LastUsed).Should().Be("MangaRead");
        }

        [Test]
        public void should_count_file_of_several_works_once()
        {
            var shared = GivenFile("MangaRead", 2025);
            GivenFiles(GivenFile("1r0n", 2023), GivenFile("1r0n", 2024), shared, shared, shared);

            Subject.GetReleaseGroup(_series, _workIds, EditionReleaseGroupMode.MostUsed).Should().Be("1r0n");
        }

        [Test]
        public void should_ignore_files_of_other_series_sharing_the_works()
        {
            var magazineCopy = GivenFile("MangaRead", 2026);
            magazineCopy.SeriesId = 2;
            GivenFiles(GivenFile("1r0n", 2024), magazineCopy, GivenFile("MangaRead", 2025), GivenFile("1r0n", 2023));

            Subject.GetReleaseGroup(_series, _workIds, EditionReleaseGroupMode.MostUsed).Should().Be("1r0n");
        }

        [Test]
        public void should_return_null_without_files()
        {
            GivenFiles();

            Subject.GetReleaseGroup(_series, _workIds, EditionReleaseGroupMode.MostUsed).Should().BeNull();
        }

        [Test]
        public void should_return_null_without_edition()
        {
            Subject.GetReleaseGroup(_series, new[] { 99 }, EditionReleaseGroupMode.MostUsed).Should().BeNull();
        }

        [Test]
        public void should_load_series_works_once_for_works_of_series()
        {
            GivenFiles(GivenFile("MangaRead", 2025));

            Subject.GetReleaseGroup(_series, _workIds, EditionReleaseGroupMode.MostUsed);
            Subject.GetReleaseGroup(_series, new[] { 12 }, EditionReleaseGroupMode.LastUsed);

            Mocker.GetMock<IWorkService>().Verify(s => s.GetSeriesWorks(1), Times.Once());
        }

        [Test]
        public void should_forget_release_group_when_files_move_to_other_edition()
        {
            GivenFiles(GivenFile("MangaRead", 2025));
            Subject.GetReleaseGroup(_series, _workIds, EditionReleaseGroupMode.LastUsed);

            GivenFiles(GivenFile("1r0n", 2026));
            Subject.Handle(new WorkFileStatesChangedEvent(new List<int> { 1 }, new List<Work>()));

            Subject.GetReleaseGroup(_series, _workIds, EditionReleaseGroupMode.LastUsed).Should().Be("1r0n");
        }

        [Test]
        public void should_query_files_once_per_edition_and_mode()
        {
            GivenFiles(GivenFile("MangaRead", 2025));

            Subject.GetReleaseGroup(_series, _workIds, EditionReleaseGroupMode.MostUsed);
            Subject.GetReleaseGroup(_series, _workIds, EditionReleaseGroupMode.MostUsed);

            Mocker.GetMock<IMediaFileRepository>().Verify(s => s.GetFilesByWorks(It.IsAny<List<int>>()), Times.Once());
        }
    }
}
