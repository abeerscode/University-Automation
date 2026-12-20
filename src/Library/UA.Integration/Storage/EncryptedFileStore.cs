using System.Security.Cryptography;
using Microsoft.Extensions.Options;
using UA.Facade.Interface.Integration;
using UA.Framework.Options;

namespace UA.Integration.Storage;

/// <summary>
/// Files on disk, each encrypted with AES-256-GCM (NFR-SEC-04). A file is: format version (1 byte), nonce, tag, content.
/// A changed file does not decrypt. The storage key is bound to its file, so two files cannot be exchanged either.
/// </summary>
internal sealed class EncryptedFileStore : IFileStore
{
    private const byte FormatVersion = 1;
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private const int HeaderSize = 1 + NonceSize + TagSize;

    private readonly string _folder;
    private readonly byte[] _key;

    public EncryptedFileStore(IOptions<FileStoreOptions> options)
    {
        _folder = Path.GetFullPath(options.Value.Folder);
        _key = Convert.FromBase64String(options.Value.Key!);
    }

    public async Task<string> SaveAsync(byte[] content, CancellationToken cancellationToken = default)
    {
        var name = Guid.NewGuid().ToString("N");
        var storageKey = $"{name[..2]}/{name}"; // 256 folders, so that none gets too full

        var file = new byte[HeaderSize + content.Length];
        file[0] = FormatVersion;
        RandomNumberGenerator.Fill(file.AsSpan(1, NonceSize));
        using (var aes = new AesGcm(_key, TagSize))
            aes.Encrypt(file.AsSpan(1, NonceSize), content, file.AsSpan(HeaderSize), file.AsSpan(1 + NonceSize, TagSize), AssociatedData(storageKey));

        var path = PathOf(storageKey);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await File.WriteAllBytesAsync(path, file, cancellationToken);
        return storageKey;
    }

    public async Task<byte[]> ReadAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        var file = await File.ReadAllBytesAsync(PathOf(storageKey), cancellationToken);
        if (file.Length < HeaderSize || file[0] != FormatVersion)
            throw new InvalidDataException($"The stored file {storageKey} is damaged.");

        var content = new byte[file.Length - HeaderSize];
        using var aes = new AesGcm(_key, TagSize);
        aes.Decrypt(file.AsSpan(1, NonceSize), file.AsSpan(HeaderSize), file.AsSpan(1 + NonceSize, TagSize), content, AssociatedData(storageKey));
        return content;
    }

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        File.Delete(PathOf(storageKey));
        return Task.CompletedTask;
    }

    private string PathOf(string storageKey) => Path.Combine(_folder, storageKey);

    private static byte[] AssociatedData(string storageKey) => System.Text.Encoding.UTF8.GetBytes(storageKey);
}
