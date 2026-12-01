using LeadAnalytics.Application.Abstractions.Authentication;
using LeadAnalytics.Application.Abstractions.Messaging;
using LeadAnalytics.Application.Errors;
using LeadAnalytics.SharedKernel;

namespace LeadAnalytics.Application.Features.Auth;

public record GetMeQuery : IQuery<GetMeResponse>;

public record GetMeResponse(string Username);

internal class GetMeQueryHandler(IUserContext userContext) : IQueryHandler<GetMeQuery, GetMeResponse>
{
    public Task<Result<GetMeResponse>> HandleAsync(
        GetMeQuery query,
        CancellationToken cancellationToken)
    {
        if (!userContext.IsAuthenticated || string.IsNullOrWhiteSpace(userContext.Username))
            return Task.FromResult(Result.Failure<GetMeResponse>(AuthErrors.NotAuthenticated()));

        return Task.FromResult<Result<GetMeResponse>>(new GetMeResponse(userContext.Username));
    }
}
