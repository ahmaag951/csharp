using ModularMonolith.Shared;

namespace ModularMonolith.Orders.Contracts;

public interface IOrderService
{
    /// <summary>Places an order for one product. Returns the new order summary.</summary>
    Result<OrderDto> PlaceOrder(int customerId, int productId, int quantity);

    IEnumerable<OrderDto> GetAllOrders();
}

public record OrderDto(int Id, string CustomerName, string ProductName,
                       int Quantity, decimal Total, DateTime PlacedAt);
