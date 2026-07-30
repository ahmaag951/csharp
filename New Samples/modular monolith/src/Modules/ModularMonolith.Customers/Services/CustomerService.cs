using ModularMonolith.Customers.Contracts;
using ModularMonolith.Customers.Domain;
using ModularMonolith.Shared;

namespace ModularMonolith.Customers.Services;

internal class CustomerService : ICustomerService
{
    private readonly Dictionary<int, Customer> _customers = new()
    {
        [1] = Customer.Create(1, "Alice Johnson", "alice@example.com"),
        [2] = Customer.Create(2, "Bob Smith",     "bob@example.com"),
    };

    public Result<CustomerDto> GetCustomer(int customerId)
    {
        if (!_customers.TryGetValue(customerId, out var customer))
            return Result<CustomerDto>.Failure($"Customer {customerId} not found.");

        return Result<CustomerDto>.Success(new CustomerDto(customer.Id, customer.Name, customer.Email));
    }

    public IEnumerable<CustomerDto> GetAllCustomers() =>
        _customers.Values.Select(c => new CustomerDto(c.Id, c.Name, c.Email));
}
