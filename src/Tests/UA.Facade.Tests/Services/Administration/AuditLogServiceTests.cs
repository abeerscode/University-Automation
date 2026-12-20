using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Facade.DTO.Administration;
using UA.Facade.Implementation.Administration;
using UA.Facade.Interface.Administration;
using UA.Facade.Tests.Fakes;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Tests.Services.Administration;

public class AuditLogServiceTests
{
    private readonly FixedClock _clock = new();
    private readonly IAccessService _access = Substitute.For<IAccessService>();
    private readonly List<AuditEntry> _entries = [];
    private readonly AuditLogService _service;

    public AuditLogServiceTests() => _service = new AuditLogService(
        _entries.AsRepository(), new List<UserAccount> { new() { Id = 4, UserName = "registrar" } }.AsRepository(),
        new List<Role> { new() { Id = 13, Name = "Registrar" } }.AsRepository(), new List<Permission>().AsRepository(),
        new List<Department>().AsRepository(), _access, _clock);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private static readonly AuditSearchRequest Everything = new(null, null, null, null, null, null, 1);

    private AuditEntry Add(int id, DateTimeOffset time)
    {
        var entry = new AuditEntry { Id = id, OccurredAt = time, ModuleCode = "SEC", EntityName = "sec.UserRole", EntityKey = "3" };
        _entries.Add(entry);
        return entry;
    }

    [Fact]
    public async Task FRSEC07_Days_of_the_filter_count_in_full_Dhaka_time()
    {
        var midnight = new DateTimeOffset(2027, 1, 10, 0, 0, 0, TimeSpan.FromHours(6));
        Add(1, midnight.AddSeconds(-1));
        Add(2, midnight);
        Add(3, midnight.AddDays(1).AddSeconds(-1));
        Add(4, midnight.AddDays(1));

        var day = new DateOnly(2027, 1, 10);
        var result = await _service.SearchAsync(Everything with { From = day, To = day }, Token);

        Assert.Equal([3, 2], result.Items.Select(e => e.Id)); // the newest first
        Assert.Equal("System", result.Items[0].Who);
    }

    [Fact]
    public async Task FRSEC07_Entry_shows_acting_for_and_the_names_behind_the_IDs()
    {
        var entry = Add(1, _clock.Now);
        entry.UserAccount = new UserAccount { UserName = "deputy", DisplayName = "Deputy" };
        entry.ActingAppointment = new ActingAppointment { Role = new Role { Name = "Registrar" } };
        entry.Changes.Add(new AuditEntryChange { FieldName = "RoleId", NewValue = "13" });
        entry.Changes.Add(new AuditEntryChange { FieldName = "UserAccountId", NewValue = "99" });

        var details = await _service.GetAsync(1, Token);

        Assert.Equal(("Deputy (deputy)", "Registrar"), (details.Entry.Who, details.Entry.ActingFor));
        Assert.Equal(["Registrar (13)", "99"], details.Changes.Select(c => c.NewValue));
        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetAsync(2, Token));
    }

    [Fact]
    public async Task NFRSEC06_Reading_needs_the_audit_permission()
    {
        _access.RequireForAsync(Permissions.AuditView, null, Token).ThrowsAsync(new AccessDeniedException("no"));

        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.SearchAsync(Everything, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetAsync(1, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetEntityNamesAsync(Token));
    }
}
