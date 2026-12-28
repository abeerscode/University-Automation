using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using UA.Facade.Interface.Integration;
using UA.Framework.Options;
using UA.Integration;

namespace UA.Facade.Tests.Integration;

public class PersonalDataCipherTests
{
    private const string Number = "20070000000001041";
    private const string Owner = "26101041";

    private static readonly string Key = NewKey();

    private static string NewKey() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    private static ServiceProvider Services(string? key, string version = "1", bool isDevelopment = false)
    {
        var settings = new Dictionary<string, string?> { ["PersonalData:Key"] = key, ["PersonalData:KeyVersion"] = version };
        return new ServiceCollection()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(settings).Build())
            .AddUniversityAutomationIntegration(isDevelopment).BuildServiceProvider();
    }

    private static IPersonalDataCipher Cipher(string? key = null, string version = "1") =>
        Services(key ?? Key, version).GetRequiredService<IPersonalDataCipher>();

    [Fact]
    public void NFRPRV02_A_number_is_unreadable_until_it_is_decrypted_and_looks_different_each_time()
    {
        var encrypted = Cipher().Encrypt(Number, Owner);

        Assert.Equal(-1, encrypted.AsSpan().IndexOf("2007"u8));
        Assert.Equal(Number, Cipher().Decrypt(encrypted, Owner));
        Assert.NotEqual(encrypted, Cipher().Encrypt(Number, Owner));
    }

    [Fact]
    public void NFRPRV02_A_number_copied_to_another_student_or_changed_is_refused()
    {
        var encrypted = Cipher().Encrypt(Number, Owner);

        Assert.ThrowsAny<CryptographicException>(() => Cipher().Decrypt(encrypted, "26101042"));
        Assert.ThrowsAny<CryptographicException>(() => Cipher(NewKey()).Decrypt(encrypted, Owner));
        encrypted[15] ^= 1;
        Assert.ThrowsAny<CryptographicException>(() => Cipher().Decrypt(encrypted, Owner));
        Assert.Throws<InvalidDataException>(() => Cipher().Decrypt([1, 2, 3], Owner));
    }

    [Fact]
    public void NFRPRV02_The_version_of_the_key_is_stored_and_checked()
    {
        var encrypted = Cipher(version: "2").Encrypt(Number, Owner);

        Assert.Equal(2, encrypted[0]);
        Assert.Contains("version 2", Assert.Throws<InvalidOperationException>(() => Cipher().Decrypt(encrypted, Owner)).Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("c2hvcnQ=")]
    [InlineData("not base64")]
    public void NFRPRV02_Outside_development_a_key_must_be_set(string? key)
    {
        using var provider = Services(key);

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<PersonalDataOptions>>().Value);
    }
}
