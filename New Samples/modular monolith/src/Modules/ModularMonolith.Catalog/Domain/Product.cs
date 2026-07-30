namespace ModularMonolith.Catalog.Domain;

/// <summary>
/// Internal domain model — NOT exposed outside the Catalog module.
/// Other modules must use the public contract (ICatalogService) instead.
/// </summary>
internal class Product
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public decimal Price { get; init; }
    public int Stock { get; private set; }

    public bool HasStock(int quantity) => Stock >= quantity;

    public void ReduceStock(int quantity)
    {
        if (!HasStock(quantity))
            throw new InvalidOperationException($"Insufficient stock for product '{Name}'.");
        Stock -= quantity;
    }

    // Factory — keeps construction inside the module
    public static Product Create(int id, string name, decimal price, int stock) =>
        new() { Id = id, Name = name, Price = price, Stock = stock };
}
