using System.Globalization;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Data;
using UA.DataAccess.Data.Interceptors;
using UA.DataAccess.Implementation.Common;
using UA.DataAccess.Tests.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Framework.Constants;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.DataAccess.Tests.Administration;

/// <summary>
/// FR-SEC-07, SR-13: every change of an audited table leaves an entry, in the same transaction. That the log refuses
/// updates and deletes is tested in <see cref="Sec1ConstraintTests"/>; its statements touch the whole log, so the two
/// classes share a collection and never run at the same time.
/// </summary>
[Collection("Audit log")]
public class AuditLogTests(SqlServerFixture fixture)
{
    private readonly AuditContext _auditContext = new() { SourceAddress = "203.0.113.9" };
    private readonly FakeUser _user = new();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private UniversityAutomationDbContext CreateContext() => fixture.CreateContext(new FixedClock(), _user, _auditContext);

    private static UserAccount NewAccount() => new()
    {
        UserName = Guid.NewGuid().ToString("N"), DisplayName = "রহিম", Email = "rahim@example.test", PasswordHash = "secret-hash",
        Status = UserAccountStatus.Active, SecurityStamp = Guid.NewGuid()
    };

    private static Task<List<AuditEntry>> EntriesAsync(DbContext context, string table, int id)
    {
        var key = Text(id);
        return context.Set<AuditEntry>().AsNoTracking().Include(e => e.Changes)
            .Where(e => e.EntityName == table && e.EntityKey == key).OrderBy(e => e.Id).ToListAsync(Token);
    }

    private static string Text(int id) => id.ToString(CultureInfo.InvariantCulture);

    private static (string?, string?) Change(AuditEntry entry, string field)
    {
        var change = entry.Changes.Single(c => c.FieldName == field);
        return (change.OldValue, change.NewValue);
    }

    [Fact]
    public async Task FRWEB07_A_notice_is_audited_without_its_text()
    {
        await using var context = CreateContext();
        var notice = new Notice();
        var version = new NoticeVersion { VersionNo = 1, Title = "ছুটি", Body = "A long text", Status = NoticeStatus.Draft };
        notice.Versions.Add(version);
        context.Add(notice);
        await context.SaveChangesAsync(Token);

        version.Status = NoticeStatus.Published;
        version.PublishedAt = new FixedClock().Now;
        await context.SaveChangesAsync(Token);

        var entries = await EntriesAsync(context, "sec.NoticeVersion", version.Id);
        Assert.Equal((null, AuditInterceptor.HiddenValue), Change(entries[0], nameof(NoticeVersion.Body)));
        Assert.Equal((null, "ছুটি"), Change(entries[0], nameof(NoticeVersion.Title)));
        Assert.Equal(("Draft", "Published"), Change(entries[1], nameof(NoticeVersion.Status)));
    }

    [Fact]
    public async Task FRSEC14_The_new_rows_of_an_import_are_not_logged_one_by_one()
    {
        await using var context = CreateContext();
        var existing = NewAccount();
        context.Add(existing);
        await context.SaveChangesAsync(Token);

        var imported = NewAccount();
        context.Add(imported);
        existing.Status = UserAccountStatus.Deactivated;
        _auditContext.SkipsNewRows = true;
        await context.SaveChangesAsync(Token);

        Assert.Empty(await EntriesAsync(context, "sec.UserAccount", imported.Id));
        Assert.Equal([AuditAction.Created, AuditAction.Updated], (await EntriesAsync(context, "sec.UserAccount", existing.Id)).Select(e => e.Action));
    }

    [Fact]
    public async Task FRSEC07_Create_and_change_log_who_what_when_old_and_new_value()
    {
        await using var context = CreateContext();
        var account = NewAccount();
        account.Roles.Add(new UserRole { RoleId = 13, StartDate = new DateOnly(2027, 1, 10) });
        context.Add(account);
        await context.SaveChangesAsync(Token);

        _user.UserId = account.Id;
        _auditContext.ModuleCode = ModuleCodes.Faculty;
        _auditContext.Summary = "Left the university";
        account.Status = UserAccountStatus.Deactivated;
        await context.SaveChangesAsync(Token);

        var entries = await EntriesAsync(context, "sec.UserAccount", account.Id);
        Assert.Equal([AuditAction.Created, AuditAction.Updated], entries.Select(e => e.Action));
        Assert.Equal((null, "SEC", "203.0.113.9"), (entries[0].UserAccountId, entries[0].ModuleCode, entries[0].SourceAddress));
        Assert.Equal((account.Id, "FAC", "Left the university"), (entries[1].UserAccountId, entries[1].ModuleCode, entries[1].Summary));
        Assert.Equal(new FixedClock().Now, entries[1].OccurredAt);
        Assert.Equal(("Active", "Deactivated"), Change(Assert.Single(entries, e => e.Action == AuditAction.Updated), "Status"));

        // The key of the account was not known when its role was added.
        var role = Assert.Single(await EntriesAsync(context, "sec.UserRole", account.Roles.Single().Id));
        Assert.Equal((null, Text(account.Id)), Change(role, nameof(UserRole.UserAccountId)));
        Assert.Equal((null, "2027-01-10"), Change(role, nameof(UserRole.StartDate)));
    }

