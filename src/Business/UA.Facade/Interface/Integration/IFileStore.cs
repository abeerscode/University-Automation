namespace UA.Facade.Interface.Integration;

/// <summary>Keeps files encrypted, outside the public folders of the site (SR-20, NFR-SEC-04).</summary>
public interface IFileStore
{
    /// <returns>The key to read the file again. It says nothing about the file.</returns>
    Task<string> SaveAsync(byte[] content, CancellationToken cancellationToken = default);

    Task<byte[]> ReadAsync(string storageKey, CancellationToken cancellationToken = default);

    Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default);
}
