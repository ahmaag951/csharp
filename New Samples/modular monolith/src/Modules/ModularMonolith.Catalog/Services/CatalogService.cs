using ModularMonolith.Catalog.Contracts;
using ModularMonolith.Catalog.Domain;
using ModularMonolith.Shared;

namespace ModularMonolith.Catalog.Services;

/// <summary>
/// Internal implementation of ICatalogService.
/// Uses an in-memory store to keep the sample self-contained.
/// </summary>
internal class CatalogService : ICatalogService
{
    // In a real app this would be a DbContext or repository scoped per module.
    private readonly Dictionary<int, Product> _products = new()
    {
        [1] = Product.Create(1, "Laptop",    999.99m, 10),
        [2] = Product.Create(2, "Mouse",      29.99m, 50),
        [3] = Product.Create(3, "Keyboard",   79.99m, 30),
    };

    public Result<ProductDto> GetProduct(int productId)
    {
        if (!_products.TryGetValue(productId, out var product))
            return Result<ProductDto>.Failure($"Product {productId} not found.");

        return Result<ProductDto>.Success(ToDto(product));
    }

    public Result<bool> ReserveStock(int productId, int quantity)
    {
        if (!_products.TryGetValue(productId, out var product))
            return Result<bool>.Failure($"Product {productId} not found.");

        if (!product.HasStock(quantity))
            return Result<bool>.Failure(
                $"Only {product.Stock} unit(s) of '{product.Name}' available.");

        product.ReduceStock(quantity);
        return Result<bool>.Success(true);
    }

    public IEnumerable<ProductDto> GetAllProducts() =>
        _products.Values.Select(ToDto);

    private static ProductDto ToDto(Product p) =>
        new(p.Id, p.Name, p.Price, p.Stock);
}
