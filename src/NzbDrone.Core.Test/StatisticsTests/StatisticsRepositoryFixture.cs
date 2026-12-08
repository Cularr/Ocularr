using System;
using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Profiles;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Statistics;
using NzbDrone.Core.Tags;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.StatisticsTests;

[TestFixture]
public partial class StatisticsRepositoryFixture : DbTest<StatisticsRepository, Series>
{
    private int _nextForeignSeriesId = 1;
    private int _nextChapterNumber = 1;
    private int _nextWorkFileNumber = 1;
    private int _nextQualityProfileNumber = 1;

    private Series GivenSeries(bool monitored = true,
                               SeriesStatusType status = SeriesStatusType.Ongoing,
                               SeriesType seriesType = SeriesType.Manga,
                               int qualityProfileId = 1,
                               string path = null,
                               HashSet<int> tags = null)
    {
        var foreignSeriesId = _nextForeignSeriesId++;

        var series = Builder<Series>.CreateNew()
                                    .With(s => s.ForeignSeriesId = new Guid($"00000000-0000-0000-0000-{foreignSeriesId:000000000000}"))
                                    .With(s => s.TitleSlug = $"title-slug-{foreignSeriesId}")
                                    .With(s => s.SelectedCollectionId = Db.Insert(new WorkCollection { Kind = WorkKind.Volume, Monitored = monitored }).Id)
                                    .With(s => s.Status = status)
                                    .With(s => s.SeriesType = seriesType)
                                    .With(s => s.QualityProfileId = qualityProfileId)
                                    .With(s => s.Path = (path ?? $"/tv/Title {foreignSeriesId}").AsOsAgnostic())
                                    .With(s => s.Tags = tags ?? new HashSet<int>())
                                    .BuildNew();

        series.Id = Db.Insert(series).Id;

        return series;
    }

    private Work GivenChapter(int seriesId, bool monitored = true, DateTime? releaseDateUtc = null, int workFileId = 0, int volumeNumber = 1, bool inEdition = true, WorkKind kind = WorkKind.Chapter, WorkFileState? fileState = null, bool? inMonitoredEdition = null)
    {
        var chapter = Builder<Work>.CreateNew()
                                   .With(e => e.SeriesId = seriesId)
                                   .With(e => e.ForeignWorkId = Guid.NewGuid())
                                   .With(e => e.Kind = kind)
                                   .With(e => e.VolumeNumber = volumeNumber)
                                   .With(e => e.Number = _nextChapterNumber++)
                                   .With(e => e.Monitored = monitored)
                                   .With(e => e.InEdition = inEdition).With(e => e.InMonitoredEdition = inMonitoredEdition ?? (inEdition && (Db.All<WorkCollection>().Find(c => c.Id == Db.All<Series>().Find(s => s.Id == seriesId)?.SelectedCollectionId)?.Monitored ?? true)))
                                   .With(e => e.ReleaseDateUtc = releaseDateUtc)
                                   .With(e => e.FileState = fileState ?? (workFileId > 0 ? WorkFileState.Direct : WorkFileState.Missing))
                                   .BuildNew();

        chapter.Id = Db.Insert(chapter).Id;

        return chapter;
    }

    private void GivenWorkFile(int seriesId, long size, Quality quality = null, params Work[] works)
    {
        var workFile = Builder<WorkFile>.CreateNew()
                                        .With(f => f.SeriesId = seriesId)
                                        .With(f => f.RelativePath = $"Volume 1\\Chapter {_nextWorkFileNumber++}.mkv")
                                        .With(f => f.Size = size)
                                        .With(f => f.Quality = new QualityModel(quality ?? Quality.ScanMQ))
                                        .With(f => f.Languages = new List<Language> { Language.English })
                                        .BuildNew();

        workFile.Id = Db.Insert(workFile).Id;

        foreach (var work in works)
        {
            Db.Insert(new WorkFileWork { WorkFileId = workFile.Id, WorkId = work.Id });
        }
    }

    private Tag GivenTag(string label)
    {
        var tag = new Tag { Label = label };

        tag.Id = Db.Insert(tag).Id;

        return tag;
    }

    private QualityProfile GivenQualityProfile()
    {
        var profile = Builder<QualityProfile>.CreateNew()
                                             .With(p => p.Name = $"Profile {_nextQualityProfileNumber++}")
                                             .With(p => p.Items = Qualities.QualityFixture.GetDefaultQualities())
                                             .With(p => p.FormatItems = new List<ProfileFormatItem>())
                                             .BuildNew();

        profile.Id = Db.Insert(profile).Id;

        return profile;
    }

    [Test]
    public void should_return_zeros_when_library_is_empty()
    {
        var stats = Subject.GetLibraryStatistics();

        stats.SeriesCount.Should().Be(0);
        stats.MonitoredSeriesCount.Should().Be(0);
        stats.CompletedSeriesCount.Should().Be(0);
        stats.VolumeTotalCount.Should().Be(0);
        stats.VolumeDownloadedCount.Should().Be(0);
        stats.VolumeFileCount.Should().Be(0);
        stats.VolumeSizeOnDisk.Should().Be(0);
        stats.ChapterFileCount.Should().Be(0);
        stats.ChapterSizeOnDisk.Should().Be(0);
        stats.OngoingSeriesCount.Should().Be(0);
        stats.CompletedPublicationSeriesCount.Should().Be(0);
        stats.UpcomingSeriesCount.Should().Be(0);
        stats.DeletedSeriesCount.Should().Be(0);
        stats.MangaSeriesCount.Should().Be(0);
        stats.ManhwaSeriesCount.Should().Be(0);
        stats.ComicSeriesCount.Should().Be(0);
        stats.ChapterTotalCount.Should().Be(0);
        stats.ChapterMonitoredCount.Should().Be(0);
        stats.ChapterDownloadedCount.Should().Be(0);
        stats.ChapterMissingCount.Should().Be(0);
        stats.ChapterUnreleasedCount.Should().Be(0);
        stats.WorkFileCount.Should().Be(0);
        stats.SizeOnDisk.Should().Be(0);
        stats.QualityProfileStatistics.Should().BeEmpty();
        stats.QualityStatistics.Should().BeEmpty();
        stats.TagStatistics.Should().BeEmpty();
    }

