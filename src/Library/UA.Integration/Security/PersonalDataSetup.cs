using System.Security.Cryptography;
using Microsoft.Extensions.DependencyInjection;
using UA.Facade.Interface.Integration;
using UA.Framework.Options;

namespace UA.Integration.Security;

internal static class PersonalDataSetup
{
    private const int KeySize = 32;

    public static IServiceCollection AddPersonalDataCipher(this IServiceCollection services, bool isDevelopment)
    {
        var options = services.AddOptions<PersonalDataOptions>().BindConfiguration(PersonalDataOptions.SectionName);
        if (isDevelopment)
            options.PostConfigure(UseLocalKey);
        options
            .Validate(data => IsKey(data.Key),
                "Set PersonalData__Key to 32 random bytes in Base64, for example from: openssl rand -base64 32. Use another key than FileStore__Key, and keep a copy: without it the NID numbers cannot be read.")
            .ValidateOnStart();
        return services.AddSingleton<IPersonalDataCipher, PersonalDataCipher>();
    }

    private static bool IsKey(string? key) =>
        key is not null && Convert.TryFromBase64String(key, new byte[key.Length], out var length) && length == KeySize;

    /// <summary>Development works without any setting: a key of its own is in the user's local data folder.</summary>
    private static void UseLocalKey(PersonalDataOptions data)
    {
        if (!string.IsNullOrEmpty(data.Key))
            return;

        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create), "UAS");
        var keyFile = Path.Combine(folder, "personal-data-development.key");
        if (!File.Exists(keyFile))
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(keyFile, Convert.ToBase64String(RandomNumberGenerator.GetBytes(KeySize)));
        }

        data.Key = File.ReadAllText(keyFile).Trim();
    }
}
