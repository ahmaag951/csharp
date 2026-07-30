namespace ModularMonolith.Orders.Domain;

internal class Order
{
    public int Id { get; init; }
    public int CustomerId { get; init; }
    public List<OrderItem> Items { get; init; } = [];
    public DateTime PlacedAt { get; init; }

    public decimal Total => Items.Sum(i => i.UnitPrice * i.Quantity);

    public static Order Create(int id, int customerId, List<OrderItem> items) =>
        new() { Id = id, CustomerId = customerId, Items = items, PlacedAt = DateTime.UtcNow };
}
