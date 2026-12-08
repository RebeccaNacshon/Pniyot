using Pniyot.Domain.Requests;

namespace Pniyot.Application.Requests;

public sealed record RequestDto(
    int Id,
    string Title,
    string OrganizationName,
    RequestStatus Status,
    RequestPriority Priority,
    string? AssignedTo,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    ulong Version);

// The list returns RequestDto; one request's page also needs the description, which the list does not load.
public sealed record RequestDetailsDto(
    int Id,
    string Title,
    string OrganizationName,
    string? Description,
    RequestStatus Status,
    RequestPriority Priority,
    string? AssignedTo,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    ulong Version);

public sealed record StatusChangeDto(
    long Id,
    RequestStatus PreviousStatus,
    RequestStatus NewStatus,
    DateTime ChangedAt,
    string ChangedBy);
