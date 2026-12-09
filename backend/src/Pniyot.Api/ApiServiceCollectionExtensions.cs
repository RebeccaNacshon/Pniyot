using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Pniyot.Api.Auth;
using Pniyot.Api.Infrastructure;
using Pniyot.Application.Auth;
using Pniyot.Application.Common;
using Pniyot.Api.OpenApi;

namespace Pniyot.Api;

public static class ApiServiceCollectionExtensions
{
    public const string ClientCorsPolicy = "client";

    public static IServiceCollection AddApi(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddControllers(options =>
            {
                options.Filters.Add<FluentValidationFilter>();
                options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
                options.OutputFormatters.RemoveType<StringOutputFormatter>();
                options.OutputFormatters.OfType<SystemTextJsonOutputFormatter>().Single().SupportedMediaTypes.Remove("text/json");
                UseHebrewBindingMessages(options.ModelBindingMessageProvider);
            })
            .ConfigureApiBehaviorOptions(options => options.SuppressModelStateInvalidFilter = true)
            .AddJsonOptions(options =>
            {
                ConfigureJson(options.JsonSerializerOptions);
                options.AllowInputFormatterExceptionMessages = false;
            });

        services.ConfigureHttpJsonOptions(options => ConfigureJson(options.SerializerOptions));

        services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
        {
            if (context.ProblemDetails.Status is { } status && HebrewTitles.TryGetValue(status, out var title) &&
                IsDefaultTitle(context.ProblemDetails.Title))
            {
                context.ProblemDetails.Title = title;
            }
        });
        services.AddExceptionHandler<GlobalExceptionHandler>();
        services.AddLoginRateLimit(configuration);

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, ClaimsCurrentUser>();
        AddJwtAuthentication(services, configuration);

        services.AddOpenApi(options => options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());

        var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        services.AddCors(options => options.AddPolicy(ClientCorsPolicy, policy => policy
            .WithOrigins(origins)
            .AllowAnyMethod()
            .WithHeaders("Content-Type", "Authorization")));

        return services;
    }

    private static void AddJwtAuthentication(IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<ITokenService, JwtTokenService>();

        // Both API instances validate with the same key, so a token from one works on the other.
        var jwt = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidIssuer = jwt.Issuer,
                    ValidAudience = jwt.Audience,
                    IssuerSigningKey = JwtTokenService.CreateSigningKey(jwt.SigningKey),
                    NameClaimType = "name",
                    ClockSkew = TimeSpan.FromSeconds(30),
                };
            });
        services.AddAuthorization();
    }

    private static readonly Dictionary<int, string> HebrewTitles = new()
    {
        [StatusCodes.Status400BadRequest] = "הבקשה אינה תקינה.",
        [StatusCodes.Status401Unauthorized] = "נדרשת התחברות.",
        [StatusCodes.Status404NotFound] = "המשאב לא נמצא.",
        [StatusCodes.Status429TooManyRequests] = "יותר מדי בקשות.",
        [StatusCodes.Status405MethodNotAllowed] = "הפעולה אינה נתמכת בכתובת זו.",
        [StatusCodes.Status415UnsupportedMediaType] = "סוג התוכן אינו נתמך. שלחו JSON.",
        [StatusCodes.Status500InternalServerError] = "אירעה שגיאה לא צפויה",
    };

    private static bool IsDefaultTitle(string? title) =>
        string.IsNullOrEmpty(title) || title.All(c => c < 128);

    private static void UseHebrewBindingMessages(DefaultModelBindingMessageProvider messages)
    {
        messages.SetAttemptedValueIsInvalidAccessor((value, _) => $"הערך '{value}' אינו תקין.");
        messages.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"הערך '{value}' אינו תקין.");
        messages.SetUnknownValueIsInvalidAccessor(_ => "הערך שנשלח אינו תקין.");
        messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => "הערך שנשלח אינו תקין.");
        messages.SetValueIsInvalidAccessor(value => $"הערך '{value}' אינו תקין.");
        messages.SetValueMustBeANumberAccessor(_ => "הערך חייב להיות מספר.");
        messages.SetNonPropertyValueMustBeANumberAccessor(() => "הערך חייב להיות מספר.");
        messages.SetMissingBindRequiredValueAccessor(_ => "חסר ערך.");
        messages.SetMissingKeyOrValueAccessor(() => "חסר ערך.");
        messages.SetMissingRequestBodyRequiredValueAccessor(() => "חסר גוף לבקשה (JSON).");
        messages.SetValueMustNotBeNullAccessor(value => $"הערך '{value}' אינו תקין.");
    }

    private static void ConfigureJson(System.Text.Json.JsonSerializerOptions options)
    {
        options.Converters.Add(new JsonStringEnumConverter());
        options.NumberHandling = JsonNumberHandling.Strict;
        options.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    }
}
