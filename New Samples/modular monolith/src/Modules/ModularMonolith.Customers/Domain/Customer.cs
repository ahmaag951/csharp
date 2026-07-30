namespace ModularMonolith.Customers.Domain;

internal class Customer
{
    public int Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;

    public static Customer Create(int id, string name, string email) =>
        new() { Id = id, Name = name, Email = email };
}
