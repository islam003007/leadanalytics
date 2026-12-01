using LeadAnalytics.SharedKernel;
using Microsoft.AspNetCore.Http.HttpResults;

namespace LeadAnalytics.Api.Extensions;

public static class CustomResults
{
    public static ProblemHttpResult Problem<TValue>(Result<TValue> result)
    {
        if (result.IsSuccess)
            throw new InvalidOperationException("A problem cannot be created for a successful result.");

        return CreateProblem(result.Error);
    }

    public static ProblemHttpResult Problem(Result result)
    {
        if (result.IsSuccess)
            throw new InvalidOperationException("A problem cannot be created for a successful result.");

        return CreateProblem(result.Error);
    }

    private static ProblemHttpResult CreateProblem(Error error) =>
        TypedResults.Problem(
            title: error.Code,
            detail: error.Description,
            type: GetType(error.Type),
            statusCode: GetStatusCode(error.Type),
            extensions: GetErrors(error));

    private static string GetType(ErrorType errorType) =>
        errorType switch
        {
            ErrorType.MultiError or ErrorType.Problem => "https://tools.ietf.org/html/rfc7231#section-6.5.1",
            ErrorType.NotFound => "https://tools.ietf.org/html/rfc7231#section-6.5.4",
            ErrorType.Conflict => "https://tools.ietf.org/html/rfc7231#section-6.5.8",
            ErrorType.Forbidden => "https://datatracker.ietf.org/doc/html/rfc7231#section-6.5.3",
            _ => "https://tools.ietf.org/html/rfc7231#section-6.6.1"
        };

    private static int GetStatusCode(ErrorType errorType) =>
        errorType switch
        {
            ErrorType.MultiError or ErrorType.Problem => StatusCodes.Status400BadRequest,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status500InternalServerError
        };

    private static Dictionary<string, object?>? GetErrors(Error error)
    {
        if (error is not MultiError multiError)
            return null;

        return new Dictionary<string, object?>
        {
            ["errors"] = multiError.Errors
                .Select(x => new { code = x.Code, description = x.Description })
                .ToArray()
        };
    }
}
