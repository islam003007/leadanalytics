using LeadAnalytics.SharedKernel;

namespace LeadAnalytics.Application.Errors;

public static class PageErrors
{
    public const string InvalidPageCode = "Pagination.InvalidPage";
    public const string InvalidPageSizeCode = "Pagination.InvalidPageSize";
    public const string InvalidSortCode = "Pagination.InvalidSort";
    public const string InvalidCursorCode = "Pagination.InvalidCursor";

    public static Error InvalidPage() =>
        Error.Problem(InvalidPageCode, "Page must be greater than or equal to 1.");

    public static Error InvalidPageSize(int max) =>
        Error.Problem(InvalidPageSizeCode, $"Page size must be between 1 and {max}.");

    public static Error InvalidSort(string sortBy) =>
        Error.Problem(InvalidSortCode, $"The sort field '{sortBy}' is not supported.");

    public static Error InvalidCursor() =>
        Error.Problem(InvalidCursorCode, "The pagination cursor is invalid.");
}
