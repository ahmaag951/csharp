namespace Cqrs.Core;

/// <summary>Handler for a command that returns no result.</summary>
public interface ICommandHandler<TCommand> where TCommand : ICommand
{
    Task HandleAsync(TCommand command);
}

/// <summary>Handler for a command that returns a result.</summary>
public interface ICommandHandler<TCommand, TResult> where TCommand : ICommand<TResult>
{
    Task<TResult> HandleAsync(TCommand command);
}
