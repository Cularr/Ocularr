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
using NzbDrone.Core.Works;
using Ocularr.Http;

namespace Ocularr.Api.V1.Calendar;

[V1FeedController("calendar")]
public class CalendarFeedController : Controller
{
    private readonly IWorkService _workService;
    private readonly ISeriesService _seriesService;
    private readonly ITagService _tagService;

    public CalendarFeedController(IWorkService workService, ISeriesService seriesService, ITagService tagService)
    {
        _workService = workService;
        _seriesService = seriesService;
        _tagService = tagService;
    }

    [HttpGet("Ocularr.ics")]
    public Results<ContentHttpResult, NoContent> GetCalendarFeed(int pastDays = 7, int futureDays = 28, string tags = "", bool unmonitored = false, bool firstChaptersOnly = false, bool asAllDay = false, bool includeSpecials = true)
    {
        var start = DateTime.Today.AddDays(-pastDays);
        var end = DateTime.Today.AddDays(futureDays);
        var parsedTags = new List<int>();

        if (tags.IsNotNullOrWhiteSpace())
        {
            parsedTags.AddRange(tags.Split(',').Select(_tagService.GetTag).Select(t => t.Id));
        }

        var chapters = _workService.WorksBetweenDates(start, end, unmonitored, includeSpecials);
        var allSeries = _seriesService.GetAllSeries();
        var calendar = new Ical.Net.Calendar
        {
            ProductId = "-//ocularr.ink//Ocularr//EN"
        };

        var calendarName = "Ocularr Manga Schedule";
        calendar.AddProperty(new CalendarProperty("NAME", calendarName));
        calendar.AddProperty(new CalendarProperty("X-WR-CALNAME", calendarName));

        var seriesById = allSeries.ToDictionary(s => s.Id);
        var shown = chapters.Where(w => seriesById.ContainsKey(w.SeriesId))
                            .Where(w => parsedTags.Empty() || parsedTags.Any(seriesById[w.SeriesId].Tags.Contains))
                            .GroupBy(w => w.Id)
                            .Select(g => WorkOwner.PickOwner(g, seriesById));

        foreach (var chapter in shown.OrderBy(v => v.ReleaseDateUtc!.Value))
        {
            var series = seriesById[chapter.SeriesId];

            if (firstChaptersOnly && (chapter.VolumeNumber == 0 || chapter.EffectiveNumber != 1))
            {
                continue;
            }

            var occurrence = calendar.Create<CalendarEvent>();
            occurrence.Uid = "NzbDrone_chapter_" + chapter.Id;
            occurrence.Status = chapter.HasFile ? EventStatus.Confirmed : EventStatus.Tentative;
            occurrence.Description = chapter.Overview;
            occurrence.Categories = series.GetPublisherNames();

            if (asAllDay)
            {
                occurrence.Start = new CalDateTime(chapter.ReleaseDateUtc!.Value, false);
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
                    occurrence.Summary = chapter.Title.IsNullOrWhiteSpace()
                        ? $"{series.Title} - {WorkNumberFormatter.Format(chapter)}"
                        : $"{series.Title} - {WorkNumberFormatter.Format(chapter)} - {chapter.Title}";
                    break;
            }
        }

        var serializer = new SerializerFactory().Build(calendar.GetType(), new SerializationContext()) as IStringSerializer;
        var icalendar = serializer?.SerializeToString(calendar);

        return icalendar is null ? TypedResults.NoContent() : TypedResults.Content(icalendar, "text/calendar");
    }
}
