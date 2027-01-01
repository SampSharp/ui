using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace SampSharp.Entities.Extensions.UI;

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
        services.TryAddSingleton<UiModels>();
        services.TryAddSingleton<UiViewLibrary>();
        services.TryAddSingleton<UiComponentViews>();
        services.AddSingleton<UiService>();
        services.AddSingleton<IUiService>(x => x.GetRequiredService<UiService>());

        return services.AddSystem<UiSystem>();
    }

    /// <summary>
    /// Keeps the views of the game mode as <c>*.ui.json</c> files in a directory.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="directory">The directory of the views.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddUiViewFiles(this IServiceCollection services, string directory)
    {
        return services.AddSingleton<IUiViewStore>(new UiFileViewStore(directory));
    }

    /// <summary>
    /// Adds the views which are embedded in an assembly, which can only be read. Views of stores which were added before
    /// take precedence over them.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="assembly">The assembly. See <see cref="UiResourceViewStore" /> for how to embed the views.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddUiViewResources(this IServiceCollection services, Assembly assembly)
    {
        return services.AddSingleton<IUiViewStore>(new UiResourceViewStore(assembly));
    }

    /// <summary>
    /// Looks for view models, marked with <see cref="UiModelAttribute" />, in an assembly other than the entry assembly.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="assembly">The assembly.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddUiModelsInAssembly(this IServiceCollection services, Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        return services.AddSingleton(new UiModelAssembly(assembly));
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
