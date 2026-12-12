namespace DentalClinic.Infrastructure.Security;

public sealed class LocalRequestLimitStore(TimeProvider time) : IRequestLimitStore
{
    private const int MaximumCounters = 4096;
    private readonly Dictionary<string, Counter> counters = new(StringComparer.Ordinal);

    public Task<int> TryAcquireAsync(IReadOnlyList<RequestQuota> quotas)
    {
        lock (counters)
        {
            var now = time.GetTimestamp();
            var wait = 0;
            var newCounters = 0;
            foreach (var quota in quotas)
            {
                if (!counters.TryGetValue(quota.Key, out var counter))
                {
                    newCounters++;
                    continue;
                }

                var remaining = RemainingSeconds(counter, now);
                if (remaining > 0 && counter.Count >= quota.Limit)
                    wait = Math.Max(wait, (int)Math.Ceiling(remaining));
            }

            if (wait > 0)
                return Task.FromResult(wait);

            if (counters.Count + newCounters > MaximumCounters)
            {
                foreach (var item in counters)
                    if (RemainingSeconds(item.Value, now) <= 0)
                        counters.Remove(item.Key);

                var missing = quotas.Count(quota => !counters.ContainsKey(quota.Key));
                if (counters.Count + missing > MaximumCounters)
                    return Task.FromResult(1);
            }

            foreach (var quota in quotas)
            {
                if (counters.TryGetValue(quota.Key, out var counter) && RemainingSeconds(counter, now) > 0)
                    counters[quota.Key] = counter with { Count = counter.Count + 1 };
                else
                    counters[quota.Key] = new Counter(1, now, quota.WindowSeconds);
            }

            return Task.FromResult(0);
        }
    }

    private double RemainingSeconds(Counter counter, long now) =>
        counter.WindowSeconds - time.GetElapsedTime(counter.StartedAt, now).TotalSeconds;

    private readonly record struct Counter(int Count, long StartedAt, int WindowSeconds);
}
