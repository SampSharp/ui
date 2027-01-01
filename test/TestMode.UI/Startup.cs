using System.Runtime.CompilerServices;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SampSharp.Entities;
using SampSharp.Entities.Extensions.UI;
using SampSharp.Entities.Extensions.UI.Editor;
using SampSharp.Entities.SAMP;
using SampSharp.Entities.SAMP.Commands;
using SampSharp.Entities.SAMP.Inspector;
using SampSharp.OpenMp.Core;

namespace TestMode.UI;

public class Startup : IEcsStartup
{
    public void Initialize(IStartupContext context)
    {
        context.UseEntities()
            .UseCommands()
            .UsePlayerUi()
            .UsePlayerUiEditor()
            // The entity tree of the running game mode, at http://localhost:5075/.
            .UseInspector();
    }

    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        // The source files, so that views which are saved in game end up in the project.
        services.AddUiViewFiles(SourceDirectory());
    }

    private static string SourceDirectory([CallerFilePath] string source = "")
    {
        return Path.Combine(Path.GetDirectoryName(source)!, "views");
    }

    public void Configure(IEcsBuilder builder)
    {
    }
}
