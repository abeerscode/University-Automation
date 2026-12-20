using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using UA.Facade.Interface.Integration;
using UA.Framework.Options;
using UA.Integration;

namespace UA.Facade.Tests.Integration;

public sealed class BackupFilesTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("uas-backups-").FullName;
    private readonly string _offsite;

    public BackupFilesTests()
    {
        _offsite = Path.Combine(_root, "offsite");
        File.WriteAllText(Path.Combine(_root, "a.bak"), "backup");
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static ServiceProvider Services(params (string Key, string Value)[] settings) => new ServiceCollection()
        .AddSingleton<IConfiguration>(new ConfigurationBuilder()
            .AddInMemoryCollection(settings.Select(s => KeyValuePair.Create("Backup:" + s.Key, (string?)s.Value))).Build())
        .AddUniversityAutomationIntegration(useFakeAdapters: true).BuildServiceProvider();

    private IBackupFiles Files(string folder = "/srv/backup/") =>
        Services(("Folder", folder), ("SiteFolder", _root), ("OffsiteFolder", _offsite), ("Certificate", "c")).GetRequiredService<IBackupFiles>();

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public async Task NFRAVL03_A_file_is_copied_whole_and_removed_at_both_places()
    {
        // The share is away: its folder must not appear as a local one.
        await Assert.ThrowsAsync<DirectoryNotFoundException>(() => Files().CopyOffsiteAsync("a.bak", Token));
        Assert.False(Directory.Exists(_offsite));

        Directory.CreateDirectory(_offsite);
        await Files().CopyOffsiteAsync("a.bak", Token);
        Assert.Equal("backup", await File.ReadAllTextAsync(Path.Combine(_offsite, "a.bak"), Token));
        Assert.Single(Directory.GetFiles(_offsite));
        Assert.Equal(6, Files().FindSize("a.bak"));

        // While the share is away, neither copy is forgotten.
        Directory.Move(_offsite, _offsite + "-away");
        Assert.Throws<DirectoryNotFoundException>(() => Files().Remove("a.bak"));
        Assert.Equal(6, Files().FindSize("a.bak"));
        Directory.Move(_offsite + "-away", _offsite);

        Files().Remove("a.bak");
        Files().Remove("a.bak");
        Assert.Empty(Directory.GetFiles(_offsite));
        Assert.Null(Files().FindSize("a.bak"));
    }

    [Theory]
    [InlineData("../a.bak")]
    [InlineData("sub/a.bak")]
    [InlineData("..\\a.bak")]
    [InlineData("")]
    public void A_name_never_leads_out_of_the_folder(string name)
    {
        Assert.Throws<ArgumentException>(() => Files().Remove(name));
        Assert.Throws<ArgumentException>(() => Files().ServerPath(name));
    }

    [Fact]
    public void The_path_for_the_server_keeps_its_own_separator()
    {
        Assert.Equal("/srv/backup/a.bak", Files().ServerPath("a.bak"));
        Assert.Equal("D:\\Backup\\a.bak", Files("D:\\Backup").ServerPath("a.bak"));
    }

    [Fact]
    public void NFRSEC04_A_folder_without_a_certificate_is_refused()
    {
        Assert.Throws<OptionsValidationException>(() => Services(("Folder", "/backup")).GetRequiredService<IOptions<BackupOptions>>().Value);
        Assert.False(Services().GetRequiredService<IOptions<BackupOptions>>().Value.IsSetUp);
    }
}
