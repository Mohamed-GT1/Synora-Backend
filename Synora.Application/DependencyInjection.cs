using Microsoft.Extensions.DependencyInjection;

namespace Synora.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Application services will be registered here in subsequent phases.
        return services;
    }
}
