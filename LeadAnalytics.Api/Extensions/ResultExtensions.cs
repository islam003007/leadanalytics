using LeadAnalytics.SharedKernel;
using Microsoft.AspNetCore.Http.HttpResults;

namespace LeadAnalytics.Api.Extensions;

public static class ResultExtensions
{
    public static Results<TSuccessOut, TFailOut> Match<TSuccessOut, TFailOut>(
        this Result result,
        Func<TSuccessOut> onSuccess,
        Func<Result, TFailOut> onFailure)
        where TSuccessOut : IResult
        where TFailOut : IResult
        => result.IsSuccess ? onSuccess() : onFailure(result);

    public static Results<TSuccessOut, TFailOut> Match<TIn, TSuccessOut, TFailOut>(
        this Result<TIn> result,
        Func<TIn, TSuccessOut> onSuccess,
        Func<Result<TIn>, TFailOut> onFailure)
        where TSuccessOut : IResult
        where TFailOut : IResult
        => result.IsSuccess ? onSuccess(result.Value) : onFailure(result);
}
