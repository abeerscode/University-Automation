using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Data;
using UA.DataAccess.Tests.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Framework.Constants;
using UA.Framework.Security;

namespace UA.DataAccess.Tests.Administration;

/// <summary>
/// SEC1c: who may order which appointment. The seed rows and the rules that the database itself enforces. Every test works
/// in a transaction that is rolled back.
/// </summary>
[Collection("Audit log")]
public sealed class Sec1cTests(SqlServerFixture fixture) : IAsyncLifetime
{
    private readonly FixedClock _clock = new();
    private UniversityAutomationDbContext _context = null!;
    private UserAccount _first = null!;
    private UserAccount _second = null!;
    private ApprovalRecord _decision = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _context = fixture.CreateContext(_clock, new FakeUser());
        await _context.Database.BeginTransactionAsync(Token);
        _first = NewUser();
        _second = NewUser();
        _decision = new ApprovalRecord
        {
            ReferenceNo = "SYN-AUTH-2027-0001", ApprovingBodyId = await BodyIdAsync(ApprovingBodyCodes.Syndicate),
            ApprovalTypeId = await _context.ApprovalTypes.Where(t => t.Code == ApprovalTypeCodes.AppointingAuthority).Select(t => t.Id).SingleAsync(Token),
            DecisionDate = _clock.Today, Subject = "Who may order appointments", Scope = ApprovalScope.University
        };
        _context.AddRange(_first, _second, _decision);
        await _context.SaveChangesAsync(Token);
        _context.ChangeTracker.Clear();
    }

    public ValueTask DisposeAsync() => _context.DisposeAsync();

    [Fact]
    public async Task Q19_Q23_The_first_list_is_in_force_as_the_product_owner_answered()
    {
        var entries = await _context.AppointingAuthorities.AsNoTracking()
            .Select(a => new { a.AppointmentKind, Role = a.Role.Code, Body = a.ApprovingBody.Code, a.Status, a.InForceFrom, a.EndedAt }).ToListAsync(Token);

        string[] Bodies(AppointmentKind kind, string role) =>
            [.. entries.Where(e => e.AppointmentKind == kind && e.Role == role).Select(e => e.Body).Order()];
        foreach (var kind in Enum.GetValues<AppointmentKind>())
        {
            Assert.Equal(["SYN"], Bodies(kind, Roles.Registrar));
            Assert.Equal(["SYN"], Bodies(kind, Roles.ControllerOfExaminations));
            Assert.Equal(["REG", "SYN"], Bodies(kind, Roles.Accountant));
            Assert.Equal(["REG", "SYN"], Bodies(kind, Roles.DepartmentChairman));
        }

        Assert.Empty(Bodies(AppointmentKind.Acting, Roles.SystemAdministrator));
        Assert.Equal(["REG", "SYN"], Bodies(AppointmentKind.Permanent, Roles.SystemAdministrator));
        Assert.Equal(14, entries.Count);
        Assert.All(entries, e => Assert.True(e is { Status: AppointingAuthorityStatus.InForce, InForceFrom: not null, EndedAt: null }));
    }

    [Fact]
    public async Task BR43_Seed_names_the_office_behind_each_body()
    {
        var offices = await _context.ApprovingBodies.Where(b => b.OfficeRoleId != null)
            .OrderBy(b => b.Code).Select(b => b.Code + " " + b.OfficeRole!.Code).ToListAsync(Token);

        Assert.Equal(["ACC Accountant", "CHR DepartmentChairman", "COE ControllerOfExaminations", "REG Registrar"], offices);
    }

    [Fact]
    public async Task Q21_Seed_lets_only_the_administrator_change_the_list() =>
        Assert.Equal([Roles.SystemAdministrator], await _context.RolePermissions
            .Where(p => p.Permission.Code == Permissions.AppointingAuthorityManage && p.IsAllowed).Select(p => p.Role.Code).ToListAsync(Token));

    [Fact]
    public async Task An_entry_with_its_change_round_trips_and_both_are_audited()
    {
        var entry = await SaveProposedAsync();

        var saved = await _context.AppointingAuthorities.AsNoTracking().Include(a => a.Changes).SingleAsync(a => a.Id == entry.Id, Token);
        var change = Assert.Single(saved.Changes);
        Assert.Equal((AppointingAuthorityStatus.Proposed, null, null), (saved.Status, saved.InForceFrom, saved.EndedAt));
        Assert.Equal((AuthorityChangeType.Add, AuthorityChangeStatus.Pending, _first.Id, _clock.Now),
            (change.ChangeType, change.Status, change.RequestedById, change.RequestedAt));
        Assert.True(saved.Id >= 100_000);

        Assert.True(await IsAuditedAsync("sec.AppointingAuthority", saved.Id));
        Assert.True(await IsAuditedAsync("sec.AppointingAuthorityChange", change.Id));
    }

    [Fact]
    public async Task One_live_entry_per_body_role_and_kind_and_a_new_one_after_it_ended()
    {
        var entry = await SaveProposedAsync();
        await AssertRefusedAsync("UX_AppointingAuthority_AppointmentKind_RoleId_ApprovingBodyId", await NewEntryAsync());

        await ChangeAsync(entry, e => (e.Status, e.InForceFrom) = (AppointingAuthorityStatus.InForce, _clock.Now));
        await AssertRefusedAsync("UX_AppointingAuthority_AppointmentKind_RoleId_ApprovingBodyId", await NewEntryAsync());

        await ChangeAsync(entry, e => (e.Status, e.EndedAt) = (AppointingAuthorityStatus.Ended, _clock.Now));
        await SaveAsync(await NewEntryAsync());
    }

    [Theory]
    [InlineData(AppointingAuthorityStatus.Proposed, true, false)]
    [InlineData(AppointingAuthorityStatus.NotAdopted, true, false)]
    [InlineData(AppointingAuthorityStatus.InForce, false, false)]
    [InlineData(AppointingAuthorityStatus.InForce, true, true)]
    [InlineData(AppointingAuthorityStatus.Ended, true, false)]
    [InlineData(AppointingAuthorityStatus.Ended, false, true)]
    public async Task The_dates_of_an_entry_agree_with_its_status(AppointingAuthorityStatus status, bool hasStart, bool hasEnd)
    {
        var entry = await NewEntryAsync();
        (entry.Status, entry.InForceFrom, entry.EndedAt) = (status, hasStart ? _clock.Now : null, hasEnd ? _clock.Now : null);

        await AssertRefusedAsync("CK_AppointingAuthority_Dates", entry);
    }

    [Fact]
    public async Task An_entry_does_not_end_before_it_starts()
    {
        var entry = await NewEntryAsync();
        (entry.Status, entry.InForceFrom, entry.EndedAt) = (AppointingAuthorityStatus.Ended, _clock.Now, _clock.Now.AddDays(-1));

        await AssertRefusedAsync("CK_AppointingAuthority_Dates", entry);
    }

    [Fact]
    public async Task An_entry_is_added_once_waits_for_one_change_and_ends_once()
    {
        var entry = await SaveProposedAsync();
        await AssertRefusedAsync("UX_AppointingAuthorityChange_AppointingAuthorityId_Add",
            NewChange(entry.Id, AuthorityChangeType.Add, AuthorityChangeStatus.Confirmed, _second.Id));
        await AssertRefusedAsync("UX_AppointingAuthorityChange_AppointingAuthorityId_Pending", NewChange(entry.Id, AuthorityChangeType.End));

        await SaveAsync(NewChange(entry.Id, AuthorityChangeType.End, AuthorityChangeStatus.Withdrawn, _first.Id));
        await SaveAsync(NewChange(entry.Id, AuthorityChangeType.End, AuthorityChangeStatus.Confirmed, _second.Id));
        await AssertRefusedAsync("UX_AppointingAuthorityChange_AppointingAuthorityId_End",
            NewChange(entry.Id, AuthorityChangeType.End, AuthorityChangeStatus.Confirmed, _second.Id));
    }

    [Theory]
    [InlineData(AuthorityChangeStatus.Confirmed, true, null, false)]
    [InlineData(AuthorityChangeStatus.Rejected, true, "Not in the decision", false)]
    [InlineData(AuthorityChangeStatus.Withdrawn, false, null, false)]
    [InlineData(AuthorityChangeStatus.Confirmed, false, null, true)]
    [InlineData(AuthorityChangeStatus.Rejected, false, "Not in the decision", true)]
    [InlineData(AuthorityChangeStatus.Withdrawn, true, null, true)]
    public async Task BR43_Another_person_confirms_or_rejects_and_only_the_requester_withdraws(
        AuthorityChangeStatus status, bool isRequester, string? note, bool isAllowed)
    {
        var entry = await NewEntryAsync();
        await SaveAsync(entry);
        var change = NewChange(entry.Id, AuthorityChangeType.End, status, isRequester ? _first.Id : _second.Id);
        change.DecisionNote = note;

        if (isAllowed)
            await SaveAsync(change);
        else
            await AssertRefusedAsync("CK_AppointingAuthorityChange_NotOwnConfirmation", change);
    }

    [Fact]
    public async Task A_decision_has_its_person_and_time_and_a_rejection_its_reason()
    {
        var entry = await NewEntryAsync();
        await SaveAsync(entry);

        var undecided = NewChange(entry.Id, AuthorityChangeType.End, AuthorityChangeStatus.Confirmed, _second.Id);
        undecided.DecidedAt = null;
        await AssertRefusedAsync("CK_AppointingAuthorityChange_Decision", undecided);
        var tooEarly = NewChange(entry.Id, AuthorityChangeType.End, AuthorityChangeStatus.Confirmed, _second.Id);
        tooEarly.DecidedAt = _clock.Now.AddMinutes(-1);
        await AssertRefusedAsync("CK_AppointingAuthorityChange_Decision", tooEarly);
        await AssertRefusedAsync("CK_AppointingAuthorityChange_RejectNote",
            NewChange(entry.Id, AuthorityChangeType.End, AuthorityChangeStatus.Rejected, _second.Id));
        var early = NewChange(entry.Id, AuthorityChangeType.End);
        early.DecisionNote = "Not decided yet";
        await AssertRefusedAsync("CK_AppointingAuthorityChange_RejectNote", early);
    }

    [Fact]
    public async Task BR42_An_entry_and_a_change_are_never_deleted()
    {
        var entry = await SaveProposedAsync();
        object[] rows =
        [
            await _context.AppointingAuthorityChanges.AsNoTracking().SingleAsync(c => c.AppointingAuthorityId == entry.Id, Token),
            await _context.AppointingAuthorities.AsNoTracking().SingleAsync(a => a.Id == entry.Id, Token)
        ];
        foreach (var row in rows)
        {
            _context.ChangeTracker.Clear();
            _context.Remove(row);
            await Assert.ThrowsAsync<InvalidOperationException>(() => _context.SaveChangesAsync(Token));
        }
    }

    private static UserAccount NewUser()
    {
        var name = Guid.NewGuid().ToString("N");
        return new UserAccount { UserName = name, DisplayName = name, Status = UserAccountStatus.Active, SecurityStamp = Guid.NewGuid() };
    }

    /// <summary>The Academic Council for the acting Accountant: no seed row.</summary>
    private async Task<AppointingAuthority> NewEntryAsync() => new()
    {
        AppointmentKind = AppointmentKind.Acting, ApprovingBodyId = await BodyIdAsync(ApprovingBodyCodes.AcademicCouncil),
        RoleId = await _context.Roles.Where(r => r.Code == Roles.Accountant).Select(r => r.Id).SingleAsync(Token)
    };

    private async Task<AppointingAuthority> SaveProposedAsync()
    {
        var entry = await NewEntryAsync();
        entry.Changes.Add(NewChange(0, AuthorityChangeType.Add));
        await SaveAsync(entry);
        return entry;
    }

    private AppointingAuthorityChange NewChange(
        int entryId, AuthorityChangeType type, AuthorityChangeStatus status = AuthorityChangeStatus.Pending, int? decidedBy = null) => new()
    {
        AppointingAuthorityId = entryId, ChangeType = type, ApprovalRecordId = _decision.Id, Reason = "Decision of the Syndicate",
        RequestedById = _first.Id, RequestedAt = _clock.Now, Status = status, DecidedById = decidedBy,
        DecidedAt = decidedBy is null ? null : _clock.Now
    };

    private Task<int> BodyIdAsync(string code) => _context.ApprovingBodies.Where(b => b.Code == code).Select(b => b.Id).SingleAsync(Token);

    private Task<bool> IsAuditedAsync(string table, int id)
    {
        var key = id.ToString(CultureInfo.InvariantCulture);
        return _context.AuditEntries.AnyAsync(e => e.EntityName == table && e.EntityKey == key && e.Action == AuditAction.Created, Token);
    }

    private async Task ChangeAsync(AppointingAuthority entry, Action<AppointingAuthority> change)
    {
        change(await _context.AppointingAuthorities.SingleAsync(a => a.Id == entry.Id, Token));
        await _context.SaveChangesAsync(Token);
        _context.ChangeTracker.Clear();
    }

    private async Task SaveAsync(object entity)
    {
        _context.Add(entity);
        await _context.SaveChangesAsync(Token);
        _context.ChangeTracker.Clear();
    }

    /// <summary>The database refuses the row and names the constraint. The transaction stays usable.</summary>
    private async Task AssertRefusedAsync(string constraint, object entity)
    {
        _context.Add(entity);
        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => _context.SaveChangesAsync(Token));
        Assert.Contains(constraint, exception.InnerException!.Message, StringComparison.Ordinal);
        _context.ChangeTracker.Clear();
    }
}
