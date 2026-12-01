using System.Diagnostics;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using LeadAnalytics.Api.Authentication;
using LeadAnalytics.Api.Constants;
using LeadAnalytics.Api.Endpoints;
using LeadAnalytics.Api.ExceptionHandlers;
using LeadAnalytics.Api.Options;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LeadAnalytics.Api;

public static class DependencyInjection
{
    public static IServiceCollection AddApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<FrontendOptions>()
            .Bind(configuration.GetSection(FrontendOptions.SectionName));

        services.AddOptions<RateLimitOptions>()
            .Bind(configuration.GetSection(RateLimitOptions.SectionName));

        var loginPermitLimit = configuration.GetValue("RateLimit:LoginPermitLimit", 5);
        var loginWindowSeconds = configuration.GetValue("RateLimit:LoginWindowSeconds", 60);

        var frontend = configuration
            .GetSection(FrontendOptions.SectionName)
            .Get<FrontendOptions>() ?? new FrontendOptions();

        var allowedOrigins = frontend.AllowedOrigins is { Length: > 0 }
            ? frontend.AllowedOrigins
            : ["http://localhost:5173"];

        services.AddCors(options => options.AddPolicy(FrontendOptions.PolicyName, policy =>
        {
            policy.WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();
        }));

        services
            .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = AuthConstants.CookieName;
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.ExpireTimeSpan = AuthConstants.SessionDuration;
                options.SlidingExpiration = true;

                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    context.Response.ContentType = "application/problem+json";

                    return context.Response.WriteAsJsonAsync(new ProblemDetails
                    {
                        Status = StatusCodes.Status401Unauthorized,
                        Title = "Unauthorized",
                        Detail = "You must be signed in to access this resource."
                    });
                };

                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    context.Response.ContentType = "application/problem+json";

                    return context.Response.WriteAsJsonAsync(new ProblemDetails
                    {
                        Status = StatusCodes.Status403Forbidden,
                        Title = "Forbidden",
                        Detail = "You do not have permission to access this resource."
                    });
                };
            });

        services.AddAuthorization();
        services.AddScoped<IAdminSessionService, AdminSessionService>();

        services.AddProblemDetails(configure =>
        {
            configure.CustomizeProblemDetails = context =>
            {
                context.ProblemDetails.Extensions.TryAdd("RequestId", context.HttpContext.TraceIdentifier);
                context.ProblemDetails.Extensions.TryAdd("TraceId", Activity.Current?.TraceId);

                if (context.ProblemDetails.Status == StatusCodes.Status400BadRequest
                    && string.IsNullOrEmpty(context.ProblemDetails.Detail))
                {
                    context.ProblemDetails.Detail = "The request is invalid.";
                }
            };
        });

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(AuthConstants.LoginRateLimitPolicy, httpContext =>
            {
                var partitionKey = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

                return RateLimitPartition.GetFixedWindowLimiter(partitionKey, _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = loginPermitLimit,
                    Window = TimeSpan.FromSeconds(loginWindowSeconds),
                    QueueLimit = 0
                });
            });
        });

        services.Scan(scan => scan.FromAssembliesOf(typeof(DependencyInjection))
            .AddClasses(classes => classes.AssignableTo<IEndpoint>(), publicOnly: false)
            .AsImplementedInterfaces()
            .WithTransientLifetime());

        services.AddExceptionHandler<GlobalExceptionHandler>();

        services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);

        services.AddOpenApi(options =>
        {
            options.AddDocumentTransformer<OpenApi.CookieAuthDocumentTransformer>();
            options.AddOperationTransformer<OpenApi.AuthOperationTransformer>();
        });
        services.AddSwaggerGen();

        services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
        });

        return services;
    }
}
