using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Pniyot.Application.Auth;
using Pniyot.Infrastructure.Persistence;
using Pniyot.Infrastructure.Security;
using Pniyot.Seeder;
using Testcontainers.MsSql;

namespace Pniyot.IntegrationTests.Infrastructure;

public sealed class ApiFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const int SeededRequests = 3_000;

    private static readonly string ImageName =
        Environment.GetEnvironmentVariable("PNIYOT_TEST_SQL_IMAGE") ?? "pniyot-sqlserver-fts:2022";

    private MsSqlContainer? _sql;
    private string _connectionString = "";

    public async Task InitializeAsync()
    {
        _sql = new MsSqlBuilder(ImageName).Build();
        await _sql.StartAsync();

        _connectionString = new SqlConnectionStringBuilder(_sql.GetConnectionString())
        {
            InitialCatalog = "PniyotTests",
        }.ConnectionString;

        await using (var db = CreateDbContext())
        {
            var seeder = new DatabaseSeeder(db, new Pbkdf2PasswordHasher(), NullLogger<DatabaseSeeder>.Instance);
            await seeder.SeedAsync(
                new SeedOptions(SeededRequests, RandomSeed: 7, Reset: true, AnchorUtc: new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc)),
                CancellationToken.None);
        }

        await WaitForFullTextPopulationAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Pniyot", _connectionString);
        builder.UseSetting("ConnectionStrings:Redis", "");
        builder.UseSetting("Search:Mode", "FullText");
        // One instance and no Redis, so the in-memory copy is the only cache and is safe to use.
        builder.UseSetting("Cache:Summary:LocalExpiration", "00:00:10");
        // Tests sign in many times from the same address.
        builder.UseSetting("RateLimiting:Login:PermitLimit", "1000");
        builder.UseSetting("Jwt:SigningKey", "integration-tests-only-key-0123456789abcdef");
    }

    // Signs a token for any name, so a test can act as many different users without creating them.
    // Signing in with a real password is covered by AuthTests.
    public HttpClient CreateClientAs(string displayName)
    {
        var (token, _) = Services.GetRequiredService<ITokenService>()
            .CreateToken(displayName.ToLowerInvariant(), displayName);

        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", token);
        return client;
    }

    public PniyotDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<PniyotDbContext>().UseSqlServer(_connectionString).Options;
        return new PniyotDbContext(options);
    }

    public AsyncServiceScope CreateScope() => Services.CreateAsyncScope();

    private async Task WaitForFullTextPopulationAsync()
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(
            "SELECT FULLTEXTCATALOGPROPERTY('PniyotCatalog', 'PopulateStatus')", connection);

        for (var attempt = 0; attempt < 120; attempt++)
        {
            if (Convert.ToInt32(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture) == 0)
            {
                return;
            }

            await Task.Delay(500);
        }

        throw new TimeoutException("Full-text index population did not finish.");
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        if (_sql is not null)
        {
            await _sql.DisposeAsync();
        }
    }
}

[CollectionDefinition(Name)]
public sealed class ApiTestGroup : ICollectionFixture<ApiFixture>
{
    public const string Name = "api";
}
