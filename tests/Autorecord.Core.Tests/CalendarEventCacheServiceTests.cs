using Autorecord.Core.Calendar;
using Autorecord.Core.Settings;

namespace Autorecord.Core.Tests;

public sealed class CalendarEventCacheServiceTests
{
    [Fact]
    public async Task SaveAsyncThenLoadAsyncReturnsEventsForSameCalendarSettings()
    {
        var root = CreateTempRoot();
        var cache = new CalendarEventCacheService(Path.Combine(root, "calendar-cache.json"));
        var settings = new AppSettings
        {
            CalendarUrl = "https://example.com/calendar.ics",
            RecordingMode = RecordingMode.TaggedEvents,
            EventTag = "record"
        };
        var startsAt = new DateTimeOffset(2026, 5, 19, 12, 0, 0, TimeSpan.FromHours(3));
        var events = new[]
        {
            new CalendarEvent("record call", startsAt, startsAt.AddHours(1))
        };

        await cache.SaveAsync(settings, events, CancellationToken.None);
        var loaded = await cache.LoadAsync(settings, CancellationToken.None);

        Assert.Single(loaded);
        Assert.Equal(events[0], loaded[0]);
    }

    [Fact]
    public async Task LoadAsyncReturnsEmptyWhenCalendarSettingsChanged()
    {
        var root = CreateTempRoot();
        var cache = new CalendarEventCacheService(Path.Combine(root, "calendar-cache.json"));
        var settings = new AppSettings
        {
            CalendarUrl = "https://example.com/calendar.ics",
            RecordingMode = RecordingMode.TaggedEvents,
            EventTag = "record"
        };
        var startsAt = new DateTimeOffset(2026, 5, 19, 12, 0, 0, TimeSpan.Zero);
        await cache.SaveAsync(
            settings,
            [new CalendarEvent("record call", startsAt, startsAt.AddHours(1))],
            CancellationToken.None);

        var loaded = await cache.LoadAsync(
            settings with { EventTag = "other" },
            CancellationToken.None);

        Assert.Empty(loaded);
    }

    [Fact]
    public async Task LoadAsyncReturnsEmptyForCorruptCache()
    {
        var root = CreateTempRoot();
        var path = Path.Combine(root, "calendar-cache.json");
        await File.WriteAllTextAsync(path, "{not json");
        var cache = new CalendarEventCacheService(path);

        var loaded = await cache.LoadAsync(
            new AppSettings { CalendarUrl = "https://example.com/calendar.ics" },
            CancellationToken.None);

        Assert.Empty(loaded);
    }

    private static string CreateTempRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return root;
    }
}
