using Pniyot.Application.Requests.Queries;
using Pniyot.Domain.Requests;

namespace Pniyot.UnitTests.Queries;

public sealed class RequestSortingTests
{
    private static readonly DateTime Now = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData(SortDirection.Asc)]
    [InlineData(SortDirection.Desc)]
    public void Equal_sort_keys_are_ordered_by_id_so_paging_is_stable(SortDirection direction)
    {
        var requests = Enumerable.Range(1, 5)
            .Select(_ => Request.Create("Title", "Org", null, RequestPriority.Medium, null, Now))
            .ToList();
        for (var i = 0; i < requests.Count; i++)
        {
            typeof(Request).GetProperty(nameof(Request.Id))!.SetValue(requests[i], 5 - i);
        }

        var ids = requests.AsQueryable().ApplySorting(RequestSortField.Priority, direction).Select(r => r.Id).ToList();

        Assert.Equal(direction == SortDirection.Asc ? [1, 2, 3, 4, 5] : [5, 4, 3, 2, 1], ids);
    }

    [Fact]
    public void Priority_sorts_by_meaning_not_alphabetically()
    {
        var requests = new[] { RequestPriority.Medium, RequestPriority.High, RequestPriority.Low }
            .Select(p => Request.Create("Title", "Org", null, p, null, Now))
            .AsQueryable();

        var sorted = requests.ApplySorting(RequestSortField.Priority, SortDirection.Asc).Select(r => r.Priority);

        Assert.Equal([RequestPriority.Low, RequestPriority.Medium, RequestPriority.High], sorted);
    }
}
