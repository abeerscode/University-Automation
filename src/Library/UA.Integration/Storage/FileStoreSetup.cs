using System.Security.Cryptography;
using Microsoft.Extensions.DependencyInjection;
using UA.Facade.Interface.Integration;
using UA.Framework.Options;

namespace UA.Integration.Storage;

internal static class FileStoreSetup
{
    private const int KeySize = 32;

    public static IServiceCollection AddFileStore(this IServiceCollection services, bool isDevelopment)
    {
        var options = services.AddOptions<FileStoreOptions>().BindConfiguration(FileStoreOptions.SectionName);
        if (isDevelopment)
            options.PostConfigure(UseLocalFolder);
        options
            .Validate(store => Path.IsPathFullyQualified(store.Folder),
                "Set FileStore__Folder to the full path of a folder outside the site, for the uploaded files.")
            .Validate(store => IsKey(store.Key),
                "Set FileStore__Key to 32 random bytes in Base64, for example from: openssl rand -base64 32. Keep a copy: without it the files cannot be read.")
            .ValidateOnStart();
        return services.AddSingleton<IFileStore, EncryptedFileStore>();
    }

    private static bool IsKey(string? key) =>
        key is not null && Convert.TryFromBase64String(key, new byte[key.Length], out var length) && length == KeySize;

    /// <summary>Development works without any setting: the files and a key of their own are in the user's local data folder.</summary>
    private static void UseLocalFolder(FileStoreOptions store)
    {
        if (string.IsNullOrEmpty(store.Folder))
            store.Folder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create), "UAS", "files");
        if (!string.IsNullOrEmpty(store.Key))
            return;

        var keyFile = Path.Combine(store.Folder, "development.key");
        if (!File.Exists(keyFile))
        {
            Directory.CreateDirectory(store.Folder);
            File.WriteAllText(keyFile, Convert.ToBase64String(RandomNumberGenerator.GetBytes(KeySize)));
        }

        store.Key = File.ReadAllText(keyFile).Trim();
    }
}
