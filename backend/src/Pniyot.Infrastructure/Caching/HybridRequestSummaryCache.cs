using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Pniyot.Application.Requests.Summary;

namespace Pniyot.Infrastructure.Caching;

// The summary is stored under a key that includes a "generation". A status change starts a new generation
// instead of deleting the entry. Why: a summary that started computing before the change can finish after it.
// With a plain delete it would write the old numbers back; here it writes them under the old generation,
// which nobody reads anymore.
public sealed partial class HybridRequestSummaryCache(
    HybridCache cache,
    IOptions<RequestSummaryCacheOptions> options,
    ILogger<HybridRequestSummaryCache> logger) : IRequestSummaryCache
{
    internal const string GenerationKey = "requests:summary:generation";
    internal const string KeyPrefix = "requests:summary:v2:";

    private readonly HybridCacheEntryOptions _summaryOptions = CreateEntryOptions(options.Value, options.Value.Expiration);
    private readonly HybridCacheEntryOptions _generationOptions = CreateEntryOptions(options.Value, TimeSpan.FromDays(30));

    public async ValueTask<RequestSummaryDto> GetOrCreateAsync(
        Func<CancellationToken, ValueTask<RequestSummaryDto>> factory, CancellationToken ct)
    {
        var generation = await cache.GetOrCreateAsync(
            GenerationKey, _ => ValueTask.FromResult(NewGeneration()), _generationOptions, cancellationToken: ct);

        return await cache.GetOrCreateAsync(KeyPrefix + generation, factory, _summaryOptions, cancellationToken: ct);
    }

    public async ValueTask InvalidateAsync(CancellationToken ct)
    {
        try
        {
            await cache.SetAsync(GenerationKey, NewGeneration(), _generationOptions, cancellationToken: ct);
        }
        // Redis being down shouldn't fail a status change that is already saved; the entry expires anyway.
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogInvalidationFailed(ex);
        }
    }

    private static string NewGeneration() => Guid.NewGuid().ToString("N");

    // LocalExpiration = 0 turns off the in-memory copy. With several API instances that copy
    // would keep serving old numbers after another instance invalidated Redis.
    private static HybridCacheEntryOptions CreateEntryOptions(RequestSummaryCacheOptions o, TimeSpan expiration) => new()
    {
        Expiration = expiration,
        LocalCacheExpiration = o.LocalExpiration > TimeSpan.Zero ? o.LocalExpiration : null,
        Flags = o.LocalExpiration > TimeSpan.Zero ? null : HybridCacheEntryFlags.DisableLocalCache,
    };

    [LoggerMessage(Level = LogLevel.Warning, Message = "Summary cache invalidation failed; the entry will expire on its own")]
    private partial void LogInvalidationFailed(Exception exception);
}
