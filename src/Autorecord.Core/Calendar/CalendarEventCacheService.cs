using System.Text.Json;
using Autorecord.Core.Settings;

namespace Autorecord.Core.Calendar;

public sealed class CalendarEventCacheService(string cachePath)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    public async Task<IReadOnlyList<CalendarEvent>> LoadAsync(
        AppSettings settings,
        CancellationToken cancellationToken)
    {
        try
        {
            if (!File.Exists(cachePath))
            {
                return [];
            }

            await using var stream = File.OpenRead(cachePath);
            var cache = await JsonSerializer.DeserializeAsync<CalendarEventCacheDocument>(
                stream,
                JsonOptions,
                cancellationToken);

            if (cache is null || !Matches(cache.Settings, settings))
            {
                return [];
            }

            return cache.Events
                .Select(item => new CalendarEvent(item.Title, item.StartsAt, item.EndsAt))
                .ToArray();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return [];
        }
    }

    public async Task SaveAsync(
        AppSettings settings,
        IReadOnlyList<CalendarEvent> events,
        CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(cachePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var document = new CalendarEventCacheDocument
        {
            Settings = CalendarEventCacheSettings.From(settings),
            SavedAt = DateTimeOffset.UtcNow,
            Events = events
                .Select(item => new CalendarEventCacheItem
                {
                    Title = item.Title,
                    StartsAt = item.StartsAt,
                    EndsAt = item.EndsAt
                })
                .ToArray()
        };

        var tempPath = $"{cachePath}.{Guid.NewGuid():N}.tmp";
        await using (var stream = new FileStream(
            tempPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true))
        {
            await JsonSerializer.SerializeAsync(stream, document, JsonOptions, cancellationToken);
        }

        File.Move(tempPath, cachePath, overwrite: true);
    }

    private static bool Matches(CalendarEventCacheSettings? cached, AppSettings current)
    {
        return cached is not null
            && string.Equals(cached.CalendarUrl, current.CalendarUrl, StringComparison.Ordinal)
            && cached.RecordingMode == current.RecordingMode
            && string.Equals(cached.EventTag ?? "", current.EventTag ?? "", StringComparison.Ordinal);
    }

    private sealed record CalendarEventCacheDocument
    {
        public CalendarEventCacheSettings? Settings { get; init; }
        public DateTimeOffset SavedAt { get; init; }
        public IReadOnlyList<CalendarEventCacheItem> Events { get; init; } = [];
    }

    private sealed record CalendarEventCacheSettings
    {
        public string CalendarUrl { get; init; } = "";
        public RecordingMode RecordingMode { get; init; }
        public string EventTag { get; init; } = "";

        public static CalendarEventCacheSettings From(AppSettings settings)
        {
            return new CalendarEventCacheSettings
            {
                CalendarUrl = settings.CalendarUrl,
                RecordingMode = settings.RecordingMode,
                EventTag = settings.EventTag
            };
        }
    }

    private sealed record CalendarEventCacheItem
    {
        public string Title { get; init; } = "";
        public DateTimeOffset StartsAt { get; init; }
        public DateTimeOffset EndsAt { get; init; }
    }
}
