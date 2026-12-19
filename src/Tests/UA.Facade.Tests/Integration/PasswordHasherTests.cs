using Microsoft.Extensions.DependencyInjection;
using UA.Facade.Interface.Integration;
using UA.Integration;

namespace UA.Facade.Tests.Integration;

public class PasswordHasherTests
{
    private readonly IPasswordHasher _hasher = new ServiceCollection()
        .AddUniversityAutomationIntegration(useFakeAdapters: true)
        .BuildServiceProvider()
        .GetRequiredService<IPasswordHasher>();

    [Fact]
    public void NFRSEC02_Hash_verifies_only_the_same_password()
    {
        var hash = _hasher.Hash("Correct-Horse-1");

        Assert.True(_hasher.Verify("Correct-Horse-1", hash));
        Assert.False(_hasher.Verify("correct-Horse-1", hash));
    }

    [Fact]
    public void NFRSEC02_Hash_is_salted_slow_and_fits_the_column()
    {
        var first = _hasher.Hash("Correct-Horse-1");

        Assert.NotEqual(first, _hasher.Hash("Correct-Horse-1"));
        Assert.Matches(@"^\$2[aby]\$12\$", first);
        Assert.True(first.Length <= 200); // sec.UserAccount.PasswordHash
    }

    [Fact]
    public void NFRSEC02_Characters_after_72_bytes_count()
    {
        var longPassword = new string('ক', 30); // 90 bytes in UTF-8

        Assert.False(_hasher.Verify(longPassword + "2", _hasher.Hash(longPassword + "1")));
    }
}
