using Microsoft.Extensions.DependencyInjection;

namespace UA.Facade.Tests;

public class DependencyInjectionTests
{
    [Fact]
    public void Business_layer_registers_its_services()
    {
        var services = new ServiceCollection();

        services.AddUniversityAutomationBusiness("Server=unused");

        Assert.NotEmpty(services);
    }
}
