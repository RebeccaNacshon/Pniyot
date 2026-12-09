using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Pniyot.Infrastructure;
using Pniyot.Seeder;

var options = SeedOptions.Parse(args);

var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
{
    ContentRootPath = AppContext.BaseDirectory,
});
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddScoped<DatabaseSeeder>();

// The seeder creates users with a shared, published password, switches the database to simple recovery
// (which removes point-in-time restore) and, with --reset, deletes every request. That is right for a demo
// database and wrong for a real one, so it must be asked for explicitly.
if (!options.AllowDemoData && !builder.Environment.IsDevelopment())
{
    Console.Error.WriteLine(
        "Refusing to run: the seeder creates demo users with a known password, changes the recovery model and can delete data. " +
        "Pass --allow-demo-data (or run with DOTNET_ENVIRONMENT=Development) to confirm this is a demo database.");
    return 1;
}

using var host = builder.Build();
await using var scope = host.Services.CreateAsyncScope();
await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>().SeedAsync(options, CancellationToken.None);

return 0;
