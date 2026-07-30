namespace ModularMonolith.Orders.Domain;

internal record OrderItem(int ProductId, string ProductName, decimal UnitPrice, int Quantity);
