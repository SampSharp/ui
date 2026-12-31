using Microsoft.Extensions.DependencyInjection;
using Moq;
using Shouldly;
using Xunit;

namespace SampSharp.Entities.SAMP.UI.Tests;

public class ServiceCollectionUiExtensionsTests
{
    [Fact]
    public void AddPlayerUi_should_register_service_and_system_once()
    {
        var services = new ServiceCollection()
            .AddSingleton(Mock.Of<IWorldService>())
            .AddSingleton(Mock.Of<IEntityManager>())
            .AddPlayerUi()
            .AddPlayerUi();

        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<IUiService>().ShouldBeSameAs(provider.GetRequiredService<UiService>());
        provider.GetServices<UiSystem>().Count().ShouldBe(1);
    }
}
