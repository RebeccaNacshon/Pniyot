using System.Net;
using Microsoft.EntityFrameworkCore;
using Pniyot.Application.Requests;
using Pniyot.Domain.Requests;
using Pniyot.IntegrationTests.Infrastructure;

namespace Pniyot.IntegrationTests.Requests;

[Collection(ApiTestGroup.Name)]
public sealed class ConcurrentRequestsTests(ApiFixture fixture)
{
    private const int Users = 20;

    [Fact]
    public async Task Many_users_updating_the_same_request_at_once_produce_one_winner_and_one_audit_row()
    {
        var request = await fixture.TakeRequestAsync(RequestStatus.New);

        // Everyone read the same version; half try InProgress, half try Completed.
        var attempts = Enumerable.Range(0, Users).Select(i =>
        {
            var target = i % 2 == 0 ? RequestStatus.InProgress : RequestStatus.Completed;
            return fixture.CreateClientAs($"user-{i}").PatchStatusAsync(request.Id, target, request.Version);
        });
        var responses = await Task.WhenAll(attempts);

        var winner = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(Users - 1, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));

        var saved = await winner.ReadAsync<RequestDto>();
        await using var db = fixture.CreateDbContext();
        var row = await db.Requests.AsNoTracking().SingleAsync(r => r.Id == request.Id);
        Assert.Equal(saved.Status, row.Status);
        Assert.Equal(saved.Version, row.Version);

        var audit = await db.RequestStatusChanges.SingleAsync(c => c.RequestId == request.Id);
        Assert.Equal(RequestStatus.New, audit.PreviousStatus);
        Assert.Equal(saved.Status, audit.NewStatus);
    }

    [Fact]
    public async Task Concurrent_updates_to_different_requests_do_not_block_each_other()
    {
        await using var setup = fixture.CreateDbContext();
        var requests = await setup.Requests.AsNoTracking()
            .Where(r => r.Status == RequestStatus.Waiting)
            .OrderByDescending(r => r.Id)
            .Take(Users)
            .ToListAsync();

        var responses = await Task.WhenAll(requests.Select((r, i) =>
            fixture.CreateClientAs($"user-{i}").PatchStatusAsync(r.Id, RequestStatus.InProgress, r.Version)));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));

        var ids = requests.Select(r => r.Id).ToList();
        await using var db = fixture.CreateDbContext();
        Assert.Equal(Users, await db.Requests.CountAsync(r => ids.Contains(r.Id) && r.Status == RequestStatus.InProgress));
    }
}