    [Test]
    public void should_count_series_by_monitored_and_status()
    {
        GivenSeries(monitored: true, status: SeriesStatusType.Ongoing);
        GivenSeries(monitored: false, status: SeriesStatusType.Completed);
        GivenSeries(monitored: true, status: SeriesStatusType.Upcoming);
        GivenSeries(monitored: false, status: SeriesStatusType.Deleted);

        var stats = Subject.GetLibraryStatistics();

        stats.SeriesCount.Should().Be(4);
        stats.MonitoredSeriesCount.Should().Be(2);
        stats.OngoingSeriesCount.Should().Be(1);
        stats.CompletedPublicationSeriesCount.Should().Be(1);
        stats.UpcomingSeriesCount.Should().Be(1);
        stats.DeletedSeriesCount.Should().Be(1);
    }

    [Test]
    public void should_count_series_by_type()
    {
        GivenSeries(seriesType: SeriesType.Manga);
        GivenSeries(seriesType: SeriesType.Manga);
        GivenSeries(seriesType: SeriesType.Manhwa);
        GivenSeries(seriesType: SeriesType.Comic);
        GivenSeries(seriesType: SeriesType.Magazine);

        var stats = Subject.GetLibraryStatistics();

        stats.MangaSeriesCount.Should().Be(2);
        stats.ManhwaSeriesCount.Should().Be(1);
        stats.ComicSeriesCount.Should().Be(1);
        stats.MagazineSeriesCount.Should().Be(1);
    }

    [Test]
    public void should_count_completed_series()
    {
        var released = DateTime.UtcNow.AddDays(-5);
        var unreleased = DateTime.UtcNow.AddDays(5);

        var completeSeries = GivenSeries();
        var incompleteSeries = GivenSeries();
        GivenSeries();

        GivenChapter(completeSeries.Id, monitored: true, releaseDateUtc: released, workFileId: 1);
        GivenChapter(completeSeries.Id, monitored: true, releaseDateUtc: unreleased);
        GivenChapter(incompleteSeries.Id, monitored: true, releaseDateUtc: released);

        var stats = Subject.GetLibraryStatistics();

        stats.SeriesCount.Should().Be(3);
        stats.CompletedSeriesCount.Should().Be(1);
    }

    [Test]
    public void should_count_volumes_excluding_specials()
    {
        var series = GivenSeries();
        var released = DateTime.UtcNow.AddDays(-5);

        GivenChapter(series.Id, monitored: true, releaseDateUtc: released, workFileId: 1, volumeNumber: 0, kind: WorkKind.Volume);
        GivenChapter(series.Id, monitored: true, releaseDateUtc: released, workFileId: 1, volumeNumber: 1, kind: WorkKind.Volume);
        GivenChapter(series.Id, monitored: true, releaseDateUtc: released, volumeNumber: 2, kind: WorkKind.Volume);

        var stats = Subject.GetLibraryStatistics();

        stats.VolumeTotalCount.Should().Be(2);
        stats.VolumeDownloadedCount.Should().Be(1);
    }

    [Test]
    public void should_count_volumes_and_chapters_separately()
    {
        var series = GivenSeries();
        var released = DateTime.UtcNow.AddDays(-5);
        var unreleased = DateTime.UtcNow.AddDays(5);

        GivenChapter(series.Id, monitored: true, releaseDateUtc: released, workFileId: 1, volumeNumber: 1, kind: WorkKind.Volume);
        GivenChapter(series.Id, monitored: true, releaseDateUtc: released, volumeNumber: 2, kind: WorkKind.Volume);
        GivenChapter(series.Id, monitored: true, releaseDateUtc: released, workFileId: 1);
        GivenChapter(series.Id, monitored: true, releaseDateUtc: released);
        GivenChapter(series.Id, monitored: false, releaseDateUtc: unreleased);

        var stats = Subject.GetLibraryStatistics();

        stats.VolumeTotalCount.Should().Be(2);
        stats.VolumeMonitoredCount.Should().Be(2);
        stats.VolumeDownloadedCount.Should().Be(1);
        stats.VolumeMissingCount.Should().Be(1);
        stats.VolumeUnreleasedCount.Should().Be(0);
        stats.ChapterTotalCount.Should().Be(3);
        stats.ChapterMonitoredCount.Should().Be(2);
        stats.ChapterDownloadedCount.Should().Be(1);
        stats.ChapterMissingCount.Should().Be(1);
        stats.ChapterUnreleasedCount.Should().Be(1);
    }

