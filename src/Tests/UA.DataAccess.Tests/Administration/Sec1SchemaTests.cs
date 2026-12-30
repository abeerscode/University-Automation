using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Data;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Framework.Constants;
using UA.Framework.Security;

namespace UA.DataAccess.Tests.Administration;

/// <summary>The migrated database matches docs/database/schema/07-administration-security.md.</summary>
public class Sec1SchemaTests(SqlServerFixture fixture)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public static TheoryData<string> Tables =>
    [
        "aca.Department", "sec.UserAccount", "sec.Role", "sec.UserRole", "sec.Permission", "sec.RolePermission",
        "sec.ActingAppointment", "sec.VerificationToken", "sec.ApprovingBody", "sec.ApprovalType", "sec.ApprovalRecord",
        "sec.ApprovalRecordDepartment", "sec.ApprovalRecordRole", "sec.AppointingAuthority", "sec.AppointingAuthorityChange",
        "sec.AuditEntry", "sec.AuditEntryChange", "sec.SecurityIncident", "sec.ConfigurationParameter",
        "sec.ConfigurationParameterValue", "sec.Notice", "sec.NoticeVersion", "sec.NotificationEvent",
        "sec.NotificationTemplate", "sec.Notification", "sec.NotificationDelivery", "sec.BackgroundJob",
        "sec.ImportBatch", "sec.ImportError", "sec.BackupRun", "sec.RestoreRun", "sec.DocumentCategory",
        "sec.DocumentCategoryFileType", "sec.UploadedDocument"
    ];

    [Theory]
    [MemberData(nameof(Tables))]
    public async Task Table_exists_with_its_primary_key(string table)
    {
        await using var context = fixture.CreateContext();

        Assert.Equal(1, await CountAsync(context,
            $"SELECT COUNT(*) AS Value FROM sys.key_constraints WHERE type = 'PK' AND parent_object_id = OBJECT_ID({table})"));
    }

    [Fact]
    public async Task Foreign_keys_never_cascade_and_are_indexed_except_the_audit_columns()
    {
        await using var context = fixture.CreateContext();

        Assert.Equal(0, await CountAsync(context,
            $"SELECT COUNT(*) AS Value FROM sys.foreign_keys WHERE delete_referential_action <> 0 OR update_referential_action <> 0"));

        var withoutIndex = await context.Database.SqlQuery<string>($"""
            SELECT fk.name AS Value
            FROM sys.foreign_keys fk
            JOIN sys.foreign_key_columns fkc ON fkc.constraint_object_id = fk.object_id AND fkc.constraint_column_id = 1
            JOIN sys.columns c ON c.object_id = fkc.parent_object_id AND c.column_id = fkc.parent_column_id
            WHERE c.name NOT IN ('CreatedBy', 'UpdatedBy')
              AND NOT EXISTS (SELECT 1 FROM sys.index_columns ic
                              WHERE ic.object_id = fkc.parent_object_id AND ic.column_id = fkc.parent_column_id AND ic.key_ordinal = 1)
            """).ToListAsync(Token);
        Assert.Empty(withoutIndex);
    }

    [Fact]
    public async Task Seed_has_every_role_except_Visitor()
    {
        await using var context = fixture.CreateContext();

        var codes = await context.Roles.Select(r => r.Code).ToListAsync(Token);

        Assert.Equal(Roles.All.Where(r => r != Roles.Visitor).Order(), codes.Order());
        Assert.Equal(
            [Roles.Accountant, Roles.ControllerOfExaminations, Roles.DepartmentChairman, Roles.Registrar],
            await context.Roles.Where(r => r.CanBeActing).Select(r => r.Code).OrderBy(c => c).ToListAsync(Token));
    }

    [Fact]
    public async Task FRSEC04_Seed_marks_the_five_roles_that_need_an_order()
    {
        await using var context = fixture.CreateContext();

        Assert.Equal(
            [Roles.Accountant, Roles.ControllerOfExaminations, Roles.DepartmentChairman, Roles.Registrar, Roles.SystemAdministrator],
            await context.Roles.Where(r => r.NeedsAuthorization).Select(r => r.Code).OrderBy(c => c).ToListAsync(Token));
    }

    [Fact]
    public async Task FRSEC02_Seed_asks_exactly_five_roles_for_a_second_step()
    {
        await using var context = fixture.CreateContext();

        Assert.Equal(
            [Roles.Accountant, Roles.ControllerOfExaminations, Roles.ExaminationCommitteeChairman, Roles.Registrar, Roles.SystemAdministrator],
            await context.Roles.Where(r => r.RequiresMfa).Select(r => r.Code).OrderBy(c => c).ToListAsync(Token));
    }

    [Fact]
    public async Task NFRSEC06_Seed_lets_only_three_roles_read_the_audit_log()
    {
        await using var context = fixture.CreateContext();

        var readers = await context.RolePermissions
            .Where(p => p.Permission.Code == "SEC.Audit.View" && p.IsAllowed)
            .Select(p => p.Role.Code).OrderBy(c => c).ToListAsync(Token);

        Assert.Equal([Roles.ControllerOfExaminations, Roles.Registrar, Roles.SystemAdministrator], readers);
    }

    [Theory]
    [InlineData("ACA.SectionSize", "40")]
    [InlineData("ACA.CollegiateThreshold", "75")]
    [InlineData("EXM.ImprovementGradeLimit", "C+")]
    [InlineData("STU.PromotionYear2Cgpa", "2.25")]
    [InlineData("SEC.LockoutMinutes", "15")]
    [InlineData("SEC.SessionLimitHours", "8")]
    public async Task Seed_has_the_parameter_defaults_of_Section_13(string code, string expected)
    {
        await using var context = fixture.CreateContext();

        var value = await context.ConfigurationParameterValues
            .SingleAsync(v => v.ConfigurationParameter.Code == code && v.DepartmentId == null && v.VersionNo == 1, Token);

        Assert.Equal(expected, value.Value);
    }

    [Theory]
    [InlineData("SEC.SessionTimeoutMinutes", 5, 30)]
    [InlineData("SEC.LockoutFailedAttempts", 3, 10)]
    [InlineData("SEC.LockoutMinutes", 5, 60)]
    [InlineData("SEC.SessionLimitHours", 1, 8)]
    [InlineData("ACA.CollegiateThreshold", 75, 100)]
    [InlineData("ACA.SectionSize", 1, null)]
    [InlineData("ACA.MaximumDurationYears", 1, null)]
    [InlineData("ADM.SeatsPerIntake", 1, null)]
    [InlineData("EXM.MakeUpDaysMin", 2, 3)]
    [InlineData("EXM.MakeUpDaysMax", 2, 3)]
    public async Task FRSEC08_Seed_has_the_limits_that_the_product_owner_set(string code, int minimum, int? maximum)
    {
        await using var context = fixture.CreateContext();

        var parameter = await context.ConfigurationParameters.SingleAsync(p => p.Code == code, Token);

        Assert.Equal((minimum, maximum), (parameter.MinValue, parameter.MaxValue));
    }

    [Fact]
    public async Task Seed_has_every_reference_row()
    {
        await using var context = fixture.CreateContext();

        Assert.Equal(["BBA", "CIVIL", "CSE", "ENG"], await context.Departments.Select(d => d.Code).OrderBy(c => c).ToListAsync(Token));
        Assert.Equal(20 + 27 + 11 + 7 + 13 + 23, await context.Permissions.CountAsync(Token));
        Assert.Equal(10, await context.ApprovingBodies.CountAsync(Token));
        Assert.Equal(21, await context.ApprovalTypes.CountAsync(Token));
        Assert.Equal(42, await context.ConfigurationParameters.CountAsync(Token));
        Assert.Equal(49, await context.NotificationEvents.CountAsync(Token));
        Assert.Equal(49 * 3, await context.NotificationTemplates.CountAsync(Token));
        Assert.Equal(7, await context.DocumentCategories.CountAsync(Token));
        Assert.Equal(18, await context.DocumentCategoryFileTypes.CountAsync(Token));
    }

    [Theory]
    [InlineData("Amount")]
    [InlineData("Marks")]
    [InlineData("Grade")]
    [InlineData("Gpa")]
    public async Task NFRPRV04_No_seeded_sms_names_marks_grades_or_amounts(string word)
    {
        await using var context = fixture.CreateContext();

        Assert.False(await context.NotificationTemplates
            .AnyAsync(t => t.Channel == Entities.Administration.Enums.NotificationChannel.Sms && t.Body.Contains("{{" + word), Token));
    }

    [Fact]
    public async Task FRSEC08_Only_the_session_and_lockout_settings_apply_at_once()
    {
        await using var context = fixture.CreateContext();

        Assert.Equal(["SEC.LockoutFailedAttempts", "SEC.LockoutMinutes", "SEC.SessionLimitHours", "SEC.SessionTimeoutMinutes"],
            await context.Set<ConfigurationParameter>().Where(p => p.AppliesFrom == ParameterAppliesFrom.Immediately)
                .Select(p => p.Code).OrderBy(code => code).ToListAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public void Module_prefix_check_covers_every_module()
    {
        // The check reads the first four characters, so every module code must have three.
        Assert.All(ModuleCodes.All, code => Assert.Equal(3, code.Length));
    }

    private static Task<int> CountAsync(UniversityAutomationDbContext context, FormattableString sql) =>
        context.Database.SqlQuery<int>(sql).SingleAsync(Token);
}
