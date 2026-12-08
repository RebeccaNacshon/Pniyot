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

using var host = builder.Build();
await using var scope = host.Services.CreateAsyncScope();
await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>().SeedAsync(options, CancellationToken.None);