    [Test]
    public void should_count_partial_chapter_files_as_chapter_files()
    {
        var series = GivenSeries();
        var released = DateTime.UtcNow.AddDays(-5);
        var part = GivenChapter(series.Id, releaseDateUtc: released, workFileId: 1, kind: WorkKind.PartialChapter);

        GivenWorkFile(series.Id, 40, null, part);

        var stats = Subject.GetLibraryStatistics();

        stats.WorkFileCount.Should().Be(1);
        stats.ChapterFileCount.Should().Be(1);
        stats.ChapterSizeOnDisk.Should().Be(40);
    }

    [Test]
    public void should_count_chapter_held_through_parts_once_as_chapter_with_files()
    {
        var series = GivenSeries();
        var released = DateTime.UtcNow.AddDays(-5);
        var chapter = GivenChapter(series.Id, releaseDateUtc: released, workFileId: 1);
        var part1 = GivenChapter(series.Id, releaseDateUtc: released, workFileId: 1, kind: WorkKind.PartialChapter);
        var part2 = GivenChapter(series.Id, releaseDateUtc: released, workFileId: 1, kind: WorkKind.PartialChapter);

        Db.Insert(new WorkBinding { SeriesId = series.Id, ParentWorkId = chapter.Id, ChildWorkId = part1.Id });
        Db.Insert(new WorkBinding { SeriesId = series.Id, ParentWorkId = chapter.Id, ChildWorkId = part2.Id });
        GivenWorkFile(series.Id, 40, null, part1);
        GivenWorkFile(series.Id, 40, null, part2);

        Subject.GetLibraryStatistics().ChaptersWithFilesCount.Should().Be(1);
    }

    [Test]
    public void should_sum_files_per_work_kind()
    {
        var series = GivenSeries();
        var released = DateTime.UtcNow.AddDays(-5);

        var volume1 = GivenChapter(series.Id, releaseDateUtc: released, workFileId: 1, volumeNumber: 1, kind: WorkKind.Volume);
        var volume2 = GivenChapter(series.Id, releaseDateUtc: released, workFileId: 1, volumeNumber: 2, kind: WorkKind.Volume);
        var chapter1 = GivenChapter(series.Id, releaseDateUtc: released, workFileId: 1, volumeNumber: 3);
        var chapter2 = GivenChapter(series.Id, releaseDateUtc: released, workFileId: 1, volumeNumber: 3);

        GivenWorkFile(series.Id, 300, null, volume1);
        GivenWorkFile(series.Id, 100, null, volume2);
        GivenWorkFile(series.Id, 100, null, volume2);
        GivenWorkFile(series.Id, 50, null, chapter1, chapter2);

        var stats = Subject.GetLibraryStatistics();

        stats.WorkFileCount.Should().Be(4);
        stats.SizeOnDisk.Should().Be(550);
        stats.VolumeFileCount.Should().Be(3);
        stats.VolumeSizeOnDisk.Should().Be(500);
        stats.VolumesWithFilesCount.Should().Be(2);
        stats.ChapterFileCount.Should().Be(1);
        stats.ChapterSizeOnDisk.Should().Be(50);
        stats.ChaptersWithFilesCount.Should().Be(2);
    }

    [Test]
    public void should_count_undated_chapters_as_released()
    {
        var series = GivenSeries();

        GivenChapter(series.Id, releaseDateUtc: null);
        GivenChapter(series.Id, releaseDateUtc: null, workFileId: 1);
        GivenChapter(series.Id, releaseDateUtc: DateTime.UtcNow.AddDays(5));

        var stats = Subject.GetLibraryStatistics();

        stats.ChapterMissingCount.Should().Be(1);
        stats.ChapterUnreleasedCount.Should().Be(1);
    }

    [Test]
    public void should_not_count_series_with_undated_missing_chapter_as_completed()
    {
        var series = GivenSeries();

        GivenChapter(series.Id, releaseDateUtc: null, workFileId: 1);
        GivenChapter(series.Id, releaseDateUtc: null);

        Subject.GetLibraryStatistics().CompletedSeriesCount.Should().Be(0);
    }

    [Test]
    public void should_count_magazine_issues_separately()
    {
        var series = GivenSeries();
        var released = DateTime.UtcNow.AddDays(-5);
        var unreleased = DateTime.UtcNow.AddDays(5);

        var issue = GivenChapter(series.Id, releaseDateUtc: released, workFileId: 1, kind: WorkKind.Magazine);
        GivenChapter(series.Id, releaseDateUtc: released, kind: WorkKind.Magazine);
        GivenChapter(series.Id, monitored: false, releaseDateUtc: unreleased, kind: WorkKind.Magazine);
        GivenWorkFile(series.Id, 70, null, issue);

        var stats = Subject.GetLibraryStatistics();

        stats.MagazineTotalCount.Should().Be(3);
        stats.MagazineMonitoredCount.Should().Be(2);
        stats.MagazineDownloadedCount.Should().Be(1);
        stats.MagazineMissingCount.Should().Be(1);
        stats.MagazineUnreleasedCount.Should().Be(1);
        stats.MagazineFileCount.Should().Be(1);
        stats.MagazineSizeOnDisk.Should().Be(70);
        stats.MagazinesWithFilesCount.Should().Be(1);
        stats.ChapterTotalCount.Should().Be(0);
        stats.ChapterFileCount.Should().Be(0);
        stats.ChaptersWithFilesCount.Should().Be(0);
    }

