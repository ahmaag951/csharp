using Cqrs.Core;

namespace Cqrs.Application.Products;

// ── Command ──────────────────────────────────────────────────────────────────

/// <summary>Creates a new product and returns its generated Id.</summary>
public record CreateProductCommand(string Name, decimal Price) : ICommand<Guid>;

// ── Handler ───────────────────────────────────────────────────────────────────

public class CreateProductCommandHandler : ICommandHandler<CreateProductCommand, Guid>
{
    private readonly ProductStore _store;

    public CreateProductCommandHandler(ProductStore store)
    {
        _store = store;
    }

    public Task<Guid> HandleAsync(CreateProductCommand command)
    {
        if (string.IsNullOrWhiteSpace(command.Name))
            throw new ArgumentException("Product name cannot be empty.");

        if (command.Price <= 0)
            throw new ArgumentException("Product price must be greater than zero.");

        var product = new Product(Guid.NewGuid(), command.Name, command.Price);
        _store.Add(product);

        return Task.FromResult(product.Id);
    }
}
