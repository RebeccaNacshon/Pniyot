using Pniyot.Domain.Requests;

namespace Pniyot.Application.Requests.Summary;

public sealed record RequestSummaryDto(
    int Total,
    IReadOnlyList<StatusCount> ByStatus,
    IReadOnlyList<PriorityCount> ByPriority,
    IReadOnlyList<AssigneeWorkload> TopAssignees,
    DateTime GeneratedAt)
{
    public const int TopAssigneeCount = 5;
}

public sealed record StatusCount(RequestStatus Status, int Count);

public sealed record PriorityCount(RequestPriority Priority, int Count);

public sealed record AssigneeWorkload(string AssignedTo, int OpenCount);
