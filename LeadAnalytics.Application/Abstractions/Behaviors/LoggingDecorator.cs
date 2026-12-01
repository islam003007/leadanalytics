using LeadAnalytics.Application.Abstractions.Messaging;
using LeadAnalytics.SharedKernel;
using Microsoft.Extensions.Logging;

namespace LeadAnalytics.Application.Abstractions.Behaviors;

internal static class LoggingDecorator
{
    internal class QueryHandler<TQuery, TResponse> : IQueryHandler<TQuery, TResponse>
        where TQuery : IQuery<TResponse>
    {
        private readonly ILogger<QueryHandler<TQuery, TResponse>> _logger;
        private readonly IQueryHandler<TQuery, TResponse> _innerHandler;

        public QueryHandler(
            ILogger<QueryHandler<TQuery, TResponse>> logger,
            IQueryHandler<TQuery, TResponse> innerHandler)
        {
            _logger = logger;
            _innerHandler = innerHandler;
        }

        public async Task<Result<TResponse>> HandleAsync(TQuery query, CancellationToken cancellationToken = default)
        {
            var queryName = query.GetType().Name;

            _logger.LogInformation("Processing query {Query}", queryName);

            var result = await _innerHandler.HandleAsync(query, cancellationToken);

            if (result.IsSuccess)
                _logger.LogInformation("Completed query {Query}", queryName);
            else
                _logger.LogInformation("Completed query {Query} with error {@Error}", queryName, result.Error);

            return result;
        }
    }

    internal class CommandHandler<TCommand, TResponse> : ICommandHandler<TCommand, TResponse>
        where TCommand : ICommand<TResponse>
    {
        private readonly ILogger<CommandHandler<TCommand, TResponse>> _logger;
        private readonly ICommandHandler<TCommand, TResponse> _innerHandler;

        public CommandHandler(
            ILogger<CommandHandler<TCommand, TResponse>> logger,
            ICommandHandler<TCommand, TResponse> innerHandler)
        {
            _logger = logger;
            _innerHandler = innerHandler;
        }

        public async Task<Result<TResponse>> HandleAsync(TCommand command, CancellationToken cancellationToken = default)
        {
            var commandName = command.GetType().Name;

            _logger.LogInformation("Processing command {Command}", commandName);

            var result = await _innerHandler.HandleAsync(command, cancellationToken);

            if (result.IsSuccess)
                _logger.LogInformation("Completed command {Command}", commandName);
            else
                _logger.LogInformation("Completed command {Command} with error {@Error}", commandName, result.Error);

            return result;
        }
    }

    internal class CommandHandler<TCommand> : ICommandHandler<TCommand>
        where TCommand : ICommand
    {
        private readonly ILogger<CommandHandler<TCommand>> _logger;
        private readonly ICommandHandler<TCommand> _innerHandler;

        public CommandHandler(
            ILogger<CommandHandler<TCommand>> logger,
            ICommandHandler<TCommand> innerHandler)
        {
            _logger = logger;
            _innerHandler = innerHandler;
        }

        public async Task<Result> HandleAsync(TCommand command, CancellationToken cancellationToken = default)
        {
            var commandName = command.GetType().Name;

            _logger.LogInformation("Processing command {Command}", commandName);

            var result = await _innerHandler.HandleAsync(command, cancellationToken);

            if (result.IsSuccess)
                _logger.LogInformation("Completed command {Command}", commandName);
            else
                _logger.LogInformation("Completed command {Command} with error {@Error}", commandName, result.Error);

            return result;
        }
    }
}
