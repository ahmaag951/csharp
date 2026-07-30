using Cqrs.Core;

namespace Cqrs.Application.Products;

// ── DTO ───────────────────────────────────────────────────────────────────────

public record ProductDto(Guid Id, string Name, decimal Price);

// ── Query ─────────────────────────────────────────────────────────────────────

/// <summary>Retrieves a product by Id.</summary>
public record GetProductQuery(Guid Id) : IQuery<ProductDto?>;

// ── Handler ───────────────────────────────────────────────────────────────────

public class GetProductQueryHandler : IQueryHandler<GetProductQuery, ProductDto?>
{
    private readonly ProductStore _store;

    public GetProductQueryHandler(ProductStore store)
    {
        _store = store;
    }

    public Task<ProductDto?> HandleAsync(GetProductQuery query)
    {
        var product = _store.FindById(query.Id);

        var dto = product is null
            ? null
            : new ProductDto(product.Id, product.Name, product.Price);

        return Task.FromResult(dto);
    }
}
