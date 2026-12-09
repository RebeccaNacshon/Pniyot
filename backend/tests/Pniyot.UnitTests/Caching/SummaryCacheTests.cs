using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Pniyot.Application.Requests.Summary;
using Pniyot.Infrastructure.Caching;

namespace Pniyot.UnitTests.Caching;

public sealed class SummaryCacheTests
{
    private readonly HybridRequestSummaryCache _cache = new(
        new ServiceCollection().AddHybridCache().Services.BuildServiceProvider().GetRequiredService<HybridCache>(),
        Options.Create(new RequestSummaryCacheOptions { LocalExpiration = TimeSpan.FromSeconds(10) }),
        NullLogger<HybridRequestSummaryCache>.Instance);

    [Fact]
    public async Task Second_read_comes_from_the_cache()
    {
        await _cache.GetOrCreateAsync(_ => ValueTask.FromResult(Summary(1)), CancellationToken.None);

        var second = await _cache.GetOrCreateAsync(_ => ValueTask.FromResult(Summary(2)), CancellationToken.None);

        Assert.Equal(1, second.Total);
    }

    [Fact]
    public async Task Summary_that_finishes_after_an_invalidation_does_not_come_back()
    {
        var release = new TaskCompletionSource();
        var slowRead = _cache.GetOrCreateAsync(async _ =>
        {
            await release.Task;
            return Summary(1); // computed before the status change
        }, CancellationToken.None).AsTask();

        await _cache.InvalidateAsync(CancellationToken.None); // the status change commits
        release.SetResult();
        await slowRead;

        var next = await _cache.GetOrCreateAsync(_ => ValueTask.FromResult(Summary(2)), CancellationToken.None);
        Assert.Equal(2, next.Total);
    }

    private static RequestSummaryDto Summary(int total) => new(total, [], [], [], DateTime.UtcNow);
}