    [Test]
    public void should_apply_edition_monitoring_and_release_rules_to_volumes()
    {
        var series = GivenSeries();
        var released = DateTime.UtcNow.AddDays(-5);
        var unreleased = DateTime.UtcNow.AddDays(5);

        GivenChapter(series.Id, monitored: true, releaseDateUtc: released, volumeNumber: 1, kind: WorkKind.Volume);
        GivenChapter(series.Id, monitored: false, releaseDateUtc: released, volumeNumber: 2, kind: WorkKind.Volume);
        GivenChapter(series.Id, monitored: true, releaseDateUtc: unreleased, volumeNumber: 3, kind: WorkKind.Volume);
        GivenChapter(series.Id, monitored: true, releaseDateUtc: released, volumeNumber: 4, kind: WorkKind.Volume, inEdition: false);

        var stats = Subject.GetLibraryStatistics();

        stats.VolumeTotalCount.Should().Be(3);
        stats.VolumeMonitoredCount.Should().Be(2);
        stats.VolumeMissingCount.Should().Be(1);
        stats.VolumeUnreleasedCount.Should().Be(1);
        stats.ChapterTotalCount.Should().Be(0);
    }

    [Test]
    public void should_count_indirect_downloads_without_adding_to_file_averages()
    {
        var series = GivenSeries();
        var released = DateTime.UtcNow.AddDays(-5);

        var volume = GivenChapter(series.Id, releaseDateUtc: released, workFileId: 1, volumeNumber: 1, kind: WorkKind.Volume);
        GivenChapter(series.Id, releaseDateUtc: released, volumeNumber: 1, fileState: WorkFileState.Indirect);

        GivenWorkFile(series.Id, 400, null, volume);

        var stats = Subject.GetLibraryStatistics();

        stats.VolumeDownloadedCount.Should().Be(1);
        stats.ChapterDownloadedCount.Should().Be(1);
        stats.VolumeFileCount.Should().Be(1);
        stats.VolumesWithFilesCount.Should().Be(1);
        stats.ChapterFileCount.Should().Be(0);
        stats.ChaptersWithFilesCount.Should().Be(0);
    }

    [Test]
    public void should_filter_work_kind_and_file_counts_by_root_folder()
    {
        var series1 = GivenSeries(path: "/tv/Show 1".AsOsAgnostic());
        var series2 = GivenSeries(path: "/tv2/Show 2".AsOsAgnostic());
        var released = DateTime.UtcNow.AddDays(-5);

        var volume1 = GivenChapter(series1.Id, releaseDateUtc: released, workFileId: 1, volumeNumber: 1, kind: WorkKind.Volume);
        var chapter1 = GivenChapter(series1.Id, releaseDateUtc: released, workFileId: 1, volumeNumber: 2);
        var volume2 = GivenChapter(series2.Id, releaseDateUtc: released, workFileId: 1, volumeNumber: 1, kind: WorkKind.Volume);
        var chapter2 = GivenChapter(series2.Id, releaseDateUtc: released, workFileId: 1, volumeNumber: 2);

        foreach (var series in new[] { series1, series2 })
        {
            GivenChapter(series.Id, releaseDateUtc: released, volumeNumber: 3, kind: WorkKind.Volume);
            GivenChapter(series.Id, releaseDateUtc: DateTime.UtcNow.AddDays(5), volumeNumber: 4, kind: WorkKind.Volume);
            GivenChapter(series.Id, releaseDateUtc: released, volumeNumber: 3);
            GivenChapter(series.Id, monitored: false, releaseDateUtc: DateTime.UtcNow.AddDays(5), volumeNumber: 4);
        }

        GivenWorkFile(series1.Id, 300, null, volume1);
        GivenWorkFile(series1.Id, 30, null, chapter1);
        GivenWorkFile(series2.Id, 500, null, volume2);
        GivenWorkFile(series2.Id, 50, null, chapter2);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter { RootFolderPaths = new List<string> { "/tv".AsOsAgnostic() } });

        stats.VolumeTotalCount.Should().Be(3);
        stats.VolumeMonitoredCount.Should().Be(3);
        stats.VolumeDownloadedCount.Should().Be(1);
        stats.VolumeMissingCount.Should().Be(1);
        stats.VolumeUnreleasedCount.Should().Be(1);
        stats.ChapterTotalCount.Should().Be(3);
        stats.ChapterMonitoredCount.Should().Be(2);
        stats.ChapterDownloadedCount.Should().Be(1);
        stats.ChapterMissingCount.Should().Be(1);
        stats.ChapterUnreleasedCount.Should().Be(1);
        stats.VolumeFileCount.Should().Be(1);
        stats.VolumeSizeOnDisk.Should().Be(300);
        stats.VolumesWithFilesCount.Should().Be(1);
        stats.ChapterFileCount.Should().Be(1);
        stats.ChapterSizeOnDisk.Should().Be(30);
        stats.ChaptersWithFilesCount.Should().Be(1);

        var none = Subject.GetLibraryStatistics(new StatisticsFilter { RootFolderPaths = new List<string> { "/none".AsOsAgnostic() } });

