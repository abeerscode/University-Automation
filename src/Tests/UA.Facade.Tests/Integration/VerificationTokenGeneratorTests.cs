using Microsoft.Extensions.DependencyInjection;
using UA.Facade.Interface.Integration;
using UA.Integration;

namespace UA.Facade.Tests.Integration;

public class VerificationTokenGeneratorTests
{
    [Fact]
    public void FRSEC02_Codes_have_6_digits_and_differ()
    {
        var generator = new ServiceCollection().AddUniversityAutomationIntegration(useFakeAdapters: true)
            .BuildServiceProvider().GetRequiredService<IVerificationTokenGenerator>();

        var codes = Enumerable.Range(0, 200).Select(_ => generator.CreateCode()).ToList();

        Assert.All(codes, code => Assert.Matches("^[0-9]{6}$", code));
        Assert.True(codes.Distinct().Count() > 190);
    }
}
