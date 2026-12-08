namespace Pniyot.Application.Requests.Summary;

public interface IRequestSummaryCache
{
    ValueTask<RequestSummaryDto> GetOrCreateAsync(
        Func<CancellationToken, ValueTask<RequestSummaryDto>> factory, CancellationToken ct);

    ValueTask InvalidateAsync(CancellationToken ct);
}
