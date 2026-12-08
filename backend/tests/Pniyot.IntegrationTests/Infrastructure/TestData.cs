using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Pniyot.Domain.Requests;

namespace Pniyot.IntegrationTests.Infrastructure;

internal static class TestData
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public static async Task<Request> TakeRequestAsync(this ApiFixture fixture, RequestStatus status)
    {
        await using var db = fixture.CreateDbContext();
        return await db.Requests.AsNoTracking()
            .Where(r => r.Status == status)
            .OrderBy(r => r.Id)
            .FirstAsync();
    }

    public static async Task<T> ReadAsync<T>(this HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Json))!;

    public static Task<HttpResponseMessage> PatchStatusAsync(this HttpClient client, int id, RequestStatus status, ulong expectedVersion) =>
        client.PatchAsJsonAsync($"/api/v1/requests/{id}/status", new { status, expectedVersion }, Json);
}
