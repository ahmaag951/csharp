using Microsoft.Extensions.DependencyInjection;

namespace ModularMonolith.Shared;

/// <summary>
/// Each module implements this interface to register its own services.
/// The App calls RegisterServices() on every module at startup.
/// </summary>
public interface IModule
{
    void RegisterServices(IServiceCollection services);
}
