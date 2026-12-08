using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pniyot.Domain.Requests;
using Pniyot.Infrastructure.Persistence;
using Pniyot.IntegrationTests.Infrastructure;

namespace Pniyot.IntegrationTests.Requests;

[Collection(ApiTestGroup.Name)]
public sealed class DatabaseConcurrencyTests(ApiFixture fixture)
{
    [Fact]
    public async Task Second_writer_with_an_outdated_rowversion_is_rejected_and_writes_no_audit()
    {
        var id = (await fixture.TakeRequestAsync(RequestStatus.New)).Id;

        await using var scopeA = fixture.CreateScope();
        await using var scopeB = fixture.CreateScope();
        var dbA = scopeA.ServiceProvider.GetRequiredService<PniyotDbContext>();
        var dbB = scopeB.ServiceProvider.GetRequiredService<PniyotDbContext>();

        var seenByA = await dbA.Requests.SingleAsync(r => r.Id == id);
        var seenByB = await dbB.Requests.SingleAsync(r => r.Id == id);

        seenByA.ChangeStatus(RequestStatus.InProgress, "A", DateTime.UtcNow);
        await dbA.SaveChangesAsync();

        seenByB.ChangeStatus(RequestStatus.Completed, "B", DateTime.UtcNow);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => dbB.SaveChangesAsync());

        await using var db = fixture.CreateDbContext();
        Assert.Equal(RequestStatus.InProgress, (await db.Requests.SingleAsync(r => r.Id == id)).Status);
        var audit = await db.RequestStatusChanges.Where(c => c.RequestId == id).ToListAsync();
        Assert.Equal("A", Assert.Single(audit).ChangedBy);
        Assert.Empty(dbB.ChangeTracker.Entries<RequestStatusChange>());
    }
}
