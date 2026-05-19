using Autorecord.Core.Calendar;
using Autorecord.Core.Settings;

namespace Autorecord.Core.Tests;

public sealed class CalendarSyncServiceTests
{
    [Fact]
    public async Task DownloadAsyncRetriesTransientHttpRequestException()
    {
        var attempts = 0;
        using var httpClient = new HttpClient(new FakeHttpMessageHandler(_ =>
        {
            attempts++;
            if (attempts == 1)
            {
                throw new HttpRequestException(
                    "The SSL connection could not be established, see inner exception.",
                    new IOException("The response ended prematurely."));
            }

            return new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """
BEGIN:VCALENDAR
BEGIN:VEVENT
SUMMARY:Retry call
DTSTART:20260506T150000Z
DTEND:20260506T160000Z
END:VEVENT
END:VCALENDAR
""")
            };
        }));
        var service = new CalendarSyncService(
            httpClient,
            maxDownloadAttempts: 2,
            delayAsync: (_, _) => Task.CompletedTask);

        var events = await service.DownloadAsync(
            new AppSettings { CalendarUrl = "https://example.com/calendar.ics" },
            CancellationToken.None);

        Assert.Equal(2, attempts);
        Assert.Single(events);
        Assert.Equal("Retry call", events[0].Title);
    }

    [Fact]
    public void FormatDownloadErrorIncludesInnerExceptionDetails()
    {
        var error = new HttpRequestException(
            "The SSL connection could not be established, see inner exception.",
            new IOException("The response ended prematurely."));

        var message = CalendarSyncService.FormatDownloadError(error);

        Assert.Contains("SSL", message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("The response ended prematurely", message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ParseIgnoresAllDayEvents()
    {
        var ics = """
BEGIN:VCALENDAR
BEGIN:VEVENT
SUMMARY:All day
DTSTART;VALUE=DATE:20260506
DTEND;VALUE=DATE:20260507
END:VEVENT
END:VCALENDAR
""";

        var events = CalendarSyncService.ParseEvents(ics, new AppSettings());

        Assert.Empty(events);
    }

    [Fact]
    public void ParseReturnsTimedEvents()
    {
        var ics = """
BEGIN:VCALENDAR
BEGIN:VEVENT
SUMMARY:Demo call
DTSTART:20260506T150000Z
DTEND:20260506T160000Z
END:VEVENT
END:VCALENDAR
""";

        var events = CalendarSyncService.ParseEvents(ics, new AppSettings()).ToList();

        Assert.Single(events);
        Assert.Equal("Demo call", events[0].Title);
        Assert.Equal(new DateTimeOffset(2026, 5, 6, 15, 0, 0, TimeSpan.Zero), events[0].StartsAt);
    }

    [Fact]
    public void TaggedModeKeepsOnlyEventsWithTagInTitle()
    {
        var ics = """
BEGIN:VCALENDAR
BEGIN:VEVENT
SUMMARY:Planning
DTSTART:20260506T150000Z
DTEND:20260506T160000Z
END:VEVENT
BEGIN:VEVENT
SUMMARY:record Interview
DTSTART:20260506T170000Z
DTEND:20260506T180000Z
END:VEVENT
END:VCALENDAR
""";
        var settings = new AppSettings { RecordingMode = RecordingMode.TaggedEvents, EventTag = "record" };

        var events = CalendarSyncService.ParseEvents(ics, settings).ToList();

        Assert.Single(events);
        Assert.Equal("record Interview", events[0].Title);
    }

    [Fact]
    public void TaggedModeWithEmptyTagReturnsNoEvents()
    {
        var ics = """
BEGIN:VCALENDAR
BEGIN:VEVENT
SUMMARY:Planning
DTSTART:20260506T150000Z
DTEND:20260506T160000Z
END:VEVENT
END:VCALENDAR
""";
        var settings = new AppSettings { RecordingMode = RecordingMode.TaggedEvents, EventTag = "" };

        var events = CalendarSyncService.ParseEvents(ics, settings).ToList();

        Assert.Empty(events);
    }

    [Fact]
    public void ParseKeepsFloatingTimesAsLocalWallClock()
    {
        var ics = """
BEGIN:VCALENDAR
BEGIN:VEVENT
SUMMARY:Local call
DTSTART:20260506T150000
DTEND:20260506T160000
END:VEVENT
END:VCALENDAR
""";

        var events = CalendarSyncService.ParseEvents(ics, new AppSettings()).ToList();

        Assert.Single(events);
        Assert.Equal(new DateTime(2026, 5, 6, 15, 0, 0), events[0].StartsAt.LocalDateTime);
        Assert.Equal(TimeZoneInfo.Local.GetUtcOffset(new DateTime(2026, 5, 6, 15, 0, 0)), events[0].StartsAt.Offset);
        Assert.Equal(new DateTime(2026, 5, 6, 16, 0, 0), events[0].EndsAt.LocalDateTime);
    }

    private sealed class FakeHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responseFactory)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(responseFactory(request));
        }
    }
}
