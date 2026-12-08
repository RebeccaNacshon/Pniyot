using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Pniyot.Application.Requests;
using Pniyot.Domain.Requests;
using Pniyot.IntegrationTests.Infrastructure;

namespace Pniyot.IntegrationTests.Requests;

[Collection(ApiTestGroup.Name)]
public sealed class StatusChangeTests(ApiFixture fixture)
{
    [Fact]
    public async Task Allowed_change_returns_new_version_and_records_who_changed_it()
    {
        var request = await fixture.TakeRequestAsync(RequestStatus.New);
        var client = fixture.CreateClientAs("Dana Levi");

        var response = await client.PatchStatusAsync(request.Id, RequestStatus.InProgress, request.Version);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.ReadAsync<RequestDto>();
        Assert.Equal(RequestStatus.InProgress, updated.Status);
        Assert.NotEqual(request.Version, updated.Version);
        Assert.True(updated.UpdatedAt > request.UpdatedAt);

        var history = await (await client.GetAsync($"/api/v1/requests/{request.Id}/history")).ReadAsync<List<StatusChangeDto>>();
        var change = Assert.Single(history);
        Assert.Equal(RequestStatus.New, change.PreviousStatus);
        Assert.Equal(RequestStatus.InProgress, change.NewStatus);
        Assert.Equal("Dana Levi", change.ChangedBy);
        Assert.Equal(updated.UpdatedAt, change.ChangedAt);
    }

    [Fact]
    public async Task Stale_version_returns_409_with_current_state_and_changes_nothing()
    {
        var request = await fixture.TakeRequestAsync(RequestStatus.New);
        var client = fixture.CreateClientAs("Test User");
        var first = await (await client.PatchStatusAsync(request.Id, RequestStatus.InProgress, request.Version)).ReadAsync<RequestDto>();

        var response = await client.PatchStatusAsync(request.Id, RequestStatus.Completed, request.Version);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("InProgress", problem.RootElement.GetProperty("currentStatus").GetString());
        Assert.Equal(first.Version, problem.RootElement.GetProperty("currentVersion").GetUInt64());

        await using var db = fixture.CreateDbContext();
        Assert.Equal(RequestStatus.InProgress, (await db.Requests.SingleAsync(r => r.Id == request.Id)).Status);
        Assert.Equal(1, await db.RequestStatusChanges.CountAsync(c => c.RequestId == request.Id));
    }

    [Fact]
    public async Task Concurrent_updates_with_the_same_version_let_exactly_one_win()
    {
        var request = await fixture.TakeRequestAsync(RequestStatus.New);

        var responses = await Task.WhenAll(
            fixture.CreateClientAs("Alice").PatchStatusAsync(request.Id, RequestStatus.InProgress, request.Version),
            fixture.CreateClientAs("Bob").PatchStatusAsync(request.Id, RequestStatus.Completed, request.Version));

        Assert.Equal(
            [HttpStatusCode.OK, HttpStatusCode.Conflict],
            responses.Select(r => r.StatusCode).Order());

        await using var db = fixture.CreateDbContext();
        Assert.Equal(1, await db.RequestStatusChanges.CountAsync(c => c.RequestId == request.Id));
    }

    [Fact]
    public async Task Move_not_allowed_by_the_workflow_returns_422_with_allowed_statuses()
    {
        var request = await fixture.TakeRequestAsync(RequestStatus.Completed);

        var response = await fixture.CreateClientAs("Test User").PatchStatusAsync(request.Id, RequestStatus.InProgress, request.Version);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(0, problem.RootElement.GetProperty("allowedStatuses").GetArrayLength());
    }

    [Fact]
    public async Task Unknown_request_returns_404()
    {
        var response = await fixture.CreateClientAs("Test User").PatchStatusAsync(int.MaxValue, RequestStatus.Completed, 1);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Unknown_status_value_returns_400()
    {
        var request = await fixture.TakeRequestAsync(RequestStatus.New);

        var response = await fixture.CreateClientAs("Test User").PatchAsync(
            $"/api/v1/requests/{request.Id}/status",
            new StringContent($$"""{"status":"Archived","expectedVersion":{{request.Version}}}""", System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
