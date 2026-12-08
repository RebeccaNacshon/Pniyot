using Pniyot.Domain.Requests;

namespace Pniyot.Application.Requests.Queries;

public enum RequestSortField
{
    CreatedAt,
    UpdatedAt,
    Priority,
    Status,
    Title,
    OrganizationName,
}

public enum SortDirection
{
    Asc,
    Desc,
}

public sealed class RequestListQuery
{
    public const int DefaultPageSize = 20;

    public string? Search { get; init; }

    public RequestStatus[]? Status { get; init; }

    public RequestPriority[]? Priority { get; init; }

    public string? OrganizationName { get; init; }

    public string? AssignedTo { get; init; }

    public DateTime? CreatedFrom { get; init; }

    public DateTime? CreatedTo { get; init; }

    public RequestSortField SortBy { get; init; } = RequestSortField.CreatedAt;

    public SortDirection SortDirection { get; init; } = SortDirection.Desc;

    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = DefaultPageSize;
}
