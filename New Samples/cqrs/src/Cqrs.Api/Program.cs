using Cqrs.Application;
using Cqrs.Application.Products;
using Cqrs.Core;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

// ── Build DI container ────────────────────────────────────────────────────────

var services = new ServiceCollection();

// Logging
services.AddLogging(b => b.AddConsole().SetMinimumLevel(LogLevel.Information));

// Shared in-memory store (singleton so both handlers share the same data)
services.AddSingleton<ProductStore>();

// Dispatcher (singleton — stateless, safe to reuse)
services.AddSingleton<IDispatcher, Dispatcher>();

// Command handlers
services.AddTransient<ICommandHandler<CreateProductCommand, Guid>, CreateProductCommandHandler>();

// Query handlers
services.AddTransient<IQueryHandler<GetProductQuery, ProductDto?>, GetProductQueryHandler>();

await using var provider = services.BuildServiceProvider();

// ── Run demo ──────────────────────────────────────────────────────────────────

var dispatcher = provider.GetRequiredService<IDispatcher>();

Console.WriteLine("=== CQRS Dispatcher Demo ===\n");

// 1. Dispatch a command — create a product
Console.WriteLine(">> Dispatching CreateProductCommand...");
Guid productId = await dispatcher.DispatchAsync<Guid>(new CreateProductCommand("Wathq API Subscription", 299.99m));
Console.WriteLine($"   Created product with Id: {productId}\n");

// 2. Dispatch a query — retrieve the same product
Console.WriteLine(">> Dispatching GetProductQuery...");
ProductDto? product = await dispatcher.DispatchAsync<ProductDto?>(new GetProductQuery(productId));

if (product is not null)
    Console.WriteLine($"   Found: Id={product.Id}, Name={product.Name}, Price={product.Price:C}");
else
    Console.WriteLine("   Product not found.");

// 3. Query for a non-existent product
Console.WriteLine("\n>> Dispatching GetProductQuery for unknown Id...");
ProductDto? missing = await dispatcher.DispatchAsync<ProductDto?>(new GetProductQuery(Guid.NewGuid()));
Console.WriteLine(missing is null ? "   Product not found (expected)." : $"   Found: {missing}");

Console.WriteLine("\n=== Done ===");
