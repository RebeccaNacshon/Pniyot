using Pniyot.Domain.Requests;

namespace Pniyot.Application.Requests.StatusChanges;

public sealed record ChangeStatusCommand(RequestStatus Status, ulong ExpectedVersion);

public sealed record BulkChangeStatusCommand(RequestStatus Status, IReadOnlyList<BulkStatusChangeItem> Items);

public sealed record BulkStatusChangeItem(int Id, ulong ExpectedVersion);
