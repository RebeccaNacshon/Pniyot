using Pniyot.Domain.Requests;

namespace Pniyot.Application.Requests.StatusChanges;

public enum StatusChangeOutcome
{
    Updated,
    NotFound,
    Conflict,
    InvalidTransition,
}

public sealed record StatusChangeResult(
    int Id,
    StatusChangeOutcome Outcome,
    RequestDto? Request = null,
    string? Error = null,
    IReadOnlyList<RequestStatus>? AllowedStatuses = null)
{
    public static StatusChangeResult Updated(RequestDto request) => new(request.Id, StatusChangeOutcome.Updated, request);

    public static StatusChangeResult NotFound(int id) =>
        new(id, StatusChangeOutcome.NotFound, Error: $"פנייה {id} לא נמצאה.");

    public static StatusChangeResult Conflict(RequestDto current) =>
        new(current.Id, StatusChangeOutcome.Conflict, current,
            $"פנייה {current.Id} שונתה בינתיים על ידי משתמש אחר (הסטטוס כעת: {current.Status.ToHebrew()}, גרסה {current.Version}).");

    public static StatusChangeResult InvalidTransition(RequestDto current, string error) =>
        new(current.Id, StatusChangeOutcome.InvalidTransition, current, error, StatusTransitions.AllowedFrom(current.Status));
}

public sealed record BulkStatusChangeItemResult(
    int Id,
    StatusChangeOutcome Outcome,
    ulong? Version,
    RequestStatus? CurrentStatus,
    string? Error)
{
    public static BulkStatusChangeItemResult From(StatusChangeResult r) =>
        new(r.Id, r.Outcome, r.Request?.Version, r.Request?.Status, r.Error);
}

public sealed record BulkStatusChangeResult(
    RequestStatus Status,
    int Requested,
    int Succeeded,
    int Failed,
    IReadOnlyList<BulkStatusChangeItemResult> Results);
