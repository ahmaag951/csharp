using Microsoft.Extensions.DependencyInjection;
using ModularMonolith.Orders.Contracts;
using ModularMonolith.Orders.Services;
using ModularMonolith.Shared;

namespace ModularMonolith.Orders;

public class OrdersModule : IModule
{
    public void RegisterServices(IServiceCollection services)
    {
        services.AddSingleton<IOrderService, OrderService>();
    }
}
