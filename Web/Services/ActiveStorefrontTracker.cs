using System.Collections.Concurrent;

namespace Web.Services;

public sealed record ActiveStorefrontSnapshot(int Visitors, int Carts, DateTimeOffset UpdatedAt);

public sealed class ActiveStorefrontTracker
{
    private static readonly TimeSpan VisitorWindow = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan CartWindow = TimeSpan.FromMinutes(30);
    private readonly ConcurrentDictionary<string, VisitorActivity> activity = new(StringComparer.Ordinal);

    public void RecordActivity(string visitorId, bool hasCart, DateTimeOffset now)
    {
        activity.AddOrUpdate(
            visitorId,
            _ => new VisitorActivity(now, hasCart ? now : null),
            (_, current) => new VisitorActivity(now, hasCart ? now : null));

        var expiredBefore = now - CartWindow;
        foreach (var entry in activity)
        {
            if (entry.Value.LastSeen < expiredBefore)
                activity.TryRemove(entry.Key, out _);
        }
    }

    public ActiveStorefrontSnapshot GetSnapshot(DateTimeOffset now)
    {
        var visitorSince = now - VisitorWindow;
        var cartSince = now - CartWindow;
        var current = activity.Values;
        return new ActiveStorefrontSnapshot(
            current.Count(visitor => visitor.LastSeen >= visitorSince),
            current.Count(visitor => visitor.LastCartActivity is DateTimeOffset lastCartActivity && lastCartActivity >= cartSince),
            now);
    }

    private sealed record VisitorActivity(DateTimeOffset LastSeen, DateTimeOffset? LastCartActivity);
}
