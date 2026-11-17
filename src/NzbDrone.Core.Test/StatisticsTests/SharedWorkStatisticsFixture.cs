using System;
using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Statistics;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Works;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.StatisticsTests;

[TestFixture]
public class SharedWorkStatisticsFixture : DbTest<StatisticsRepository, Series>
{
    private Series _series;
    private Series _magazine;

    [SetUp]
    public void Setup()
    {
        _series = GivenSeries(1, true);
        _magazine = GivenSeries(2, false);
    }

    private Series GivenSeries(int number, bool monitored)
    {
        var series = Builder<Series>.CreateNew()
                                    .With(s => s.ForeignSeriesId = new Guid($"00000000-0000-0000-0000-{number:000000000000}"))
                                    .With(s => s.TitleSlug = $"title-slug-{number}")
                                    .With(s => s.Monitored = monitored)
                                    .With(s => s.Path = $"/tv/Title {number}".AsOsAgnostic())
                                    .With(s => s.Tags = new HashSet<int>())
                                    .BuildNew();

        series.Id = Db.Insert(series).Id;

        return series;
    }

    private Work GivenSharedChapter(WorkFileState fileState, bool monitoredInSeries, bool monitoredInMagazine)
    {
        var chapter = Db.Insert(new Work
        {
            SeriesId = _series.Id,
            ForeignWorkId = Guid.NewGuid(),
            Kind = WorkKind.Chapter,
            Number = 809,
            VolumeNumber = 81,
            Monitored = monitoredInSeries,
            InEdition = true,
            ReleaseDateUtc = DateTime.UtcNow.AddYears(-8),
            FileState = fileState
        });

        Mocker.Resolve<WorkRepository>().InsertLinks(new[]
        {
            new Work { Id = chapter.Id, SeriesId = _magazine.Id, VolumeNumber = 2016, Monitored = monitoredInMagazine, InEdition = true }
        });

        return chapter;
    }

    [Test]
    public void should_count_a_chapter_shared_by_two_series_once()
    {
        GivenSharedChapter(WorkFileState.Direct, true, true);

        var stats = Subject.GetLibraryStatistics();

        stats.ChapterTotalCount.Should().Be(1);
        stats.ChapterMonitoredCount.Should().Be(1);
        stats.ChapterDownloadedCount.Should().Be(1);
    }

    [Test]
    public void should_count_shared_missing_chapter_once_when_one_series_monitors_it()
    {
        GivenSharedChapter(WorkFileState.Missing, true, false);

        var stats = Subject.GetLibraryStatistics();

        stats.ChapterTotalCount.Should().Be(1);
        stats.ChapterMonitoredCount.Should().Be(1);
        stats.ChapterMissingCount.Should().Be(1);
    }
}
