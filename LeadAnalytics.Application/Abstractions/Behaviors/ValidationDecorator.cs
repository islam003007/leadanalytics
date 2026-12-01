using LeadAnalytics.Application.Abstractions.Messaging;
using LeadAnalytics.SharedKernel;
using FluentValidation;
using FluentValidation.Results;

namespace LeadAnalytics.Application.Abstractions.Behaviors;

internal static class ValidationDecorator
{
    internal class QueryHandler<TQuery, TResponse> : IQueryHandler<TQuery, TResponse>
        where TQuery : IQuery<TResponse>
    {
        private readonly IQueryHandler<TQuery, TResponse> _innerHandler;
        private readonly IEnumerable<IValidator<TQuery>> _validators;

        public QueryHandler(IQueryHandler<TQuery, TResponse> innerHandler, IEnumerable<IValidator<TQuery>> validators)
        {
            _innerHandler = innerHandler;
            _validators = validators;
        }

        public async Task<Result<TResponse>> HandleAsync(TQuery query, CancellationToken cancellationToken = default)
        {
            var failures = await ValidateAsync(query, _validators);

            return failures.Length == 0
                ? await _innerHandler.HandleAsync(query, cancellationToken)
                : Result.Failure<TResponse>(CreateValidationError(failures));
        }
    }

    internal class CommandHandler<TCommand, TResponse> : ICommandHandler<TCommand, TResponse>
        where TCommand : ICommand<TResponse>
    {
        private readonly ICommandHandler<TCommand, TResponse> _innerHandler;
        private readonly IEnumerable<IValidator<TCommand>> _validators;

        public CommandHandler(ICommandHandler<TCommand, TResponse> innerHandler, IEnumerable<IValidator<TCommand>> validators)
        {
            _innerHandler = innerHandler;
            _validators = validators;
        }

        public async Task<Result<TResponse>> HandleAsync(TCommand command, CancellationToken cancellationToken = default)
        {
            var failures = await ValidateAsync(command, _validators);

            return failures.Length == 0
                ? await _innerHandler.HandleAsync(command, cancellationToken)
                : Result.Failure<TResponse>(CreateValidationError(failures));
        }
    }

    internal class CommandHandler<TCommand> : ICommandHandler<TCommand>
        where TCommand : ICommand
    {
        private readonly ICommandHandler<TCommand> _innerHandler;
        private readonly IEnumerable<IValidator<TCommand>> _validators;

        public CommandHandler(ICommandHandler<TCommand> innerHandler, IEnumerable<IValidator<TCommand>> validators)
        {
            _innerHandler = innerHandler;
            _validators = validators;
        }

        public async Task<Result> HandleAsync(TCommand command, CancellationToken cancellationToken = default)
        {
            var failures = await ValidateAsync(command, _validators);

            return failures.Length == 0
                ? await _innerHandler.HandleAsync(command, cancellationToken)
                : Result.Failure(CreateValidationError(failures));
        }
    }

    private static async Task<ValidationFailure[]> ValidateAsync<T>(
        T command,
        IEnumerable<IValidator<T>> validators)
    {
        if (!validators.Any())
            return [];

        var context = new ValidationContext<T>(command);

        var results = await Task.WhenAll(validators.Select(validator => validator.ValidateAsync(context)));

        return results
            .Where(result => !result.IsValid)
            .SelectMany(result => result.Errors)
            .ToArray();
    }

    private static ValidationError CreateValidationError(ValidationFailure[] failures) =>
        new(failures.Select(f => Error.Problem(f.ErrorCode, f.ErrorMessage)));
}
