using Microsoft.Extensions.DependencyInjection;
using ModularMonolith.Customers.Contracts;
using ModularMonolith.Customers.Services;
using ModularMonolith.Shared;

namespace ModularMonolith.Customers;

public class CustomersModule : IModule
{
    public void RegisterServices(IServiceCollection services)
    {
        services.AddSingleton<ICustomerService, CustomerService>();
    }
}
