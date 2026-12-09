using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;

namespace Pniyot.Api;

public sealed class LoginRateLimitOptions
{
    public const string SectionName = "RateLimiting:Login";
    public const string PolicyName = "login";

    public int PermitLimit { get; init; } = 10;

    public int WindowSeconds { get; init; } = 60;
}

public static class RateLimitingExtensions
{
    // Every login attempt costs a slow password hash, even for an unknown user, so unlimited attempts
    // both allow guessing and let one client use up the CPU. The limit is per client address.
    public static IServiceCollection AddLoginRateLimit(this IServiceCollection services, IConfiguration configuration)
    {
        var login = configuration.GetSection(LoginRateLimitOptions.SectionName).Get<LoginRateLimitOptions>()
            ?? new LoginRateLimitOptions();

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(LoginRateLimitOptions.PolicyName, httpContext => RateLimitPartition.GetFixedWindowLimiter(
                httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = login.PermitLimit,
                    Window = TimeSpan.FromSeconds(login.WindowSeconds),
                    QueueLimit = 0,
                }));

            options.OnRejected = async (context, ct) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter = ((int)retryAfter.TotalSeconds).ToString(System.Globalization.CultureInfo.InvariantCulture);
                }

                context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                await context.HttpContext.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new ProblemDetailsContext
                {
                    HttpContext = context.HttpContext,
                    ProblemDetails =
                    {
                        Status = StatusCodes.Status429TooManyRequests,
                        Title = "יותר מדי ניסיונות כניסה",
                        Detail = "בוצעו יותר מדי ניסיונות כניסה. נסו שוב בעוד דקה.",
                    },
                });
            };
        });

        // The API is reached through nginx, so the connection address is nginx's. Read the client address
        // from X-Forwarded-For instead, so the limit applies per client and not to everyone together.
        // Only the entry nginx appended (the last one) is used, so a header sent by the client is ignored.
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            // The API has no published port in the compose file: only nginx on the private network reaches it.
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });

        return services;
    }
}
