using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Integration;
using UA.Framework.Options;
using UA.Framework.Time;
using UA.Integration;
using UA.Web.UI.Tests.Common;

namespace UA.Web.UI.Tests.DemoData;

/// <summary>
/// The site on a test database with the demo data, for pages that need many records to show anything. The database is filled once
/// and shared, so a test changes only what no other test reads. The time is the real one, as it was for the demo data.
/// </summary>
/// <remarks>The fixture of a test class. Each person signs in once, because the site sends only a few codes to one person.</remarks>
public sealed class DemoSite(UasSite site) : IAsyncLifetime
{
    /// <summary>For the test databases only. The real sample password comes from the settings of this computer.</summary>
    public static string Password { get; } = $"Trial-1-{Guid.NewGuid():N}";

    private static string? _database;
    private static string? _personalDataKey;
    private static FileStoreOptions? _files;

    private readonly Dictionary<string, Visitor> _signedIn = [];
    private WebApplicationFactory<Program>? _factory;

    /// <summary>The tests of this project run one after the other, so no two of them fill it at once.</summary>
    public static async Task<string> DatabaseAsync(UasSite site)
    {
        if (_database is null)
        {
            var database = await site.NewDatabaseAsync("DemoData");
            await using var filler = new DemoDataFiller(database, Password, TestContext.Current.CancellationToken);
            await filler.FillAsync();
            (_database, _personalDataKey, _files) = (database, filler.PersonalDataKey, filler.Files);
        }
        return _database;
    }

    public async ValueTask InitializeAsync()
    {
        var database = await DatabaseAsync(site);
        _factory = site.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.Replace(ServiceDescriptor.Singleton<IClock>(new DhakaClock()));
            services.PostConfigureAll<CookieAuthenticationOptions>(cookie => cookie.TimeProvider = TimeProvider.System);
            services.PostConfigure<PersonalDataOptions>(data => data.Key = _personalDataKey);
            services.PostConfigure<FileStoreOptions>(files => (files.Folder, files.Key) = (_files!.Folder, _files.Key));
            AddTestGateway(services);
        }));

        // The site reads this variable while it starts, and prefers it to every other setting.
        var before = Environment.GetEnvironmentVariable(UasSite.DatabaseVariable);
        Environment.SetEnvironmentVariable(UasSite.DatabaseVariable, database);
        try
        {
            _ = _factory.Services;
        }
        finally
        {
            Environment.SetEnvironmentVariable(UasSite.DatabaseVariable, before);
        }
    }

    /// <summary>The site of the tests starts as a live one, without a payment gateway. Here students pay online.</summary>
    private static void AddTestGateway(IServiceCollection services)
    {
        var development = new ServiceCollection();
        development.AddUniversityAutomationIntegration(useFakeAdapters: true);
        services.RemoveAll<IPaymentGateway>();
        foreach (var service in development.Where(s => s.ServiceType.Namespace == typeof(IPaymentGateway).Namespace && s.ServiceType.Name.Contains("Gateway", StringComparison.Ordinal)
            || s.ServiceType.Name == "FakePaymentGateway").ToList())
            services.Add(service);
    }

    public ValueTask DisposeAsync() => _factory?.DisposeAsync() ?? ValueTask.CompletedTask;

    /// <summary>One of the demo accounts, signed in, with the code when the role asks for one.</summary>
    public async Task<Visitor> SignInAsync(string userName)
    {
        if (_signedIn.TryGetValue(userName, out var known))
            return known;

        var client = _factory!.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri(UasSite.Address), AllowAutoRedirect = false });
        client.DefaultRequestHeaders.Add(UasSite.AddressHeader, site.NewAddress());
        var visitor = new Visitor(client);
        var address = $"{userName}@example.com";
        var before = site.Outbox.CodesTo(address);
        var target = Visitor.RedirectOf(await visitor.TypePasswordAsync(userName, Password));
        if (target == "/Account/Code")
        {
            // The database keeps the time of a message in whole seconds, so it can be due up to a second later,
            // and messages of the sample data can go out before it.
            for (var attempt = 0; attempt < 20 && site.Outbox.CodesTo(address) == before; attempt++)
            {
                if (attempt > 0)
                    await Task.Delay(TimeSpan.FromMilliseconds(200), TestContext.Current.CancellationToken);
                await SendMessagesAsync();
            }
            target = Visitor.RedirectOf(await visitor.SubmitAsync("/Account/Code", ("Code", site.Outbox.LastCodeTo(address))));
        }
        Assert.Equal("/Dashboard", target);
        return _signedIn[userName] = visitor;
    }

    private async Task SendMessagesAsync()
    {
        await using var scope = _factory!.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<INotificationDispatchService>().DispatchDueAsync(TestContext.Current.CancellationToken);
    }
}
