using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Qualities;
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
        Mocker.SetConstant<IWorkLinkRepository>(Mocker.Resolve<WorkLinkRepository>());

        _series = GivenSeries(1, true);
        _magazine = GivenSeries(2, false);
    }

    private Series GivenSeries(int number, bool monitored)
    {
        var series = Builder<Series>.CreateNew()
                                    .With(s => s.ForeignSeriesId = new Guid($"00000000-0000-0000-0000-{number:000000000000}"))
                                    .With(s => s.TitleSlug = $"title-slug-{number}")
                                    .With(s => s.SelectedCollectionId = Db.Insert(new WorkCollection { Kind = WorkKind.Volume, Monitored = monitored }).Id)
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
            new Work { Id = chapter.Id, SeriesId = _magazine.Id, VolumeNumber = 2016, Monitored = monitoredInMagazine, InEdition = true, InMonitoredEdition = false }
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

    private void GivenFile(Series series, Work work, Quality quality = null, Work other = null)
    {
        var workFile = Db.Insert(new WorkFile
        {
            SeriesId = series.Id,
            RelativePath = $"{series.Id} - c809.cbz",
            Size = 1000,
            SceneName = "Series.Title.809",
            OriginalFilePath = "Series.Title.809/Series Title 809.cbz",
            Quality = new QualityModel(quality ?? Quality.RetailLQ),
            Languages = new List<Language> { Language.English },
            DateAdded = DateTime.UtcNow
        });

        Db.Insert(new WorkFileWork { WorkFileId = workFile.Id, WorkId = work.Id });

        if (other != null)
        {
            Db.Insert(new WorkFileWork { WorkFileId = workFile.Id, WorkId = other.Id });
        }
    }

    [Test]
    public void should_count_a_hardlinked_file_once()
    {
        var chapter = GivenSharedChapter(WorkFileState.Direct, true, true);
        GivenFile(_series, chapter);
        GivenFile(_magazine, chapter);

        var stats = Subject.GetLibraryStatistics();

        stats.WorkFileCount.Should().Be(1);
        stats.SizeOnDisk.Should().Be(1000);
    }

    [Test]
    public void should_count_a_hardlinked_file_once_per_quality()
    {
        var chapter = GivenSharedChapter(WorkFileState.Direct, true, true);
        GivenFile(_series, chapter);
        GivenFile(_magazine, chapter);

        var stats = Subject.GetLibraryStatistics();

        stats.QualityStatistics.Should().ContainSingle();
        stats.QualityStatistics.Single().WorkFileCount.Should().Be(1);
        stats.QualityStatistics.Single().SizeOnDisk.Should().Be(1000);
    }

    [Test]
    public void should_count_a_hardlinked_file_once_per_profile_and_tag()
    {
        var profile = Db.Insert(new NzbDrone.Core.Profiles.Qualities.QualityProfile { Name = "Any", Items = Qualities.QualityFixture.GetDefaultQualities(), FormatItems = new() });
        var tag = Db.Insert(new NzbDrone.Core.Tags.Tag { Label = "shared" });

        foreach (var series in new[] { _series, _magazine })
        {
            series.QualityProfileId = profile.Id;
            series.Tags = new HashSet<int> { tag.Id };
            Db.Update(series);
        }

        var chapter = GivenSharedChapter(WorkFileState.Direct, true, true);
        GivenFile(_series, chapter);
        GivenFile(_magazine, chapter);

        var stats = Subject.GetLibraryStatistics();

        stats.QualityProfileStatistics.Single(p => p.QualityProfileId == profile.Id).WorkFileCount.Should().Be(1);
        stats.TagStatistics.Single(t => t.TagId == tag.Id).WorkFileCount.Should().Be(1);
    }

    [Test]
    public void should_count_files_of_other_quality_twice()
    {
        var chapter = GivenSharedChapter(WorkFileState.Direct, true, true);
        GivenFile(_series, chapter);
        GivenFile(_magazine, chapter, Quality.ScanLQ);

        Subject.GetLibraryStatistics().WorkFileCount.Should().Be(2);
    }

    [Test]
    public void should_count_files_of_other_works_twice()
    {
        var chapter = GivenSharedChapter(WorkFileState.Direct, true, true);
        var other = GivenSharedChapter(WorkFileState.Direct, true, true);
        GivenFile(_series, chapter);
        GivenFile(_magazine, chapter, null, other);

        Subject.GetLibraryStatistics().WorkFileCount.Should().Be(2);
    }

    [Test]
    public void should_count_a_hardlinked_file_of_a_filtered_series()
    {
        var chapter = GivenSharedChapter(WorkFileState.Direct, true, true);
        GivenFile(_series, chapter);
        GivenFile(_magazine, chapter);

        var stats = Subject.GetLibraryStatistics(new StatisticsFilter { Monitored = false });

        stats.WorkFileCount.Should().Be(1);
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
