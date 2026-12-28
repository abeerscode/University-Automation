using System.Net;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Testcontainers.MsSql;
using UA.Facade;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Integration;
using UA.Framework.Options;
using UA.Framework.Security;
using UA.Framework.Time;
using UA.Integration;
using Xunit.Sdk;
using Xunit.v3;

[assembly: AssemblyFixture(typeof(UA.Web.UI.Tests.Common.UasSite))]

// All tests share one site, its database and its time, so they run one after the other.
[assembly: Parallelization(Mode = ParallelMode.None)]

namespace UA.Web.UI.Tests.Common;

/// <summary>
/// The real site on a SQL Server container of its own (ADR-0011). Only the time, the message provider and the network
/// address of a visitor are replaced, and the background jobs are off: a test sends the waiting messages itself.
/// </summary>
public sealed class UasSite : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string Address = "https://localhost";

    internal const string DatabaseVariable = "UNIVERSITYAUTOMATION_DB";
    internal const string AddressHeader = "X-Test-Address";
    private const string AdministratorName = "first.administrator";
    private const string AdministratorEmail = "administrator@example.com";
    private const string Password = "Correct-Horse-27";

    private readonly MsSqlContainer _container = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();
    private int _visitors;
    private int _people;

    public TestTime Time { get; } = new();

    public Outbox Outbox { get; } = new();

    /// <summary>The database that the developer's computer named before the tests put their own in its place; null on a build server.</summary>
    public string? DevelopmentDatabase { get; private set; }

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync(TestContext.Current.CancellationToken);
        var connectionString = new SqlConnectionStringBuilder(_container.GetConnectionString())
        {
            InitialCatalog = "UniversityAutomationDb"
        }.ConnectionString;

        // The site prefers this variable to every other setting. On a developer's computer it names the development database.
        DevelopmentDatabase = Environment.GetEnvironmentVariable(DatabaseVariable);
        Environment.SetEnvironmentVariable(DatabaseVariable, connectionString);
        await MigrateAsync(connectionString);
    }

    /// <summary>Another database in the container of the tests, as empty as a new installation: only the first administrator.</summary>
    public async Task<string> NewDatabaseAsync(string name)
    {
        var connectionString = new SqlConnectionStringBuilder(_container.GetConnectionString()) { InitialCatalog = name }.ConnectionString;
        await MigrateAsync(connectionString);

        var services = new ServiceCollection();
        services.AddUniversityAutomationBusiness(connectionString);
        services.AddUniversityAutomationIntegration(useFakeAdapters: true);
        services.AddScoped<ICurrentUser, Nobody>();
        services.Configure<FirstAdministratorOptions>(first =>
        {
            first.UserName = AdministratorName;
            first.Password = Password;
            first.Email = AdministratorEmail;
        });
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        Assert.True(await scope.ServiceProvider.GetRequiredService<IFirstAdministratorService>().EnsureExistsAsync(TestContext.Current.CancellationToken));
        return connectionString;
    }

    /// <summary>This project does not reference UA.DataAccess, so it finds the context among the registrations of the Facade.</summary>
    internal static Type ContextTypeOf(IServiceCollection services) =>
        services.Single(service => service.ServiceType.IsSubclassOf(typeof(DbContext))).ServiceType;

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _container.DisposeAsync();
    }

    /// <param name="address">The network address; without one the visitor gets an address nobody else has.</param>
    /// <param name="scheme">"http" for a visitor who did not type https.</param>
    public Visitor NewVisitor(string? address = null, string scheme = "https")
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri($"{scheme}://localhost"),
            AllowAutoRedirect = false
        });
        client.DefaultRequestHeaders.Add(AddressHeader, address ?? NewAddress());
        return new Visitor(client);
    }

    public string NewAddress() => $"10.0.{++_visitors / 250}.{(_visitors % 250) + 1}";

    /// <summary>Does the work of the background job that sends the queued messages.</summary>
    public async Task SendMessagesAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<INotificationDispatchService>().DispatchDueAsync(TestContext.Current.CancellationToken);
    }

    /// <summary>The System Administrator, who has given the password but not yet the code.</summary>
    public async Task<(Visitor Visitor, string Code)> AdministratorAtSecondStepAsync()
    {
        var visitor = NewVisitor();
        Assert.Equal("/Account/Code", Visitor.RedirectOf(await visitor.TypePasswordAsync(AdministratorName, Password)));
        await SendMessagesAsync();
        return (visitor, Outbox.LastCodeTo(AdministratorEmail));
    }

    public async Task<Visitor> SignedInAdministratorAsync()
    {
        var (visitor, code) = await AdministratorAtSecondStepAsync();
        Assert.Equal("/Dashboard", Visitor.RedirectOf(await visitor.SubmitAsync("/Account/Code", ("Code", code))));
        return visitor;
    }

    /// <summary>Signs in a person whose role asks for a code by email.</summary>
    public async Task<Visitor> SignedInWithCodeAsync(Person person)
    {
        var visitor = NewVisitor();
        Assert.Equal("/Account/Code", Visitor.RedirectOf(await visitor.TypePasswordAsync(person.UserName, person.Password)));
        await SendMessagesAsync();
        Assert.Equal("/Dashboard", Visitor.RedirectOf(await visitor.SubmitAsync("/Account/Code", ("Code", Outbox.LastCodeTo(person.Email)))));
        return visitor;
    }

    /// <summary>Makes an account through the pages: the System Administrator creates it, the person sets the password.</summary>
    /// <param name="role">A role that is not tied to a department and needs no code or order; null for none.</param>
    public async Task<Person> NewPersonAsync(string? role = null)
    {
        var userName = $"person.{++_people}";
        var email = $"{userName}@example.com";
        var administrator = await SignedInAdministratorAsync();
        var created = Visitor.RedirectOf(await administrator.SubmitAsync("/Administration/Users/Create",
            ("UserName", userName), ("DisplayName", $"Person {_people}"), ("Email", email), ("Role.RoleCode", role ?? "")));
        Assert.StartsWith("/Administration/Users/Details/", created, StringComparison.Ordinal);

        await SendMessagesAsync();
        var person = new Person(int.Parse(created!.Split('/')[^1], System.Globalization.CultureInfo.InvariantCulture), userName, email, Password);
        Assert.Equal("/Account/PasswordChanged", Visitor.RedirectOf(await SetPasswordAsync(Outbox.LastLinkTo(email), Password)));
        return person;
    }

    public Task<HttpResponseMessage> SetPasswordAsync(string link, string password) =>
        NewVisitor().SubmitAsync(link, ("NewPassword", password), ("ConfirmPassword", password));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Not "Development": the site then behaves as on the server, for example with secure cookies everywhere.
        builder.UseEnvironment("Testing");
        builder.UseSetting("https_port", "443"); // a real server knows its own port; the test server has none
        builder.ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Site:BaseUrl"] = Address,
            ["FileStore:Folder"] = Path.Combine(Path.GetTempPath(), "uas-web-tests"),
            ["FileStore:Key"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
            ["PersonalData:Key"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
            ["FirstAdministrator:UserName"] = AdministratorName,
            ["FirstAdministrator:Password"] = Password,
            ["FirstAdministrator:Email"] = AdministratorEmail
        }));
        builder.ConfigureTestServices(services =>
        {
            foreach (var job in services.Where(service => service.ServiceType == typeof(IHostedService)
                         && service.ImplementationType?.Assembly == typeof(Integration.DependencyInjection).Assembly).ToList())
                services.Remove(job);

            services.Replace(ServiceDescriptor.Singleton<IClock>(new DhakaClock(Time)));
            services.PostConfigureAll<CookieAuthenticationOptions>(cookie => cookie.TimeProvider = Time);
            services.Replace(ServiceDescriptor.Singleton<IEmailSender>(Outbox));
            services.Replace(ServiceDescriptor.Singleton<ISmsSender>(Outbox));
            services.AddSingleton<IStartupFilter, AddressFromHeader>();
        });
    }

    /// <summary>
    /// Uses the registrations of the Facade, because this project does not reference UA.DataAccess. It has to happen before
    /// the site starts, which looks for a System Administrator at once.
    /// </summary>
    private static async Task MigrateAsync(string connectionString)
    {
        var services = new ServiceCollection();
        services.AddUniversityAutomationBusiness(connectionString);
        services.AddScoped<ICurrentUser, Nobody>();
        var contextType = ContextTypeOf(services);

        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        var context = (DbContext)scope.ServiceProvider.GetRequiredService(contextType);
        await context.Database.MigrateAsync(TestContext.Current.CancellationToken);
    }

    private sealed class Nobody : ICurrentUser
    {
        public int? UserId => null;

        public IReadOnlyCollection<HeldRole> HeldRoles => [];
    }

    /// <summary>The test server has no network, so the address of a visitor comes in a header.</summary>
    private sealed class AddressFromHeader : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, following) =>
            {
                context.Connection.RemoteIpAddress = IPAddress.Parse(context.Request.Headers[AddressHeader].ToString());
                return following(context);
            });
            next(app);
        };
    }
}
