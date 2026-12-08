using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Pniyot.Api;
using Pniyot.Api.OpenApi;
using Pniyot.Application;
using Pniyot.Infrastructure;
using Scalar.AspNetCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext());

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddApi(builder.Configuration);

var app = builder.Build();

app.Use((context, next) =>
{
    context.Response.Headers["X-Instance"] = Environment.MachineName;
    return next(context);
});

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSerilogRequestLogging();
app.UseCors(ApiServiceCollectionExtensions.ClientCorsPolicy);
app.UseAuthentication();
app.UseAuthorization();

app.MapOpenApi();
app.MapScalarApiReference(options => options
    .WithTitle("Pniyot API")
    .AddPreferredSecuritySchemes(BearerSecuritySchemeTransformer.SchemeName));

app.MapControllers();

app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") });

await app.RunAsync();

public partial class Program;
