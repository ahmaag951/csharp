namespace Cqrs.Core;

public interface IDispatcher
{
    Task DispatchAsync(ICommand command);
    Task<TResult> DispatchAsync<TResult>(ICommand<TResult> command);
    Task<TResult> DispatchAsync<TResult>(IQuery<TResult> query);
}
