using Pniyot.Domain.Common;

namespace Pniyot.Domain.Requests;

public sealed record RequestStatusChanged(
    int RequestId,
    RequestStatus PreviousStatus,
    RequestStatus NewStatus,
    string ChangedBy,
    DateTime ChangedAt) : IDomainEvent;
