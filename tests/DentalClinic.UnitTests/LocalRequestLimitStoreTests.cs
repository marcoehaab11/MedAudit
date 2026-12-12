using DentalClinic.Infrastructure.Security;

namespace DentalClinic.UnitTests;

public sealed class LocalRequestLimitStoreTests
{
    [Fact]
    public async Task RejectedQuotaDoesNotChargeTheOtherQuotas()
    {
        var time = new ManualTime();
        var store = new LocalRequestLimitStore(time);
        var account = new RequestQuota("account", 1, 10);
        var device = new RequestQuota("device", 2, 20);

        Assert.Equal(0, await store.TryAcquireAsync([account, device]));
        Assert.Equal(10, await store.TryAcquireAsync([account, device]));
        Assert.Equal(0, await store.TryAcquireAsync([device]));
        Assert.Equal(20, await store.TryAcquireAsync([device]));

        time.Advance(10);
        Assert.Equal(10, await store.TryAcquireAsync([account, device]));
        Assert.Equal(0, await store.TryAcquireAsync([account]));
        time.Advance(10);
        Assert.Equal(0, await store.TryAcquireAsync([account, device]));
    }

    [Fact]
    public async Task ConcurrentRequestsShareASingleLimit()
    {
        var store = new LocalRequestLimitStore(new ManualTime());
        var responses = await Task.WhenAll(Enumerable.Range(0, 32)
            .Select(_ => Task.Run(() => store.TryAcquireAsync([new("device", 8, 60)]))));

        Assert.Equal(8, responses.Count(wait => wait == 0));
        Assert.All(responses.Where(wait => wait > 0), wait => Assert.Equal(60, wait));
    }

    private sealed class ManualTime : TimeProvider
    {
        private long seconds;
        public override long TimestampFrequency => 1;
        public override long GetTimestamp() => seconds;
        public void Advance(int increment) => seconds += increment;
    }
}
