using Microsoft.EntityFrameworkCore;
using Pniyot.Application.Common;
using Pniyot.Application.Requests.Summary;

namespace Pniyot.Application.Requests.Queries;

public sealed class RequestQueryService(
    IPniyotDbContext db,
    IRequestSearch search,
    IRequestSummaryCache summaryCache,
    TimeProvider timeProvider)
{
    public async Task<PagedResult<RequestDto>> GetPageAsync(RequestListQuery query, CancellationToken ct)
    {
        var filtered = db.Requests.AsNoTracking().ApplyFilters(query, search);

        var totalCount = await filtered.TagWith("RequestList:Count").CountAsync(ct);
        if (totalCount == 0)
        {
            return new PagedResult<RequestDto>([], query.Page, query.PageSize, 0);
        }

        var items = await filtered
            .ApplySorting(query.SortBy, query.SortDirection)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(RequestMappings.ToDtoExpression)
            .TagWith("RequestList:Page")
            .ToListAsync(ct);

        return new PagedResult<RequestDto>(items, query.Page, query.PageSize, totalCount);
    }

    public Task<RequestDetailsDto?> GetByIdAsync(int id, CancellationToken ct) =>
        db.Requests.AsNoTracking()
            .Where(r => r.Id == id)
            .Select(RequestMappings.ToDetailsDtoExpression)
            .SingleOrDefaultAsync(ct);

    public async Task<IReadOnlyList<StatusChangeDto>?> GetHistoryAsync(int id, CancellationToken ct)
    {
        var history = await db.RequestStatusChanges.AsNoTracking()
            .Where(c => c.RequestId == id)
            .OrderBy(c => c.ChangedAt).ThenBy(c => c.Id)
            .Select(RequestMappings.ToStatusChangeDto)
            .TagWith("RequestHistory")
            .ToListAsync(ct);

        if (history.Count == 0 && !await db.Requests.AnyAsync(r => r.Id == id, ct))
        {
            return null;
        }

        return history;
    }

    public ValueTask<RequestSummaryDto> GetSummaryAsync(CancellationToken ct) =>
        summaryCache.GetOrCreateAsync(ComputeSummaryAsync, ct);

    private async ValueTask<RequestSummaryDto> ComputeSummaryAsync(CancellationToken ct)
    {
        var byStatus = await db.Requests.AsNoTracking()
            .GroupBy(r => r.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .TagWith("Summary:ByStatus")
            .ToListAsync(ct);

        var byPriority = await db.Requests.AsNoTracking()
            .GroupBy(r => r.Priority)
            .Select(g => new { Priority = g.Key, Count = g.Count() })
            .TagWith("Summary:ByPriority")
            .ToListAsync(ct);

        var topAssignees = (await db.Requests.AsNoTracking()
            .Where(r => r.Status != Domain.Requests.RequestStatus.Completed && r.AssignedTo != null)
            .GroupBy(r => r.AssignedTo!)
            .Select(g => new { AssignedTo = g.Key, OpenCount = g.Count() })
            .OrderByDescending(w => w.OpenCount).ThenBy(w => w.AssignedTo)
            .Take(RequestSummaryDto.TopAssigneeCount)
            .TagWith("Summary:TopAssignees")
            .ToListAsync(ct))
            .Select(w => new AssigneeWorkload(w.AssignedTo, w.OpenCount))
            .ToList();

        var statusCounts = Enum.GetValues<Domain.Requests.RequestStatus>()
            .Select(s => new StatusCount(s, byStatus.FirstOrDefault(x => x.Status == s)?.Count ?? 0))
            .ToList();
        var priorityCounts = Enum.GetValues<Domain.Requests.RequestPriority>()
            .Select(p => new PriorityCount(p, byPriority.FirstOrDefault(x => x.Priority == p)?.Count ?? 0))
            .ToList();

        return new RequestSummaryDto(
            Total: statusCounts.Sum(s => s.Count),
            ByStatus: statusCounts,
            ByPriority: priorityCounts,
            TopAssignees: topAssignees,
            GeneratedAt: timeProvider.GetUtcNow().UtcDateTime);
    }
}
