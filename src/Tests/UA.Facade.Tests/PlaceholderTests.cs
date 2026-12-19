using Microsoft.Extensions.DependencyInjection;

namespace UA.Facade.Tests;

/// <summary>Proves the test project runs. Replace with the first rule tests.</summary>
public class PlaceholderTests
{
    [Fact]
    public void Business_layer_registers_its_services()
    {
        var services = new ServiceCollection();

        services.AddUniversityAutomationBusiness("Server=unused");

        Assert.NotEmpty(services);
    }
}
