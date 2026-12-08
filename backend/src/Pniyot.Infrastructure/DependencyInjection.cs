using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Pniyot.Application.Auth;
using Pniyot.Application.Common;
using Pniyot.Application.Requests.Queries;
using Pniyot.Application.Requests.Summary;
using Pniyot.Infrastructure.Caching;
using Pniyot.Infrastructure.Persistence;
using Pniyot.Infrastructure.Persistence.Interceptors;
using Pniyot.Infrastructure.Search;
using Pniyot.Infrastructure.Security;

namespace Pniyot.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Pniyot");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Connection string 'Pniyot' is not configured.");
        }

        services.AddSingleton<StatusChangeAuditInterceptor>();
        services.AddDbContext<PniyotDbContext>((sp, options) => options
            .UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure(maxRetryCount: 3))
            .AddInterceptors(sp.GetRequiredService<StatusChangeAuditInterceptor>()));
        services.AddScoped<IPniyotDbContext>(sp => sp.GetRequiredService<PniyotDbContext>());
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();

        services.Configure<SearchOptions>(configuration.GetSection(SearchOptions.SectionName));
        services.AddSingleton<IRequestSearch>(sp =>
            sp.GetRequiredService<IOptions<SearchOptions>>().Value.Mode switch
            {
                SearchMode.Like => new LikeRequestSearch(),
                _ => new FullTextRequestSearch(),
            });

        services.Configure<RequestSummaryCacheOptions>(configuration.GetSection(RequestSummaryCacheOptions.SectionName));
        services.AddHybridCache();
        services.AddSingleton<IRequestSummaryCache, HybridRequestSummaryCache>();

        var health = services.AddHealthChecks().AddDbContextCheck<PniyotDbContext>("sqlserver", tags: ["ready"]);

        var redis = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrWhiteSpace(redis))
        {
            services.AddStackExchangeRedisCache(o =>
            {
                o.Configuration = redis;
                o.InstanceName = "pniyot:";
            });
            health.AddRedis(redis, "redis", tags: ["ready"]);
        }

        return services;
    }
}
