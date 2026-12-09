namespace Pniyot.Infrastructure.Caching;

public sealed class RequestSummaryCacheOptions
{
    public const string SectionName = "Cache:Summary";

    public TimeSpan Expiration { get; init; } = TimeSpan.FromMinutes(1);

    // Off by default. A copy in each instance's memory is not cleared when another instance invalidates Redis,
    // so with several instances it would serve old numbers. Turn it on only for a single instance.
    public TimeSpan LocalExpiration { get; init; } = TimeSpan.Zero;
}
