using System;
using FluentAssertions;
using NUnit.Framework;

namespace NzbDrone.Core.Test.StatisticsTests;

public partial class StatisticsRepositoryFixture
{
    [Test]
    public void should_count_issues_apart_from_chapters()
    {
        var manga = GivenSeries();
        var comic = GivenSeries();
        comic.ChapterTerm = "issue";
        Db.Update(comic);

        GivenWorkFile(manga.Id, 50, null, GivenChapter(manga.Id, workFileId: 1));
        GivenChapter(manga.Id, releaseDateUtc: DateTime.UtcNow.AddDays(-1));
        GivenWorkFile(comic.Id, 100, null, GivenChapter(comic.Id, workFileId: 1));
        GivenChapter(comic.Id, releaseDateUtc: DateTime.UtcNow.AddDays(-1));
        GivenChapter(comic.Id, releaseDateUtc: DateTime.UtcNow.AddDays(5));

        var stats = Subject.GetLibraryStatistics();

        stats.ChapterTotalCount.Should().Be(2);
        stats.ChapterMissingCount.Should().Be(1);
        stats.ChapterFileCount.Should().Be(1);
        stats.ChapterSizeOnDisk.Should().Be(50);
        stats.ChaptersWithFilesCount.Should().Be(1);
        stats.IssueTotalCount.Should().Be(3);
        stats.IssueMonitoredCount.Should().Be(3);
        stats.IssueDownloadedCount.Should().Be(1);
        stats.IssueMissingCount.Should().Be(1);
        stats.IssueUnreleasedCount.Should().Be(1);
        stats.IssueFileCount.Should().Be(1);
        stats.IssueSizeOnDisk.Should().Be(100);
        stats.IssuesWithFilesCount.Should().Be(1);
    }

    [TestCase(true, 2)]
    [TestCase(false, 1)]
    public void should_count_works_of_monitored_hidden_editions(bool inMonitoredEdition, int total)
    {
        var series = GivenSeries();

        GivenChapter(series.Id, releaseDateUtc: DateTime.UtcNow.AddDays(-1));
        GivenChapter(series.Id, releaseDateUtc: DateTime.UtcNow.AddDays(-1), inEdition: false, inMonitoredEdition: inMonitoredEdition);

        var stats = Subject.GetLibraryStatistics();

        stats.ChapterTotalCount.Should().Be(total);
        stats.ChapterMissingCount.Should().Be(total);
    }

    [Test]
    public void should_not_count_works_of_an_unmonitored_selected_edition_as_monitored()
    {
        var series = GivenSeries();

        GivenChapter(series.Id, releaseDateUtc: DateTime.UtcNow.AddDays(-1), inMonitoredEdition: false);

        var stats = Subject.GetLibraryStatistics();

        stats.ChapterTotalCount.Should().Be(1);
        stats.ChapterMonitoredCount.Should().Be(0);
        stats.ChapterMissingCount.Should().Be(0);
    }

    [TestCase(true, 0)]
    [TestCase(false, 1)]
    public void should_not_count_series_with_missing_works_of_monitored_hidden_editions_as_completed(bool inMonitoredEdition, int completed)
    {
        var series = GivenSeries();

        GivenChapter(series.Id, releaseDateUtc: DateTime.UtcNow.AddDays(-1), workFileId: 1);
        GivenChapter(series.Id, releaseDateUtc: DateTime.UtcNow.AddDays(-1), inEdition: false, inMonitoredEdition: inMonitoredEdition);

        var stats = Subject.GetLibraryStatistics();

        stats.CompletedSeriesCount.Should().Be(completed);
    }
}
