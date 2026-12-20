using System.Security.Cryptography;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using UA.Facade.Interface.Integration;
using UA.Framework.Options;
using UA.Integration;

namespace UA.Facade.Tests.Integration;

public sealed class EncryptedFileStoreTests : IDisposable
{
    private static readonly byte[] Content = "%PDF-1.7 গোপনীয়"u8.ToArray();

    private readonly string _folder = Directory.CreateTempSubdirectory("uas-files-").FullName;
    private readonly IFileStore _store;

    public EncryptedFileStoreTests() => _store = NewStore();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private IFileStore NewStore() =>
        Services(_folder, Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))).GetRequiredService<IFileStore>();

    private static ServiceProvider Services(string folder, string key)
    {
        var settings = new Dictionary<string, string?> { ["FileStore:Folder"] = folder, ["FileStore:Key"] = key };
        return new ServiceCollection()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().AddInMemoryCollection(settings).Build())
            .AddUniversityAutomationIntegration(useFakeAdapters: false).BuildServiceProvider();
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public async Task NFRSEC04_A_file_is_encrypted_on_disk_and_readable_through_the_store()
    {
        var key = await _store.SaveAsync(Content, Token);

        var onDisk = await File.ReadAllBytesAsync(Path.Combine(_folder, key), Token);
        Assert.Equal(-1, onDisk.AsSpan().IndexOf("%PDF"u8));
        Assert.Equal(Content, await _store.ReadAsync(key, Token));
        Assert.NotEqual(key, await _store.SaveAsync(Content, Token));
    }

    [Fact]
    public async Task NFRSEC04_A_changed_or_exchanged_file_or_another_key_is_refused()
    {
        var first = await _store.SaveAsync(Content, Token);
        var second = await _store.SaveAsync(Content, Token);
        await Assert.ThrowsAnyAsync<CryptographicException>(() => NewStore().ReadAsync(first, Token));

        File.Copy(Path.Combine(_folder, first), Path.Combine(_folder, second), overwrite: true);
        await Assert.ThrowsAnyAsync<CryptographicException>(() => _store.ReadAsync(second, Token));

        var bytes = await File.ReadAllBytesAsync(Path.Combine(_folder, first), Token);
        bytes[^1] ^= 1;
        await File.WriteAllBytesAsync(Path.Combine(_folder, first), bytes, Token);
        await Assert.ThrowsAnyAsync<CryptographicException>(() => _store.ReadAsync(first, Token));
    }

    [Fact]
    public async Task SR20_A_deleted_file_is_gone()
    {
        var key = await _store.SaveAsync(Content, Token);

        await _store.DeleteAsync(key, Token);

        Assert.False(File.Exists(Path.Combine(_folder, key)));
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("files", null)]
    [InlineData(null, "c2hvcnQ=")]
    [InlineData(null, "not base64")]
    public void NFRSEC04_Outside_development_folder_and_key_must_be_set(string? folder, string? key)
    {
        using var provider = Services(folder ?? _folder, key ?? Convert.ToBase64String(new byte[32]));

        Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<IOptions<FileStoreOptions>>().Value);
    }
}
