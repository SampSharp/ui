using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace SampSharp.Entities.SAMP.UI;

/// <summary>
/// Extension methods for adding the user interface services.
/// </summary>
public static class ServiceCollectionUiExtensions
{
    /// <summary>
    /// Adds <see cref="IUiService" /> and the system which updates shown views.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddPlayerUi(this IServiceCollection services)
    {
        if (services.Any(x => x.ServiceType == typeof(UiService)))
        {
            return services;
        }

        services.TryAddSingleton<IUiSurface, TextDrawSurface>();
        services.AddSingleton<UiService>();
        services.AddSingleton<IUiService>(x => x.GetRequiredService<UiService>());

        return services.AddSystem<UiSystem>();
    }

    /// <summary>
    /// Enables the user interface services.
    /// </summary>
    /// <param name="builder">The host builder.</param>
    /// <returns>The host builder for chaining.</returns>
    public static IEcsHostBuilder UsePlayerUi(this IEcsHostBuilder builder)
    {
        return builder.ConfigureServices(services => services.AddPlayerUi());
    }
}
