using Ical.Net;
using Ical.Net.CalendarComponents;
using Ical.Net.DataTypes;
using Ical.Net.Serialization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Comic;
using NzbDrone.Core.Tags;
using Sonarr.Http;

namespace Sonarr.Api.V5.Calendar;

[V5FeedController("calendar")]
public class CalendarFeedController : Controller
{
    private readonly IChapterService _chapterService;
    private readonly ISeriesService _seriesService;
    private readonly ITagService _tagService;

    public CalendarFeedController(IChapterService chapterService, ISeriesService seriesService, ITagService tagService)
    {
        _chapterService = chapterService;
        _seriesService = seriesService;
        _tagService = tagService;
    }

    [HttpGet("Sonarr.ics")]
    public Results<ContentHttpResult, NoContent> GetCalendarFeed(int pastDays = 7, int futureDays = 28, string tags = "", bool unmonitored = false, bool premieresOnly = false, bool asAllDay = false, bool includeSpecials = true)
    {
        var start = DateTime.Today.AddDays(-pastDays);
        var end = DateTime.Today.AddDays(futureDays);
        var parsedTags = new List<int>();

        if (tags.IsNotNullOrWhiteSpace())
        {
            parsedTags.AddRange(tags.Split(',').Select(_tagService.GetTag).Select(t => t.Id));
        }

        var chapters = _chapterService.ChaptersBetweenDates(start, end, unmonitored, includeSpecials);
        var allSeries = _seriesService.GetAllSeries();
        var calendar = new Ical.Net.Calendar
        {
            ProductId = "-//sonarr.tv//Sonarr//EN"
        };

        var calendarName = "Sonarr Manga Schedule";
        calendar.AddProperty(new CalendarProperty("NAME", calendarName));
        calendar.AddProperty(new CalendarProperty("X-WR-CALNAME", calendarName));

        foreach (var chapter in chapters.OrderBy(v => v.ReleaseDateUtc!.Value))
        {
            var series = allSeries.SingleOrDefault(s => s.Id == chapter.SeriesId);

            if (series == null)
            {
                continue;
            }

            if (premieresOnly && (chapter.VolumeNumber == 0 || chapter.ChapterNumber != 1))
            {
                continue;
            }

            if (parsedTags.Any() && parsedTags.None(series.Tags.Contains))
            {
                continue;
            }

            var occurrence = calendar.Create<CalendarEvent>();
            occurrence.Uid = "NzbDrone_chapter_" + chapter.Id;
            occurrence.Status = chapter.HasFile ? EventStatus.Confirmed : EventStatus.Tentative;
            occurrence.Description = chapter.Overview;
            occurrence.Categories = series.Publishers;

            if (asAllDay)
            {
                occurrence.Start = new CalDateTime(chapter.ReleaseDateUtc!.Value.ToLocalTime(), false);
            }
            else
            {
                occurrence.Start = new CalDateTime(chapter.ReleaseDateUtc!.Value, true);
                occurrence.End = new CalDateTime(chapter.ReleaseDateUtc.Value, true);
            }

            switch (series.Ordering)
            {
                case Order.Chronological:
                    occurrence.Summary = $"{series.Title} - {chapter.Title}";
                    break;
                default:
                    occurrence.Summary = $"{series.Title} - {chapter.VolumeNumber}x{chapter.ChapterNumber:00} - {chapter.Title}";
                    break;
            }
        }

        var serializer = new SerializerFactory().Build(calendar.GetType(), new SerializationContext()) as IStringSerializer;
        var icalendar = serializer?.SerializeToString(calendar);

        return icalendar is null ? TypedResults.NoContent() : TypedResults.Content(icalendar, "text/calendar");
    }
}
