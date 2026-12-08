namespace Pniyot.Domain.Requests;

public sealed class RequestStatusChange
{
    public const int ChangedByMaxLength = 100;

    public long Id { get; private set; }
    public int RequestId { get; private set; }
    public RequestStatus PreviousStatus { get; private set; }
    public RequestStatus NewStatus { get; private set; }
    public DateTime ChangedAt { get; private set; }
    public string ChangedBy { get; private set; } = null!;

    private RequestStatusChange() { }

    public static RequestStatusChange From(RequestStatusChanged e) => new()
    {
        RequestId = e.RequestId,
        PreviousStatus = e.PreviousStatus,
        NewStatus = e.NewStatus,
        ChangedAt = e.ChangedAt,
        ChangedBy = e.ChangedBy,
    };
}
