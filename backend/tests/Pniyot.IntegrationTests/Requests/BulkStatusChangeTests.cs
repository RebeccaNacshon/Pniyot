using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Pniyot.Application.Requests.StatusChanges;
using Pniyot.Domain.Requests;
using Pniyot.IntegrationTests.Infrastructure;

namespace Pniyot.IntegrationTests.Requests;

[Collection(ApiTestGroup.Name)]
public sealed class BulkStatusChangeTests(ApiFixture fixture)
{
    [Fact]
    public async Task Each_item_succeeds_or_fails_on_its_own()
    {
        await using var db = fixture.CreateDbContext();
        var valid = await db.Requests.AsNoTracking().Where(r => r.Status == RequestStatus.InProgress).OrderBy(r => r.Id).Take(2).ToListAsync();
        var completed = await fixture.TakeRequestAsync(RequestStatus.Completed);
        var stale = await fixture.TakeRequestAsync(RequestStatus.Waiting);

        var command = new BulkChangeStatusCommand(RequestStatus.Waiting,
        [
            new(valid[0].Id, valid[0].Version),
            new(valid[1].Id, valid[1].Version),
            new(int.MaxValue, 1),
            new(stale.Id, stale.Version - 1),
            new(completed.Id, completed.Version),
        ]);

        var response = await fixture.CreateClientAs("Bulk user").PostAsJsonAsync("/api/v1/requests/status/bulk", command, TestData.Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.ReadAsync<BulkStatusChangeResult>();
        Assert.Equal((5, 2, 3), (result.Requested, result.Succeeded, result.Failed));
        Assert.Equal(
            [StatusChangeOutcome.Updated, StatusChangeOutcome.Updated, StatusChangeOutcome.NotFound,
             StatusChangeOutcome.Conflict, StatusChangeOutcome.InvalidTransition],
            result.Results.Select(r => r.Outcome));

        var ids = new[] { valid[0].Id, valid[1].Id, stale.Id, completed.Id };
        var after = await db.Requests.AsNoTracking().Where(r => ids.Contains(r.Id)).ToDictionaryAsync(r => r.Id);
        Assert.Equal(RequestStatus.Waiting, after[valid[0].Id].Status);
        Assert.Equal(RequestStatus.Waiting, after[valid[1].Id].Status);
        Assert.Equal(RequestStatus.Waiting, after[stale.Id].Status);
        Assert.Equal(stale.Version, after[stale.Id].Version);
        Assert.Equal(RequestStatus.Completed, after[completed.Id].Status);
        Assert.Equal(2, await db.RequestStatusChanges.CountAsync(c => c.ChangedBy == "Bulk user"));
    }

    [Fact]
    public async Task More_than_100_items_is_rejected_before_touching_the_database()
    {
        var command = new BulkChangeStatusCommand(RequestStatus.Completed,
            Enumerable.Range(1, BulkChangeStatusCommandValidator.MaxItems + 1).Select(id => new BulkStatusChangeItem(id, 1)).ToList());

        var response = await fixture.CreateClientAs("Test User").PostAsJsonAsync("/api/v1/requests/status/bulk", command, TestData.Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