        none.VolumeTotalCount.Should().Be(0);
        none.VolumeMonitoredCount.Should().Be(0);
        none.VolumeDownloadedCount.Should().Be(0);
        none.VolumeMissingCount.Should().Be(0);
        none.VolumeUnreleasedCount.Should().Be(0);
        none.ChapterTotalCount.Should().Be(0);
        none.ChapterMonitoredCount.Should().Be(0);
        none.ChapterDownloadedCount.Should().Be(0);
        none.ChapterMissingCount.Should().Be(0);
        none.ChapterUnreleasedCount.Should().Be(0);
        none.VolumeFileCount.Should().Be(0);
        none.VolumeSizeOnDisk.Should().Be(0);
        none.VolumesWithFilesCount.Should().Be(0);
        none.ChapterFileCount.Should().Be(0);
        none.ChapterSizeOnDisk.Should().Be(0);
        none.ChaptersWithFilesCount.Should().Be(0);
    }

    [Test]
    public void should_classify_files_by_linked_works_regardless_of_count_rules()
    {
        var series = GivenSeries();
        var released = DateTime.UtcNow.AddDays(-5);

        var specialVolume = GivenChapter(series.Id, releaseDateUtc: released, workFileId: 1, volumeNumber: 0, kind: WorkKind.Volume);
        var otherEditionChapter = GivenChapter(series.Id, releaseDateUtc: released, workFileId: 1, volumeNumber: 1, inEdition: false);

        GivenWorkFile(series.Id, 100, null, specialVolume);
        GivenWorkFile(series.Id, 20, null, otherEditionChapter);
        GivenWorkFile(series.Id, 7);

        var stats = Subject.GetLibraryStatistics();

        stats.VolumeTotalCount.Should().Be(0);
        stats.ChapterTotalCount.Should().Be(0);
        stats.WorkFileCount.Should().Be(3);
        stats.SizeOnDisk.Should().Be(127);
        stats.VolumeFileCount.Should().Be(1);
        stats.VolumeSizeOnDisk.Should().Be(100);
        stats.VolumesWithFilesCount.Should().Be(1);
        stats.ChapterFileCount.Should().Be(1);
        stats.ChapterSizeOnDisk.Should().Be(20);
        stats.ChaptersWithFilesCount.Should().Be(1);
    }

    [Test]
    public void should_count_file_linked_to_volume_and_chapters_as_volume_file()
    {
        var series = GivenSeries();
        var released = DateTime.UtcNow.AddDays(-5);

        var volume = GivenChapter(series.Id, releaseDateUtc: released, workFileId: 1, volumeNumber: 1, kind: WorkKind.Volume);
        var chapter = GivenChapter(series.Id, releaseDateUtc: released, workFileId: 1, volumeNumber: 1);

        GivenWorkFile(series.Id, 200, null, volume, chapter);

        var stats = Subject.GetLibraryStatistics();

        stats.VolumeFileCount.Should().Be(1);
        stats.VolumeSizeOnDisk.Should().Be(200);
        stats.VolumesWithFilesCount.Should().Be(1);
        stats.ChapterFileCount.Should().Be(0);
        stats.ChapterSizeOnDisk.Should().Be(0);
        stats.ChaptersWithFilesCount.Should().Be(0);
    }

    [Test]
    public void should_count_chapters()
    {
        var series = GivenSeries();
        var released = DateTime.UtcNow.AddDays(-5);
        var unreleased = DateTime.UtcNow.AddDays(5);

        GivenChapter(series.Id, monitored: true, releaseDateUtc: released);
        GivenChapter(series.Id, monitored: true, releaseDateUtc: released, workFileId: 1);
        GivenChapter(series.Id, monitored: false, releaseDateUtc: released);
        GivenChapter(series.Id, monitored: true, releaseDateUtc: unreleased);
        GivenChapter(series.Id, monitored: true, releaseDateUtc: null);

        var stats = Subject.GetLibraryStatistics();

        stats.ChapterTotalCount.Should().Be(5);
        stats.ChapterMonitoredCount.Should().Be(4);
        stats.ChapterDownloadedCount.Should().Be(1);
        stats.ChapterMissingCount.Should().Be(2);
        stats.ChapterUnreleasedCount.Should().Be(1);
    }

    [Test]
    public void should_not_count_chapters_outside_edition()
    {
        var series = GivenSeries();
        var released = DateTime.UtcNow.AddDays(-5);

        GivenChapter(series.Id, monitored: true, releaseDateUtc: released);
        GivenChapter(series.Id, monitored: true, releaseDateUtc: released, inEdition: false);

        var stats = Subject.GetLibraryStatistics();

        stats.ChapterTotalCount.Should().Be(1);
        stats.ChapterMissingCount.Should().Be(1);
    }

    [Test]
    public void should_not_count_unreleased_chapter_with_file_as_unreleased()
    {
        var series = GivenSeries();

        GivenChapter(series.Id, monitored: true, releaseDateUtc: DateTime.UtcNow.AddDays(5), workFileId: 1);

        var stats = Subject.GetLibraryStatistics();

        stats.ChapterDownloadedCount.Should().Be(1);
        stats.ChapterUnreleasedCount.Should().Be(0);
    }

    [TestCase(false, 0)]
    [TestCase(true, 1)]
    public void should_count_missing_chapter_of_unmonitored_selected_edition_by_edition_gate(bool inMonitoredEdition, int missing)
    {
        var series = GivenSeries(monitored: false);

        GivenChapter(series.Id, monitored: true, releaseDateUtc: DateTime.UtcNow.AddDays(-5), inMonitoredEdition: inMonitoredEdition);

        var stats = Subject.GetLibraryStatistics();
        stats.ChapterTotalCount.Should().Be(1);
        stats.ChapterMissingCount.Should().Be(missing);
    }

    [Test]
    public void should_not_count_missing_chapter_when_chapter_has_file()
    {
        var series = GivenSeries();

        GivenChapter(series.Id, monitored: true, releaseDateUtc: DateTime.UtcNow.AddDays(-5), workFileId: 1);

        var stats = Subject.GetLibraryStatistics();

        stats.ChapterMissingCount.Should().Be(0);
    }

    [Test]
    public void should_sum_chapter_file_count_and_size_on_disk()
    {
        var series = GivenSeries();

        GivenWorkFile(series.Id, 100);
        GivenWorkFile(series.Id, 200);

        var stats = Subject.GetLibraryStatistics();

        stats.WorkFileCount.Should().Be(2);
        stats.SizeOnDisk.Should().Be(300);
    }

    [Test]
    public void should_count_series_and_files_per_quality_profile()
    {
        var profile1 = GivenQualityProfile();
        var profile2 = GivenQualityProfile();

        var series1 = GivenSeries(qualityProfileId: profile1.Id);
        GivenSeries(qualityProfileId: profile1.Id);

        GivenWorkFile(series1.Id, 100);
        GivenWorkFile(series1.Id, 200);

        var stats = Subject.GetLibraryStatistics();

        stats.QualityProfileStatistics.Should().HaveCount(2);

        var profile1Stats = stats.QualityProfileStatistics[0];
        profile1Stats.QualityProfileId.Should().Be(profile1.Id);
        profile1Stats.Name.Should().Be(profile1.Name);
        profile1Stats.SeriesCount.Should().Be(2);
        profile1Stats.WorkFileCount.Should().Be(2);
        profile1Stats.SizeOnDisk.Should().Be(300);

        var profile2Stats = stats.QualityProfileStatistics[1];
        profile2Stats.QualityProfileId.Should().Be(profile2.Id);
        profile2Stats.Name.Should().Be(profile2.Name);
        profile2Stats.SeriesCount.Should().Be(0);
        profile2Stats.WorkFileCount.Should().Be(0);
        profile2Stats.SizeOnDisk.Should().Be(0);
    }

    [Test]
    public void should_filter_series_counts_by_root_folder()
    {
        GivenSeries(path: "/tv/Show 1".AsOsAgnostic());
        GivenSeries(path: "/tv2/Show 2".AsOsAgnostic());
        GivenSeries(path: "/films/Show 3".AsOsAgnostic());

        Subject.GetLibraryStatistics().SeriesCount.Should().Be(3);
        Subject.GetLibraryStatistics(new StatisticsFilter { RootFolderPaths = new List<string> { "/tv".AsOsAgnostic() } }).SeriesCount.Should().Be(1);
        Subject.GetLibraryStatistics(new StatisticsFilter { RootFolderPaths = new List<string> { "/tv/".AsOsAgnostic() } }).SeriesCount.Should().Be(1);
        Subject.GetLibraryStatistics(new StatisticsFilter { RootFolderPaths = new List<string> { "/music".AsOsAgnostic() } }).SeriesCount.Should().Be(0);
    }

    [Test]
    public void should_filter_chapter_and_file_counts_by_root_folder()
    {
        var series1 = GivenSeries(path: "/tv/Show 1".AsOsAgnostic());
        var series2 = GivenSeries(path: "/tv2/Show 2".AsOsAgnostic());

        GivenChapter(series1.Id, monitored: true, releaseDateUtc: DateTime.UtcNow.AddDays(-5));
        GivenChapter(series2.Id, monitored: true, releaseDateUtc: DateTime.UtcNow.AddDays(-5));

        GivenWorkFile(series1.Id, 100, Quality.ScanMQ);
        GivenWorkFile(series2.Id, 200, Quality.HybridHQ);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter { RootFolderPaths = new List<string> { "/tv".AsOsAgnostic() } });

        stats.ChapterTotalCount.Should().Be(1);
        stats.ChapterMissingCount.Should().Be(1);
        stats.CompletedSeriesCount.Should().Be(0);
        stats.WorkFileCount.Should().Be(1);
        stats.SizeOnDisk.Should().Be(100);
        stats.QualityStatistics.Should().HaveCount(1);
        stats.QualityStatistics[0].Quality.Should().Be(Quality.ScanMQ);
    }

    [Test]
    public void should_keep_all_quality_profiles_when_filtering_by_root_folder()
    {
        var profile1 = GivenQualityProfile();
        var profile2 = GivenQualityProfile();

        var series1 = GivenSeries(qualityProfileId: profile1.Id, path: "/tv/Show 1".AsOsAgnostic());
        var series2 = GivenSeries(qualityProfileId: profile2.Id, path: "/tv2/Show 2".AsOsAgnostic());

        GivenWorkFile(series1.Id, 100);
        GivenWorkFile(series2.Id, 200);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter { RootFolderPaths = new List<string> { "/tv".AsOsAgnostic() } });

        stats.QualityProfileStatistics.Should().HaveCount(2);

        var profile1Stats = stats.QualityProfileStatistics[0];
        profile1Stats.SeriesCount.Should().Be(1);
        profile1Stats.WorkFileCount.Should().Be(1);
        profile1Stats.SizeOnDisk.Should().Be(100);

        var profile2Stats = stats.QualityProfileStatistics[1];
        profile2Stats.SeriesCount.Should().Be(0);
        profile2Stats.WorkFileCount.Should().Be(0);
        profile2Stats.SizeOnDisk.Should().Be(0);
    }

    [Test]
    public void should_count_series_and_files_per_tag()
    {
        var hdTag = GivenTag("hd");
        var animeTag = GivenTag("anime");
        GivenTag("unused");

        var series1 = GivenSeries(tags: new HashSet<int> { hdTag.Id });
        var series2 = GivenSeries(tags: new HashSet<int> { hdTag.Id, animeTag.Id });
        GivenSeries();

        GivenWorkFile(series1.Id, 100);
        GivenWorkFile(series2.Id, 200);

        var stats = Subject.GetLibraryStatistics();

        stats.TagStatistics.Should().HaveCount(3);

        var animeStats = stats.TagStatistics[0];
        animeStats.Label.Should().Be("anime");
        animeStats.SeriesCount.Should().Be(1);
        animeStats.WorkFileCount.Should().Be(1);
        animeStats.SizeOnDisk.Should().Be(200);

        var hdStats = stats.TagStatistics[1];
        hdStats.Label.Should().Be("hd");
        hdStats.SeriesCount.Should().Be(2);
        hdStats.WorkFileCount.Should().Be(2);
        hdStats.SizeOnDisk.Should().Be(300);

        var unusedStats = stats.TagStatistics[2];
        unusedStats.Label.Should().Be("unused");
        unusedStats.SeriesCount.Should().Be(0);
        unusedStats.WorkFileCount.Should().Be(0);
        unusedStats.SizeOnDisk.Should().Be(0);
    }

    [Test]
    public void should_keep_all_tags_when_filtering_by_root_folder()
    {
        var tag = GivenTag("hd");

        var series1 = GivenSeries(path: "/tv/Show 1".AsOsAgnostic(), tags: new HashSet<int> { tag.Id });
        var series2 = GivenSeries(path: "/tv2/Show 2".AsOsAgnostic(), tags: new HashSet<int> { tag.Id });

        GivenWorkFile(series1.Id, 100);
        GivenWorkFile(series2.Id, 200);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter { RootFolderPaths = new List<string> { "/tv".AsOsAgnostic() } });

        stats.TagStatistics.Should().HaveCount(1);
        stats.TagStatistics[0].SeriesCount.Should().Be(1);
        stats.TagStatistics[0].WorkFileCount.Should().Be(1);
        stats.TagStatistics[0].SizeOnDisk.Should().Be(100);
    }

    [TestCase(true, 1, 100)]
    [TestCase(false, 2, 200)]
    public void should_filter_by_monitored(bool monitored, int seriesCount, long size)
    {
        var unavailable = GivenSeries();
        unavailable.SelectedCollectionId = null;
        Db.Update(unavailable);
        GivenWorkFile(GivenSeries(monitored: true).Id, 100);
        GivenWorkFile(GivenSeries(monitored: false).Id, 200);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter { Monitored = monitored });

        stats.SeriesCount.Should().Be(seriesCount);
        stats.SizeOnDisk.Should().Be(size);
    }

    [Test]
    public void should_filter_by_quality_profile()
    {
        var profile1 = GivenQualityProfile();
        var profile2 = GivenQualityProfile();

        var series1 = GivenSeries(qualityProfileId: profile1.Id);
        var series2 = GivenSeries(qualityProfileId: profile2.Id);

        GivenWorkFile(series1.Id, 100);
        GivenWorkFile(series2.Id, 200);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter { QualityProfileIds = new List<int> { profile2.Id } });

        stats.SeriesCount.Should().Be(1);
        stats.WorkFileCount.Should().Be(1);
        stats.SizeOnDisk.Should().Be(200);
    }

    [Test]
    public void should_filter_by_series_type()
    {
        var comic = GivenSeries(seriesType: SeriesType.Comic);
        var manga = GivenSeries(seriesType: SeriesType.Manga);

        GivenWorkFile(comic.Id, 100);
        GivenWorkFile(manga.Id, 200);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter { SeriesTypes = new List<SeriesType> { SeriesType.Comic } });

        stats.SeriesCount.Should().Be(1);
        stats.ComicSeriesCount.Should().Be(1);
        stats.MangaSeriesCount.Should().Be(0);
        stats.WorkFileCount.Should().Be(1);
        stats.SizeOnDisk.Should().Be(100);
    }

    [Test]
    public void should_filter_by_tag()
    {
        var tag = GivenTag("4k");
        var otherTag = GivenTag("kids");

        var tagged = GivenSeries(tags: new HashSet<int> { tag.Id });
        var otherTagged = GivenSeries(tags: new HashSet<int> { otherTag.Id });
        GivenSeries();

        GivenWorkFile(tagged.Id, 100);
        GivenWorkFile(otherTagged.Id, 200);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter { TagIds = new List<int> { tag.Id } });

        stats.SeriesCount.Should().Be(1);
        stats.WorkFileCount.Should().Be(1);
        stats.SizeOnDisk.Should().Be(100);

        stats.TagStatistics.Should().HaveCount(2);
        stats.TagStatistics[0].Label.Should().Be("4k");
        stats.TagStatistics[0].SeriesCount.Should().Be(1);
        stats.TagStatistics[1].Label.Should().Be("kids");
        stats.TagStatistics[1].SeriesCount.Should().Be(0);
    }

    [Test]
    public void should_filter_by_multiple_root_folders()
    {
        var series1 = GivenSeries(path: "/tv/Show 1".AsOsAgnostic());
        var series2 = GivenSeries(path: "/films/Show 2".AsOsAgnostic());
        GivenSeries(path: "/tv2/Show 3".AsOsAgnostic());

        GivenWorkFile(series1.Id, 100);
        GivenWorkFile(series2.Id, 200);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter
        {
            RootFolderPaths = new List<string> { "/tv".AsOsAgnostic(), "/films".AsOsAgnostic() }
        });

        stats.SeriesCount.Should().Be(2);
        stats.WorkFileCount.Should().Be(2);
        stats.SizeOnDisk.Should().Be(300);
    }

    [Test]
    public void should_filter_by_multiple_tags()
    {
        var tag1 = GivenTag("4k");
        var tag2 = GivenTag("kids");

        var series1 = GivenSeries(tags: new HashSet<int> { tag1.Id });
        var series2 = GivenSeries(tags: new HashSet<int> { tag2.Id });
        GivenSeries();

        GivenWorkFile(series1.Id, 100);
        GivenWorkFile(series2.Id, 200);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter
        {
            TagIds = new List<int> { tag1.Id, tag2.Id }
        });

        stats.SeriesCount.Should().Be(2);
        stats.WorkFileCount.Should().Be(2);
        stats.SizeOnDisk.Should().Be(300);
    }

    [Test]
    public void should_filter_by_multiple_quality_profiles()
    {
        var profile1 = GivenQualityProfile();
        var profile2 = GivenQualityProfile();
        var profile3 = GivenQualityProfile();

        GivenSeries(qualityProfileId: profile1.Id);
        GivenSeries(qualityProfileId: profile2.Id);
        GivenSeries(qualityProfileId: profile3.Id);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter
        {
            QualityProfileIds = new List<int> { profile1.Id, profile3.Id }
        });

        stats.SeriesCount.Should().Be(2);
    }

    [Test]
    public void should_filter_by_multiple_series_types()
    {
        GivenSeries(seriesType: SeriesType.Manga);
        GivenSeries(seriesType: SeriesType.Manhwa);
        GivenSeries(seriesType: SeriesType.Comic);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter
        {
            SeriesTypes = new List<SeriesType> { SeriesType.Manhwa, SeriesType.Comic }
        });

        stats.SeriesCount.Should().Be(2);
        stats.ManhwaSeriesCount.Should().Be(1);
        stats.ComicSeriesCount.Should().Be(1);
        stats.MangaSeriesCount.Should().Be(0);
    }

    [Test]
    public void should_exclude_root_folders()
    {
        GivenSeries(path: "/tv/Show 1".AsOsAgnostic());
        GivenSeries(path: "/tv2/Show 2".AsOsAgnostic());
        GivenSeries(path: "/films/Show 3".AsOsAgnostic());

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter
        {
            RootFolderPaths = new List<string> { "/tv".AsOsAgnostic() },
            RootFolderPathsNot = true
        });

        stats.SeriesCount.Should().Be(2);
    }

    [Test]
    public void should_exclude_tags()
    {
        var tag1 = GivenTag("4k");
        var tag2 = GivenTag("kids");

        GivenSeries(tags: new HashSet<int> { tag1.Id });
        GivenSeries(tags: new HashSet<int> { tag2.Id });
        GivenSeries();

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter
        {
            TagIds = new List<int> { tag1.Id, tag2.Id },
            TagIdsNot = true
        });

        stats.SeriesCount.Should().Be(1);
    }

    [Test]
    public void should_exclude_quality_profiles()
    {
        var profile1 = GivenQualityProfile();
        var profile2 = GivenQualityProfile();

        GivenSeries(qualityProfileId: profile1.Id);
        GivenSeries(qualityProfileId: profile2.Id);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter
        {
            QualityProfileIds = new List<int> { profile1.Id },
            QualityProfileIdsNot = true
        });

        stats.SeriesCount.Should().Be(1);
    }

    [Test]
    public void should_exclude_series_types()
    {
        GivenSeries(seriesType: SeriesType.Manga);
        GivenSeries(seriesType: SeriesType.Manhwa);
        GivenSeries(seriesType: SeriesType.Comic);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter
        {
            SeriesTypes = new List<SeriesType> { SeriesType.Comic },
            SeriesTypesNot = true
        });

        stats.SeriesCount.Should().Be(2);
        stats.ComicSeriesCount.Should().Be(0);
    }

    [Test]
    public void should_combine_filters()
    {
        var tag = GivenTag("4k");

        var taggedMonitored = GivenSeries(monitored: true, tags: new HashSet<int> { tag.Id });
        var taggedUnmonitored = GivenSeries(monitored: false, tags: new HashSet<int> { tag.Id });
        GivenSeries(monitored: true);

        GivenWorkFile(taggedMonitored.Id, 100);
        GivenWorkFile(taggedUnmonitored.Id, 200);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter { TagIds = new List<int> { tag.Id }, Monitored = true });

        stats.SeriesCount.Should().Be(1);
        stats.WorkFileCount.Should().Be(1);
        stats.SizeOnDisk.Should().Be(100);
    }

    [Test]
    public void should_count_chapter_files_per_quality()
    {
        var series = GivenSeries();

        GivenWorkFile(series.Id, 100, Quality.ScanMQ);
        GivenWorkFile(series.Id, 200, Quality.ScanMQ);
        GivenWorkFile(series.Id, 400, Quality.HybridHQ);

        var stats = Subject.GetLibraryStatistics();

        stats.QualityStatistics.Should().HaveCount(2);

        var hdtvStats = stats.QualityStatistics[0];
        hdtvStats.Quality.Should().Be(Quality.ScanMQ);
        hdtvStats.WorkFileCount.Should().Be(2);
        hdtvStats.SizeOnDisk.Should().Be(300);

        var blurayStats = stats.QualityStatistics[1];
        blurayStats.Quality.Should().Be(Quality.HybridHQ);
        blurayStats.WorkFileCount.Should().Be(1);
        blurayStats.SizeOnDisk.Should().Be(400);
    }
}
