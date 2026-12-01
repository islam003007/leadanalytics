namespace LeadAnalytics.SharedKernel;

public record ValidationError : MultiError
{
    public const string GeneralCode = "Validation.General";

    public ValidationError(IEnumerable<Error> errors) :
        base(GeneralCode, "One or more validation errors occurred", errors)
    {
    }
}
