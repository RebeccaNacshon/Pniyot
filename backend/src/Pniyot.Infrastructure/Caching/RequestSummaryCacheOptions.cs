namespace Pniyot.Infrastructure.Caching;

public sealed class RequestSummaryCacheOptions
{
    public const string SectionName = "Cache:Summary";

    public TimeSpan Expiration { get; init; } = TimeSpan.FromMinutes(1);

    public TimeSpan LocalExpiration { get; init; } = TimeSpan.FromSeconds(10);
}