    [Fact]
    public async Task NFRPRV02_Secrets_and_personal_data_are_logged_without_their_value()
    {
        await using var context = CreateContext();
        var account = NewAccount();
        context.Add(account);
        await context.SaveChangesAsync(Token);
        account.PasswordHash = "other-hash";
        account.Email = null;
        await context.SaveChangesAsync(Token);

        var entries = await EntriesAsync(context, "sec.UserAccount", account.Id);
        Assert.Equal((AuditInterceptor.HiddenValue, AuditInterceptor.HiddenValue), Change(entries[1], nameof(UserAccount.PasswordHash)));
        Assert.Equal((AuditInterceptor.HiddenValue, null), Change(entries[1], nameof(UserAccount.Email)));
        var values = entries.SelectMany(e => e.Changes).SelectMany(c => new[] { c.OldValue, c.NewValue }).ToList();
        Assert.DoesNotContain(values, value => value is "secret-hash" or "other-hash" or "রহিম" or "rahim@example.test" || value == account.UserName);
    }

    [Fact]
    public async Task FRSEC07_A_changed_permission_names_its_role_and_permission()
    {
        await using var context = CreateContext();
        await using var transaction = await context.Database.BeginTransactionAsync(Token); // keeps the seed as it is
        var cell = await context.RolePermissions.Include(c => c.Role).Include(c => c.Permission)
            .FirstAsync(c => c.Permission.Code == Permissions.TemplateManage, Token);
        cell.IsAllowed = false;
        await context.SaveChangesAsync(Token);

        var entry = Assert.Single(await EntriesAsync(context, "sec.RolePermission", cell.Id));
        Assert.Equal((Text(cell.RoleId), Text(cell.RoleId)), Change(entry, nameof(RolePermission.RoleId)));
        Assert.Equal((Text(cell.PermissionId), Text(cell.PermissionId)), Change(entry, nameof(RolePermission.PermissionId)));
        Assert.Equal(("True", "False"), Change(entry, nameof(RolePermission.IsAllowed)));
    }

    [Fact]
    public async Task FRSEC07_A_person_who_is_not_signed_in_is_named_through_the_audit_context()
    {
        await using var context = CreateContext();
        var account = NewAccount();
        context.Add(account);
        await context.SaveChangesAsync(Token);

        _auditContext.UserId = account.Id;
        account.PasswordHash = "new-hash";
        await context.SaveChangesAsync(Token);

        Assert.Equal(account.Id, (await EntriesAsync(context, "sec.UserAccount", account.Id))[1].UserAccountId);
    }

    [Fact]
    public async Task FRSEC05_A_change_made_through_an_appointment_is_logged_as_acting_for()
    {
        await using var context = CreateContext();
        var account = NewAccount();
        var order = new ApprovalRecord
        {
            ReferenceNo = "REG-ACT-2027-7001", ApprovalTypeId = 1, ApprovingBodyId = 3, DecisionDate = new DateOnly(2027, 1, 9), Subject = "Order"
        };
        var appointment = new ActingAppointment
        {
            UserAccount = account, RoleId = 1, ApprovalRecord = order, StartDate = new DateOnly(2027, 1, 10), EndDate = new DateOnly(2027, 1, 12)
        };
        context.Add(appointment);
        await context.SaveChangesAsync(Token);

        _user.UserId = account.Id;
        _auditContext.ActingAppointmentId = appointment.Id;
        order.IsCurrent = false;
        await context.SaveChangesAsync(Token);

        var entries = await EntriesAsync(context, "sec.ApprovalRecord", order.Id);
        Assert.Equal([null, appointment.Id], entries.Select(e => e.ActingAppointmentId));
        Assert.Equal(account.Id, entries[1].UserAccountId);
    }

    [Fact]
    public async Task SR12_The_same_user_name_added_twice_is_a_conflict()
    {
        await using var context = CreateContext();
        var account = NewAccount();
        context.Add(account);
        await context.SaveChangesAsync(Token);

        var second = NewAccount();
        second.UserName = account.UserName;
        context.Add(second);
        await Assert.ThrowsAsync<ConcurrencyException>(() => new UnitOfWork(context).SaveChangesAsync(Token));
    }

    [Fact]
    public async Task FRSEC07_Sign_in_bookkeeping_is_not_logged()
    {
        await using var context = CreateContext();
        var account = NewAccount();
        context.Add(account);
        await context.SaveChangesAsync(Token);

        account.FailedSignInCount = 2;
        account.LastSignInAt = new FixedClock().Now;
        await context.SaveChangesAsync(Token);

        Assert.Single(await EntriesAsync(context, "sec.UserAccount", account.Id));
    }

    [Fact]
    public async Task SR12_A_change_whose_entry_cannot_be_written_is_rolled_back()
    {
        await using var context = CreateContext();
        var account = NewAccount();
        context.Add(account);
        _auditContext.SourceAddress = new string('9', 46); // one more than the column holds

        await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync(Token));

        await using var reader = fixture.CreateContext();
        Assert.False(await reader.UserAccounts.AnyAsync(a => a.UserName == account.UserName, Token));
        Assert.Null(context.Database.CurrentTransaction);
    }

    [Fact]
    public async Task FRSEC07_An_outer_transaction_covers_the_entry_too()
    {
        await using var context = CreateContext();
        var account = NewAccount();
        await using (await context.Database.BeginTransactionAsync(Token))
        {
            context.Add(account);
            await context.SaveChangesAsync(Token);
            Assert.Single(await EntriesAsync(context, "sec.UserAccount", account.Id));
        }

        Assert.Empty(await EntriesAsync(context, "sec.UserAccount", account.Id));
    }

    [Fact]
    public async Task FRSEC03_Every_permission_constant_has_its_row_and_the_other_way_round()
    {
        await using var context = fixture.CreateContext();

        Assert.Equal(Permissions.All.Order(StringComparer.Ordinal),
            (await context.Permissions.Select(p => p.Code).ToListAsync(Token)).Order(StringComparer.Ordinal));
    }
}
