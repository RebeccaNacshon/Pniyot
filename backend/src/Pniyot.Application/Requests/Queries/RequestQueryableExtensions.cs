using System.Linq.Expressions;
using Pniyot.Domain.Requests;

namespace Pniyot.Application.Requests.Queries;

public static class RequestQueryableExtensions
{
    public static IQueryable<Request> ApplyFilters(this IQueryable<Request> requests, RequestListQuery query, IRequestSearch search)
    {
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            requests = search.Apply(requests, query.Search.Trim());
        }

        if (query.Status is { Length: > 0 } statuses)
        {
            requests = requests.Where(r => statuses.Contains(r.Status));
        }

        if (query.Priority is { Length: > 0 } priorities)
        {
            requests = requests.Where(r => priorities.Contains(r.Priority));
        }

        if (!string.IsNullOrWhiteSpace(query.OrganizationName))
        {
            var prefix = query.OrganizationName.Trim();
            requests = requests.Where(r => r.OrganizationName.StartsWith(prefix));
        }

        if (!string.IsNullOrWhiteSpace(query.AssignedTo))
        {
            var assignee = query.AssignedTo.Trim();
            requests = requests.Where(r => r.AssignedTo == assignee);
        }

        if (query.CreatedFrom is { } from)
        {
            var fromUtc = AsUtc(from);
            requests = requests.Where(r => r.CreatedAt >= fromUtc);
        }

        if (query.CreatedTo is { } to)
        {
            var toUtc = AsUtc(to);
            requests = requests.Where(r => r.CreatedAt <= toUtc);
        }

        return requests;
    }

    // Dates are stored in UTC. ASP.NET Core turns "...Z" into the server's local time,
    // so on a server that isn't in UTC the filter would shift by the offset.
    public static DateTime AsUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Local => value.ToUniversalTime(),
        DateTimeKind.Unspecified => DateTime.SpecifyKind(value, DateTimeKind.Utc),
        _ => value,
    };

    public static IOrderedQueryable<Request> ApplySorting(this IQueryable<Request> requests, RequestSortField field, SortDirection direction) =>
        field switch
        {
            RequestSortField.CreatedAt => requests.OrderBy(r => r.CreatedAt, direction),
            RequestSortField.UpdatedAt => requests.OrderBy(r => r.UpdatedAt, direction),
            RequestSortField.Priority => requests.OrderBy(r => r.Priority, direction),
            RequestSortField.Status => requests.OrderBy(r => r.Status, direction),
            RequestSortField.Title => requests.OrderBy(r => r.Title, direction),
            RequestSortField.OrganizationName => requests.OrderBy(r => r.OrganizationName, direction),
            _ => throw new ArgumentOutOfRangeException(nameof(field), field, "Unsupported sort field."),
        };

    private static IOrderedQueryable<Request> OrderBy<TKey>(
        this IQueryable<Request> requests, Expression<Func<Request, TKey>> key, SortDirection direction) =>
        direction == SortDirection.Asc
            ? requests.OrderBy(key).ThenBy(r => r.Id)
            : requests.OrderByDescending(key).ThenByDescending(r => r.Id);
}
