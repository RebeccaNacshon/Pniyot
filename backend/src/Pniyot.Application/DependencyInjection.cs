using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Pniyot.Application.Auth;
using Pniyot.Application.Requests.Queries;
using Pniyot.Application.Requests.StatusChanges;

namespace Pniyot.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<RequestQueryService>();
        services.AddScoped<StatusChangeService>();
        services.AddScoped<AuthService>();

        services.AddValidatorsFromAssemblyContaining<RequestListQueryValidator>(ServiceLifetime.Singleton);

        return services;
    }
}
