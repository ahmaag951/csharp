namespace Cqrs.Core;

/// <summary>Handler for a query that returns a result.</summary>
public interface IQueryHandler<TQuery, TResult> where TQuery : IQuery<TResult>
{
    Task<TResult> HandleAsync(TQuery query);
}
