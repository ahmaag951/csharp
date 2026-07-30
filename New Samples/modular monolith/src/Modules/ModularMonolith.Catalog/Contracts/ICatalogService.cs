using ModularMonolith.Shared;

namespace ModularMonolith.Catalog.Contracts;

/// <summary>
/// Public contract for the Catalog module.
/// Other modules depend on this interface, NOT on concrete types.
/// </summary>
public interface ICatalogService
{
    Result<ProductDto> GetProduct(int productId);
    Result<bool> ReserveStock(int productId, int quantity);
    IEnumerable<ProductDto> GetAllProducts();
}

/// <summary>
/// Data Transfer Object exposed by the Catalog module to the outside world.
/// Hides the internal Product domain model.
/// </summary>
public record ProductDto(int Id, string Name, decimal Price, int AvailableStock);
