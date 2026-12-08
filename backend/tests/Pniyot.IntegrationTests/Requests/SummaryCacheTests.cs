using System.Net.Http.Json;
using Pniyot.Application.Requests.Summary;
using Pniyot.Domain.Requests;
using Pniyot.IntegrationTests.Infrastructure;

namespace Pniyot.IntegrationTests.Requests;

[Collection(ApiTestGroup.Name)]
public sealed class SummaryCacheTests(ApiFixture fixture)
{
    [Fact]
    public async Task Summary_is_served_from_cache_and_invalidated_by_a_status_change()
    {
        var client = fixture.CreateClientAs("Test User");
        var before = await GetSummaryAsync(client);
        var cached = await GetSummaryAsync(client);
        Assert.Equal(before.GeneratedAt, cached.GeneratedAt);

        var request = await fixture.TakeRequestAsync(RequestStatus.New);
        (await client.PatchStatusAsync(request.Id, RequestStatus.InProgress, request.Version)).EnsureSuccessStatusCode();

        var after = await GetSummaryAsync(client);
        Assert.True(after.GeneratedAt > before.GeneratedAt);
        Assert.Equal(Count(before, RequestStatus.New) - 1, Count(after, RequestStatus.New));
        Assert.Equal(Count(before, RequestStatus.InProgress) + 1, Count(after, RequestStatus.InProgress));
        Assert.Equal(before.Total, after.Total);
    }

    private static async Task<RequestSummaryDto> GetSummaryAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<RequestSummaryDto>("/api/v1/requests/summary", TestData.Json))!;

    private static int Count(RequestSummaryDto summary, RequestStatus status) =>
        summary.ByStatus.Single(s => s.Status == status).Count;
}
