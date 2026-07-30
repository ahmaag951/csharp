namespace Cqrs.Application;

/// <summary>Simple in-memory product store shared as a singleton.</summary>
public class ProductStore
{
    private readonly Dictionary<Guid, Product> _products = new();

    public void Add(Product product) => _products[product.Id] = product;

    public Product? FindById(Guid id) => _products.TryGetValue(id, out var p) ? p : null;
}

public record Product(Guid Id, string Name, decimal Price);
