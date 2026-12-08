using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Pniyot.Application.Common;
using Pniyot.Application.Requests;
using Pniyot.Application.Requests.Queries;
using Pniyot.Domain.Requests;
using Pniyot.IntegrationTests.Infrastructure;

namespace Pniyot.IntegrationTests.Requests;

[Collection(ApiTestGroup.Name)]
public sealed class RequestListTests(ApiFixture fixture)
{
    private readonly HttpClient _client = fixture.CreateClientAs("Test User");

    [Fact]
    public async Task Filters_sorting_and_paging_return_exactly_the_expected_page()
    {
        var response = await _client.GetAsync(
            "/api/v1/requests?status=InProgress&status=Waiting&priority=High&sortBy=Title&sortDirection=Asc&page=2&pageSize=10");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = await response.ReadAsync<PagedResult<RequestDto>>();

        await using var db = fixture.CreateDbContext();
        var matching = db.Requests.Where(r =>
            (r.Status == RequestStatus.InProgress || r.Status == RequestStatus.Waiting) && r.Priority == RequestPriority.High);
        var expectedIds = await matching.OrderBy(r => r.Title).ThenBy(r => r.Id).Skip(10).Take(10).Select(r => r.Id).ToListAsync();

        Assert.Equal(await matching.CountAsync(), page.TotalCount);
        Assert.Equal(2, page.Page);
        Assert.Equal(expectedIds, page.Items.Select(i => i.Id));
        Assert.All(page.Items, i => Assert.Equal(RequestPriority.High, i.Priority));
    }

    [Fact]
    public async Task Search_matches_word_prefixes_in_title_or_organization()
    {
        var page = await (await _client.GetAsync("/api/v1/requests?search=perm&pageSize=100")).ReadAsync<PagedResult<RequestDto>>();

        Assert.True(page.TotalCount > 0);
        Assert.All(page.Items, i => Assert.True(
            HasWordStartingWith(i.Title, "perm") || HasWordStartingWith(i.OrganizationName, "perm"),
            $"'{i.Title}' / '{i.OrganizationName}' does not match 'perm'"));
    }

    [Fact]
    public async Task Invalid_parameters_return_a_validation_problem_for_each_field()
    {
        var response = await _client.GetAsync(
            "/api/v1/requests?pageSize=500&page=0&createdFrom=2026-03-01&createdTo=2026-01-01");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var errors = problem.RootElement.GetProperty("errors");
        Assert.True(errors.TryGetProperty("pageSize", out _));
        Assert.True(errors.TryGetProperty("page", out _));
        Assert.True(errors.TryGetProperty("createdTo", out _));
    }

    [Fact]
    public async Task Page_size_is_capped_by_validation_not_by_loading_everything()
    {
        var response = await _client.GetAsync($"/api/v1/requests?pageSize={RequestListQueryValidator.MaxPageSize + 1}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Workflow_endpoint_serves_the_enforced_transition_table()
    {
        var workflow = await (await _client.GetAsync("/api/v1/requests/workflow"))
            .ReadAsync<Dictionary<RequestStatus, List<RequestStatus>>>();

        foreach (var status in Enum.GetValues<RequestStatus>())
        {
            Assert.Equal(StatusTransitions.AllowedFrom(status), workflow[status]);
        }
    }

    private static bool HasWordStartingWith(string text, string prefix) =>
        text.Split([' ', ',', '-', '#'], StringSplitOptions.RemoveEmptyEntries)
            .Any(word => word.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
}
