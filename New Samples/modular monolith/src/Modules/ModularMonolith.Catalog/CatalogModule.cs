using Microsoft.Extensions.DependencyInjection;
using ModularMonolith.Catalog.Contracts;
using ModularMonolith.Catalog.Services;
using ModularMonolith.Shared;

namespace ModularMonolith.Catalog;

/// <summary>
/// Entry point for the Catalog module.
/// The App calls RegisterServices() to wire the module into the DI container.
/// Only the public contract (ICatalogService) is registered — internals stay hidden.
/// </summary>
public class CatalogModule : IModule
{
    public void RegisterServices(IServiceCollection services)
    {
        // Register the internal service under the public interface.
        // CatalogService is internal; callers only see ICatalogService.
        services.AddSingleton<ICatalogService, CatalogService>();
    }
}
