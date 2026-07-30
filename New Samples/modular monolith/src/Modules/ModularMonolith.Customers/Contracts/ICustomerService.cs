using ModularMonolith.Shared;

namespace ModularMonolith.Customers.Contracts;

public interface ICustomerService
{
    Result<CustomerDto> GetCustomer(int customerId);
    IEnumerable<CustomerDto> GetAllCustomers();
}

public record CustomerDto(int Id, string Name, string Email);
