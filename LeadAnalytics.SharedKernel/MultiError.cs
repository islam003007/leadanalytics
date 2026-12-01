namespace LeadAnalytics.SharedKernel;

public record MultiError : Error
{
    public const string MultipleErrorsCode = "General.MultipleErrors";

    public IReadOnlyCollection<Error> Errors { get; }

    public MultiError(IEnumerable<Error> errors) : this(MultipleErrorsCode, "One or more errors occurred", errors)
    {
    }

    protected MultiError(string code, string description, IEnumerable<Error> errors) :
        base(code, description, ErrorType.MultiError)
    {
        Errors = errors.ToList();
    }
}
