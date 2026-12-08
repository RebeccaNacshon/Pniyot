using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Pniyot.Application.Common;
using Pniyot.Application.Requests.Summary;
using Pniyot.Domain.Requests;

namespace Pniyot.Application.Requests.StatusChanges;

public sealed partial class StatusChangeService(
    IPniyotDbContext db,
    ICurrentUser currentUser,
    IRequestSummaryCache summaryCache,
    TimeProvider timeProvider,
    ILogger<StatusChangeService> logger)
{
    public async Task<StatusChangeResult> ChangeStatusAsync(int id, ChangeStatusCommand command, CancellationToken ct)
    {
        var request = await db.Requests.SingleOrDefaultAsync(r => r.Id == id, ct);

        var result = await ApplyAsync(id, request, command.Status, command.ExpectedVersion, ct);

        if (result.Outcome == StatusChangeOutcome.Updated)
        {
            await InvalidateSummaryAsync();
        }

        return result;
    }

    // Partial success: each item is applied and reported on its own, so one stale item
    // doesn't throw away 99 valid changes.
    public async Task<BulkStatusChangeResult> BulkChangeStatusAsync(BulkChangeStatusCommand command, CancellationToken ct)
    {
        var ids = command.Items.Select(i => i.Id).ToList();
        var requests = await db.Requests
            .Where(r => ids.Contains(r.Id))
            .ToDictionaryAsync(r => r.Id, ct);

        var results = new List<StatusChangeResult>(command.Items.Count);
        try
        {
            foreach (var item in command.Items)
            {
                results.Add(await ApplyAsync(item.Id, requests.GetValueOrDefault(item.Id), command.Status, item.ExpectedVersion, ct));
            }
        }
        finally
        {
            // Each item is saved on its own. If an unexpected error stops the loop, the items before it
            // are already saved, so the summary must still be refreshed.
            if (results.Any(r => r.Outcome == StatusChangeOutcome.Updated))
            {
                await InvalidateSummaryAsync();
            }
        }

        var succeeded = results.Count(r => r.Outcome == StatusChangeOutcome.Updated);

        LogBulkCompleted(command.Items.Count, succeeded, command.Status);

        return new BulkStatusChangeResult(
            command.Status,
            Requested: command.Items.Count,
            Succeeded: succeeded,
            Failed: command.Items.Count - succeeded,
            Results: results.Select(BulkStatusChangeItemResult.From).ToList());
    }

    private async Task<StatusChangeResult> ApplyAsync(
        int id, Request? request, RequestStatus target, ulong expectedVersion, CancellationToken ct)
    {
        if (request is null)
        {
            return StatusChangeResult.NotFound(id);
        }

        // The client edited an older version than the one we just loaded.
        if (request.Version != expectedVersion)
        {
            LogStaleVersion(id, expectedVersion, request.Version);
            return StatusChangeResult.Conflict(request.ToDto());
        }

        try
        {
            request.ChangeStatus(target, currentUser.Name, UtcNowToMilliseconds());
        }
        catch (InvalidStatusTransitionException ex)
        {
            return StatusChangeResult.InvalidTransition(request.ToDto(), ex.Message);
        }

        try
        {
            await db.SaveChangesAsync(ct);
            LogStatusChanged(id, target);
            return StatusChangeResult.Updated(request.ToDto());
        }
        // Someone saved between our read and our write. The UPDATE has "WHERE RowVersion = @v",
        // so the database rejected it and nothing was overwritten.
        catch (DbUpdateConcurrencyException)
        {
            var entry = db.Entry(request);
            await entry.ReloadAsync(ct);
            if (entry.State == EntityState.Detached)
            {
                return StatusChangeResult.NotFound(id);
            }

            LogLostRace(id);
            return StatusChangeResult.Conflict(request.ToDto());
        }
    }

    // The columns are datetime2(3); trim so the returned DTO matches what was stored.
    private DateTime UtcNowToMilliseconds()
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        return new DateTime(now.Ticks - (now.Ticks % TimeSpan.TicksPerMillisecond), DateTimeKind.Utc);
    }

    // Not tied to the request token: the change is already saved, so the cache must be cleared anyway.
    private ValueTask InvalidateSummaryAsync() => summaryCache.InvalidateAsync(CancellationToken.None);

    [LoggerMessage(Level = LogLevel.Information, Message = "Request {RequestId} moved to {Status}")]
    private partial void LogStatusChanged(int requestId, RequestStatus status);

    [LoggerMessage(Level = LogLevel.Information, Message = "Request {RequestId}: stale version {ExpectedVersion}, current is {CurrentVersion}")]
    private partial void LogStaleVersion(int requestId, ulong expectedVersion, ulong currentVersion);

    [LoggerMessage(Level = LogLevel.Information, Message = "Request {RequestId}: concurrent update detected by the database, returning conflict")]
    private partial void LogLostRace(int requestId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Bulk status change to {Status}: {Succeeded} of {Requested} succeeded")]
    private partial void LogBulkCompleted(int requested, int succeeded, RequestStatus status);
}
