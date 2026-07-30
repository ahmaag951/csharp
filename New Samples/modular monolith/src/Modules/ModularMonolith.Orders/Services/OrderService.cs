using ModularMonolith.Catalog.Contracts;
using ModularMonolith.Customers.Contracts;
using ModularMonolith.Orders.Contracts;
using ModularMonolith.Orders.Domain;
using ModularMonolith.Shared;

namespace ModularMonolith.Orders.Services;

/// <summary>
/// Orders module depends on OTHER modules only through their public contracts.
/// It never references internal types from Catalog or Customers.
/// </summary>
internal class OrderService : IOrderService
{
    private readonly ICatalogService _catalog;
    private readonly ICustomerService _customers;
    private readonly List<Order> _orders = [];
    private int _nextId = 1;

    public OrderService(ICatalogService catalog, ICustomerService customers)
    {
        _catalog   = catalog;
        _customers = customers;
    }

    public Result<OrderDto> PlaceOrder(int customerId, int productId, int quantity)
    {
        // 1. Validate customer exists
        var customerResult = _customers.GetCustomer(customerId);
        if (!customerResult.IsSuccess)
            return Result<OrderDto>.Failure(customerResult.Error!);

        // 2. Validate product exists
        var productResult = _catalog.GetProduct(productId);
        if (!productResult.IsSuccess)
            return Result<OrderDto>.Failure(productResult.Error!);

        // 3. Reserve stock in the Catalog module
        var stockResult = _catalog.ReserveStock(productId, quantity);
        if (!stockResult.IsSuccess)
            return Result<OrderDto>.Failure(stockResult.Error!);

        // 4. Create the order inside the Orders module
        var product = productResult.Value!;
        var customer = customerResult.Value!;

        var items = new List<OrderItem>
        {
            new(product.Id, product.Name, product.Price, quantity)
        };

        var order = Order.Create(_nextId++, customerId, items);
        _orders.Add(order);

        return Result<OrderDto>.Success(ToDto(order, customer.Name, product.Name));
    }

    public IEnumerable<OrderDto> GetAllOrders()
    {
        foreach (var order in _orders)
        {
            var customer = _customers.GetCustomer(order.CustomerId);
            var firstItem = order.Items[0];
            yield return ToDto(order, customer.Value?.Name ?? "Unknown", firstItem.ProductName);
        }
    }

    private static OrderDto ToDto(Order order, string customerName, string productName)
    {
        var item = order.Items[0];
        return new OrderDto(order.Id, customerName, productName,
                            item.Quantity, order.Total, order.PlacedAt);
    }
}
