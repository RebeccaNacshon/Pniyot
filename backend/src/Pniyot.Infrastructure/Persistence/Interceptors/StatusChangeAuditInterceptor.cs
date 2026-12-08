using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Pniyot.Domain.Requests;

namespace Pniyot.Infrastructure.Persistence.Interceptors;

// Turns RequestStatusChanged events into audit rows inside the same SaveChanges,
// so a status change and its history row are committed together or not at all.
public sealed class StatusChangeAuditInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData, InterceptionResult<int> result)
    {
        AddAuditRecords(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        AddAuditRecords(eventData.Context);
        return ValueTask.FromResult(result);
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData) =>
        DiscardPendingAuditRecords(eventData.Context);

    public override Task SaveChangesFailedAsync(
        DbContextErrorEventData eventData, CancellationToken cancellationToken = default)
    {
        DiscardPendingAuditRecords(eventData.Context);
        return Task.CompletedTask;
    }

    public override InterceptionResult ThrowingConcurrencyException(
        ConcurrencyExceptionEventData eventData, InterceptionResult result)
    {
        DiscardPendingAuditRecords(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult> ThrowingConcurrencyExceptionAsync(
        ConcurrencyExceptionEventData eventData, InterceptionResult result, CancellationToken cancellationToken = default)
    {
        DiscardPendingAuditRecords(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private static void AddAuditRecords(DbContext? context)
    {
        if (context is null) return;

        var events = context.ChangeTracker.Entries<Request>()
            .Where(e => e.State == EntityState.Modified)
            .SelectMany(e =>
            {
                var raised = e.Entity.DomainEvents.OfType<RequestStatusChanged>().ToList();
                e.Entity.ClearDomainEvents();
                return raised;
            })
            .ToList();

        context.Set<RequestStatusChange>().AddRange(events.Select(RequestStatusChange.From));
    }

    // A failed save (e.g. a concurrency conflict) must not leave audit rows for the next attempt.
    private static void DiscardPendingAuditRecords(DbContext? context)
    {
        if (context is null) return;

        foreach (var entry in context.ChangeTracker.Entries<RequestStatusChange>()
                     .Where(e => e.State == EntityState.Added)
                     .ToList())
        {
            entry.State = EntityState.Detached;
        }
    }
}
