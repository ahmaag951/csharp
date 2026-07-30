using Microsoft.Extensions.DependencyInjection;
using ModularMonolith.Catalog;
using ModularMonolith.Catalog.Contracts;
using ModularMonolith.Customers;
using ModularMonolith.Customers.Contracts;
using ModularMonolith.Orders;
using ModularMonolith.Orders.Contracts;
using ModularMonolith.Shared;

// ─────────────────────────────────────────────────────────────────────────────
//  MODULAR MONOLITH — key ideas
//
//  • Single deployable unit (one process), but internally split into modules.
//  • Each module owns its domain model — no other module touches it directly.
//  • Modules communicate only through public contracts (interfaces + DTOs).
//  • Dependency direction: App → Modules → Shared.  Never module → module internals.
//  • DI wires everything at startup; modules register themselves via IModule.
// ─────────────────────────────────────────────────────────────────────────────

// 1. Register all modules in the DI container
var services = new ServiceCollection();

// Each module registers only what it wants to expose.
IModule[] modules =
[
    new CatalogModule(),
    new CustomersModule(),
    new OrdersModule(),       // Orders depends on Catalog + Customers contracts
];

foreach (var module in modules)
    module.RegisterServices(services);

var sp = services.BuildServiceProvider();

// 2. Resolve top-level services (the App only knows about public contracts)
var catalog   = sp.GetRequiredService<ICatalogService>();
var customers = sp.GetRequiredService<ICustomerService>();
var orders    = sp.GetRequiredService<IOrderService>();

// ── Demo ─────────────────────────────────────────────────────────────────────

PrintHeader("CATALOG — available products");
foreach (var p in catalog.GetAllProducts())
    Console.WriteLine($"  [{p.Id}] {p.Name,-10}  ${p.Price,7:F2}   stock: {p.AvailableStock}");

PrintHeader("CUSTOMERS");
foreach (var c in customers.GetAllCustomers())
    Console.WriteLine($"  [{c.Id}] {c.Name}  <{c.Email}>");

PrintHeader("PLACING ORDERS");
PlaceOrder(orders, customerId: 1, productId: 1, quantity: 2);   // Alice buys 2 Laptops
PlaceOrder(orders, customerId: 2, productId: 2, quantity: 5);   // Bob   buys 5 Mice
PlaceOrder(orders, customerId: 1, productId: 99, quantity: 1);  // Invalid product
PlaceOrder(orders, customerId: 2, productId: 1, quantity: 99);  // Insufficient stock

PrintHeader("ORDER HISTORY");
foreach (var o in orders.GetAllOrders())
    Console.WriteLine($"  Order #{o.Id}  customer: {o.CustomerName,-12} " +
                      $"product: {o.ProductName,-10}  qty: {o.Quantity}  total: ${o.Total:F2}");

PrintHeader("CATALOG after reservations (stock updated inside Catalog module)");
foreach (var p in catalog.GetAllProducts())
    Console.WriteLine($"  [{p.Id}] {p.Name,-10}  stock remaining: {p.AvailableStock}");

// ── Helpers ──────────────────────────────────────────────────────────────────

static void PlaceOrder(IOrderService svc, int customerId, int productId, int quantity)
{
    var result = svc.PlaceOrder(customerId, productId, quantity);
    if (result.IsSuccess)
    {
        var o = result.Value!;
        Console.WriteLine($"  [OK] Order #{o.Id} placed  - {o.CustomerName} bought " +
                          $"{o.Quantity}x {o.ProductName}  (total ${o.Total:F2})");
    }
    else
    {
        Console.WriteLine($"  [FAIL] Order failed - {result.Error}");
    }
}

static void PrintHeader(string title)
{
    Console.WriteLine();
    Console.WriteLine($"-- {title} ");
    Console.WriteLine(new string('-', 60));
}
