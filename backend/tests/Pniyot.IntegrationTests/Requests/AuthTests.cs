using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Pniyot.Application.Auth;
using Pniyot.Application.Requests;
using Pniyot.Domain.Requests;
using Pniyot.IntegrationTests.Infrastructure;
using Pniyot.Seeder;

namespace Pniyot.IntegrationTests.Requests;

[Collection(ApiTestGroup.Name)]
public sealed class AuthTests(ApiFixture fixture)
{
    [Fact]
    public async Task Requests_need_a_signed_in_user()
    {
        var response = await fixture.CreateClient().GetAsync("/api/v1/requests");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Wrong_password_is_rejected_with_401()
    {
        var response = await fixture.CreateClient().PostAsJsonAsync(
            "/api/v1/auth/login", new LoginCommand("dana", "not-the-password"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Too_many_login_attempts_from_one_address_are_rejected_with_429()
    {
        using var limited = fixture.WithWebHostBuilder(b => b.UseSetting("RateLimiting:Login:PermitLimit", "3"));
        var client = limited.CreateClient();
        var attempt = new LoginCommand("dana", "not-the-password");

        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/v1/auth/login", attempt)).StatusCode);
        }

        var blocked = await client.PostAsJsonAsync("/api/v1/auth/login", attempt);

        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
        Assert.True(blocked.Headers.Contains("Retry-After"));
    }

    [Fact]
    public async Task An_enormous_password_is_rejected_before_it_is_hashed()
    {
        var response = await fixture.CreateClient().PostAsJsonAsync(
            "/api/v1/auth/login", new LoginCommand("dana", new string('x', LoginCommandValidator.MaxPasswordLength + 1)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Signed_in_user_is_recorded_in_the_history()
    {
        var client = fixture.CreateClient();
        var login = await client.PostAsJsonAsync(
            "/api/v1/auth/login", new LoginCommand("Noa", TestDataGenerator.DemoPassword));
        login.EnsureSuccessStatusCode();
        var session = await login.ReadAsync<LoginResponse>();
        Assert.Equal("Noa Mizrahi", session.DisplayName);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        var request = await fixture.TakeRequestAsync(RequestStatus.New);
        var patch = await client.PatchStatusAsync(request.Id, RequestStatus.InProgress, request.Version);
        patch.EnsureSuccessStatusCode();

        var history = await (await client.GetAsync($"/api/v1/requests/{request.Id}/history"))
            .ReadAsync<List<StatusChangeDto>>();
        Assert.Equal("Noa Mizrahi", history[^1].ChangedBy);
    }

    [Fact]
    public async Task Request_details_include_the_description()
    {
        var request = await fixture.TakeRequestAsync(RequestStatus.Waiting);

        var details = await (await fixture.CreateClientAs("Test User").GetAsync($"/api/v1/requests/{request.Id}"))
            .ReadAsync<RequestDetailsDto>();

        Assert.Equal(request.Id, details.Id);
        Assert.False(string.IsNullOrWhiteSpace(details.Description));
    }
}
