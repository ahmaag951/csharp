using Cqrs.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Cqrs.Application;

/// <summary>
/// Central mediator that resolves the correct handler from DI at runtime using reflection,
/// mirroring the Dispatcher pattern used in the main project — but without ABP.
/// </summary>
public sealed class Dispatcher : IDispatcher
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<Dispatcher> _logger;

    public Dispatcher(IServiceProvider serviceProvider, ILogger<Dispatcher> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public async Task DispatchAsync(ICommand command)
    {
        var handlerType = typeof(ICommandHandler<>).MakeGenericType(command.GetType());

        _logger.LogInformation("Dispatching command: {CommandType}", command.GetType().Name);

        dynamic handler = _serviceProvider.GetRequiredService(handlerType);
        await handler.HandleAsync((dynamic)command);

        _logger.LogInformation("Command {CommandType} completed", command.GetType().Name);
    }

    public async Task<TResult> DispatchAsync<TResult>(ICommand<TResult> command)
    {
        var handlerType = typeof(ICommandHandler<,>).MakeGenericType(command.GetType(), typeof(TResult));

        _logger.LogInformation("Dispatching command: {CommandType}", command.GetType().Name);

        dynamic handler = _serviceProvider.GetRequiredService(handlerType);
        TResult result = await handler.HandleAsync((dynamic)command);

        _logger.LogInformation("Command {CommandType} completed", command.GetType().Name);
        return result;
    }

    public async Task<TResult> DispatchAsync<TResult>(IQuery<TResult> query)
    {
        var handlerType = typeof(IQueryHandler<,>).MakeGenericType(query.GetType(), typeof(TResult));

        _logger.LogInformation("Dispatching query: {QueryType}", query.GetType().Name);

        dynamic handler = _serviceProvider.GetRequiredService(handlerType);
        TResult result = await handler.HandleAsync((dynamic)query);

        _logger.LogInformation("Query {QueryType} completed", query.GetType().Name);
        return result;
    }
}
