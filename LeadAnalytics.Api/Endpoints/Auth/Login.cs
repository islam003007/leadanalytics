using LeadAnalytics.Api.Authentication;
using LeadAnalytics.Api.Constants;
using LeadAnalytics.Api.Extensions;
using LeadAnalytics.Application.Abstractions.Messaging;
using LeadAnalytics.Application.Features.Auth;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace LeadAnalytics.Api.Endpoints.Auth;

internal class Login : IEndpoint
{
    public Feature Feature => Feature.Auth;
    public EndpointArea Area => EndpointArea.Standard;

    internal class Request
    {
        public string Username { get; set; } = null!;
        public string Password { get; set; } = null!;
    }

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/auth/login", async Task<Results<Ok<LoginResponse>, ProblemHttpResult>>(
            [FromBody] Request request,
            ICommandHandler<LoginCommand, LoginResponse> handler,
            IAdminSessionService sessionService,
            HttpContext httpContext,
            CancellationToken cancellationToken) =>
        {
            var result = await handler.HandleAsync(
                new LoginCommand(request.Username, request.Password),
                cancellationToken);

            if (!result.IsSuccess)
                return CustomResults.Problem(result);

            await sessionService.SignInAsync(httpContext, result.Value.Username, cancellationToken);
            return TypedResults.Ok(result.Value);
        }).RequireRateLimiting(AuthConstants.LoginRateLimitPolicy);
    }
}
