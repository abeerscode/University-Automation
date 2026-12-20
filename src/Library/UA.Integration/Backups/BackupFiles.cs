using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using UA.Facade.Interface.Integration;
using UA.Framework.Options;

namespace UA.Integration.Backups;

internal static class BackupFilesSetup
{
    public static IServiceCollection AddBackupFiles(this IServiceCollection services)
    {
        services.AddOptions<BackupOptions>().BindConfiguration(BackupOptions.SectionName)
            .Validate(backup => !backup.IsSetUp || backup.Certificate.Length > 0,
                "Set Backup__Certificate to the name of the certificate in the master database that encrypts the backups. See docs/operations/backup-and-restore.md.")
            .Validate(backup => backup.DailyHour is >= 0 and <= 23, "Set Backup__DailyHour to an hour from 0 to 23.")
            .ValidateOnStart();
        return services.AddSingleton<IBackupFiles, BackupFiles>();
    }
}

internal sealed class BackupFiles(IOptions<BackupOptions> options) : IBackupFiles
{
    private readonly BackupOptions _options = options.Value;

    private string SiteFolder => _options.SiteFolder.Length > 0 ? _options.SiteFolder : _options.Folder;

    public string ServerPath(string fileName)
    {
        // The server may run on another system than the site, so its own separator is kept.
        var separator = _options.Folder.Contains('\\', StringComparison.Ordinal) ? '\\' : '/';
        return _options.Folder.TrimEnd('/', '\\') + separator + Safe(fileName);
    }

    public bool CanSeeFolder() => Directory.Exists(SiteFolder);

    public long? FindSize(string fileName)
    {
        var file = new FileInfo(Path.Combine(SiteFolder, Safe(fileName)));
        return file.Exists ? file.Length : null;
    }

    public async Task CopyOffsiteAsync(string fileName, CancellationToken cancellationToken = default)
    {
        RequireOffsiteFolder();
        var target = Path.Combine(_options.OffsiteFolder, Safe(fileName));
        var partial = target + ".partial";
        await using (var source = File.OpenRead(Path.Combine(SiteFolder, Safe(fileName))))
        await using (var copy = File.Create(partial))
        {
            await source.CopyToAsync(copy, cancellationToken);
            await copy.FlushAsync(cancellationToken);
        }

        File.Move(partial, target, overwrite: true);
    }

    public void Remove(string fileName)
    {
        Safe(fileName);
        if (_options.OffsiteFolder.Length > 0)
        {
            // While the share is away the file stays at both places, so that its copy is not forgotten.
            RequireOffsiteFolder();
            File.Delete(Path.Combine(_options.OffsiteFolder, fileName));
        }

        var file = Path.Combine(SiteFolder, Safe(fileName));
        if (File.Exists(file))
            File.Delete(file);
    }

    /// <summary>A share that is not mounted must not turn into a new local folder, so the folder is never created here.</summary>
    private void RequireOffsiteFolder()
    {
        if (!Directory.Exists(_options.OffsiteFolder))
            throw new DirectoryNotFoundException($"The off-site folder {_options.OffsiteFolder} is not there. Check that it is connected.");
    }

    private static string Safe(string fileName) =>
        fileName.Length > 0 && fileName == Path.GetFileName(fileName) && !fileName.Contains('\\', StringComparison.Ordinal)
            ? fileName
            : throw new ArgumentException("A backup file has a plain name without a folder.", nameof(fileName));
}
