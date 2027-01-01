using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace SampSharp.Entities.Extensions.UI.Editor;

/// <summary>
/// Extension methods for enabling the user interface editor.
/// </summary>
public static class UiEditorExtensions
{
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Adds <see cref="IUiEditorService" />.
        /// </summary>
        public IServiceCollection AddPlayerUiEditor(Action<UiEditorOptions>? configure = null)
        {
            if (services.Any(x => x.ServiceType == typeof(UiEditorService)))
            {
                return services;
            }

            var options = new UiEditorOptions();
            configure?.Invoke(options);

            services.AddPlayerUi();
            services.TryAddSingleton(TimeProvider.System);

            return services
                .AddSingleton(options)
                .AddSingleton<UiEditorService>()
                .AddSingleton<IUiEditorService>(x => x.GetRequiredService<UiEditorService>())
                .AddSystem<UiEditorSystem>();
        }
    }

    extension(IEcsHostBuilder builder)
    {
        /// <summary>
        /// Enables the user interface editor.
        /// </summary>
        public IEcsHostBuilder UsePlayerUiEditor(Action<UiEditorOptions>? configure = null)
        {
            return builder.ConfigureServices(services => services.AddPlayerUiEditor(configure));
        }
    }
}
