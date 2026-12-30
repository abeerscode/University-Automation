using NSubstitute;
using NSubstitute.ExceptionExtensions;
using UA.Entities.Academics;
using UA.DataAccess.Interface.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Facade.DTO.Administration;
using UA.Facade.DTO.Common;
using UA.Facade.Implementation.Administration;
using UA.Facade.Implementation.Common;
using UA.Facade.Interface.Administration;
using UA.Facade.Interface.Common;
using UA.Facade.Interface.Integration;
using UA.Facade.Tests.Fakes;
using UA.Framework.Exceptions;
using UA.Framework.Security;

namespace UA.Facade.Tests.Services.Administration;

public class AuditLogServiceTests
{
    private readonly FixedClock _clock = new();
    private readonly IAccessService _access = Substitute.For<IAccessService>();
    private readonly List<AuditEntry> _entries = [];
    private readonly IExportFileWriter _writer = Substitute.For<IExportFileWriter>();
    private readonly IAuditLogWriter _auditLog = Substitute.For<IAuditLogWriter>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly AuditLogService _service;

    public AuditLogServiceTests()
    {
        _writer.Supports(Arg.Is<ExportFormat>(f => f != ExportFormat.Pdf)).Returns(true);
        _writer.Write(Arg.Any<ExportTable>(), Arg.Any<ExportFormat>()).Returns(new FileDownload("audit-log.xlsx", "x", [1]));
        _service = new AuditLogService(
            _entries.AsRepository(), new List<UserAccount> { new() { Id = 4, UserName = "registrar" } }.AsRepository(),
            new List<Role> { new() { Id = 13, Name = "Registrar" } }.AsRepository(), new List<Permission>().AsRepository(),
            new List<Department>().AsRepository(),
            new List<ApprovingBody> { new() { Id = 3, Name = "Registrar's office" } }.AsRepository(), _access, new Exporter(_access, _writer, _auditLog, _unitOfWork, _clock), _clock);
    }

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
    public async Task UI34_Changes_only_leaves_out_what_was_read_before_the_page_is_cut()
    {
        Add(1, _clock.Now.AddHours(-1));
        foreach (var id in Enumerable.Range(2, 25))
            Add(id, _clock.Now.AddMinutes(-id)).Action = AuditAction.Viewed;

        var result = await _service.SearchAsync(Everything with { ChangesOnly = true }, Token);

        Assert.Equal([1], result.Items.Select(e => e.Id));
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

    [Theory]
    [InlineData("stu.Student", "FatherName", false, null, "changed")]
    [InlineData("stu.Student", "FatherName", true, "Old", "New")]
    [InlineData("stu.Student", "NameEnglish", false, "Old", "New")]
    [InlineData("stu.StudentPriorExam", "Gpa", false, null, "changed")]
    [InlineData("stu.StudentPriorExamSubject", "LetterGrade", false, null, "changed")]
    [InlineData("stu.StudentStatusHistory", "Reason", false, "Old", "New")]
    [InlineData("fac.Employee", "FatherName", false, "Old", "New")]
    public async Task NFRPRV01_Personal_data_of_students_shows_as_changed_to_who_may_not_see_it(
        string table, string field, bool maySee, string? old, string @new)
    {
        var entry = Add(1, _clock.Now);
        entry.EntityName = table;
        entry.Changes.Add(new AuditEntryChange { FieldName = field, OldValue = "Old", NewValue = "New" });
        _access.FindScopeAsync(Permissions.StudentPersonalDataView, Token).Returns(new AccessScopeDto(maySee, [], []));

        var change = Assert.Single((await _service.GetAsync(1, Token)).Changes);

        Assert.Equal((old, @new), (change.OldValue, change.NewValue));
    }

    [Fact]
    public async Task NFRPRV01_A_hidden_field_that_did_not_change_is_not_called_changed()
    {
        var entry = Add(1, _clock.Now);
        entry.EntityName = "stu.StudentPriorExam";
        entry.Changes.Add(new AuditEntryChange { FieldName = "StudentId", OldValue = "25101001", NewValue = "25101001" });
        _access.FindScopeAsync(Permissions.StudentPersonalDataView, Token).Returns(new AccessScopeDto(false, [1], []));

        Assert.Equal("not changed", Assert.Single((await _service.GetAsync(1, Token)).Changes).NewValue);
    }

    [Theory]
    [InlineData("exm.InCourseMark", "Marks", Roles.SystemAdministrator, null, "changed")]
    [InlineData("exm.InCourseMark", "Marks", Roles.Registrar, "Old", "New")]
    [InlineData("exm.CourseResult", "LetterGrade", Roles.SystemAdministrator, null, "changed")]
    [InlineData("exm.SemesterResult", "Cgpa", Roles.ControllerOfExaminations, "Old", "New")]
    [InlineData("exm.InCourseMark", "StudentId", Roles.SystemAdministrator, "Old", "New")]
    [InlineData("exm.InCourseAssessment", "MaxMarks", Roles.SystemAdministrator, "Old", "New")]
    public async Task NFRSEC07_The_system_administrator_learns_only_that_a_mark_changed(string table, string field, string role, string? old, string @new)
    {
        var entry = Add(1, _clock.Now);
        entry.EntityName = table;
        entry.Changes.Add(new AuditEntryChange { FieldName = field, OldValue = "Old", NewValue = "New" });
        _access.FindScopeAsync(Permissions.AuditView, Token).Returns(new AccessScopeDto(true, [], [role]));

        var change = Assert.Single((await _service.GetAsync(1, Token)).Changes);

        Assert.Equal((old, @new), (change.OldValue, change.NewValue));
    }

    [Fact]
    public async Task NFRSEC06_Reading_needs_the_audit_permission()
    {
        _access.RequireForAsync(Permissions.AuditView, null, Token).ThrowsAsync(new AccessDeniedException("no"));

        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.SearchAsync(Everything, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetAsync(1, Token));
        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.GetEntityNamesAsync(Token));
    }

    [Fact]
    public async Task FRSEC12_Export_holds_the_filtered_entries_and_is_logged_before_the_file_leaves()
    {
        Add(1, _clock.Now.AddDays(-40));
        Add(2, _clock.Now.AddDays(-1));
        Add(3, _clock.Now).ModuleCode = "ACA";
        ExportTable? written = null;
        _writer.Write(Arg.Do<ExportTable>(t => written = t), ExportFormat.Excel).Returns(new FileDownload("f.xlsx", "x", [1]));

        var file = await _service.ExportAsync(
            Everything with { From = _clock.Today.AddDays(-30), ModuleCode = "SEC" }, ExportFormat.Excel, Token);

        Assert.Equal("f.xlsx", file.FileName);
        Assert.Equal([2], written!.Rows.Select(r => _entries.Single(e => e.OccurredAt == (DateTimeOffset)r[0]!).Id));
        Received.InOrder(() =>
        {
            _auditLog.AddAsync(AuditAction.Exported, "SEC", "SEC.AuditLog", Arg.Is<string?>(k => k == null),
                Arg.Is<string>(s => s.StartsWith("Excel, 1 row.") && s.Contains("module SEC")), Token);
            _unitOfWork.SaveChangesAsync(Token);
        });
    }

    [Fact]
    public async Task FRSEC12_Export_needs_the_export_permission_and_logs_nothing_when_refused()
    {
        _access.RequireForAsync(Permissions.AuditExport, null, Token).ThrowsAsync(new AccessDeniedException("no"));

        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.ExportAsync(Everything, ExportFormat.Excel, Token));

        _writer.DidNotReceiveWithAnyArgs().Write(default!, default);
        await _auditLog.DidNotReceiveWithAnyArgs().AddAsync(default, default!, default!, default, default!, Token);
    }

    [Fact]
    public async Task FRSEC12_Export_also_needs_the_permission_to_read_the_log()
    {
        _access.RequireForAsync(Permissions.AuditView, null, Token).ThrowsAsync(new AccessDeniedException("no"));

        await Assert.ThrowsAsync<AccessDeniedException>(() => _service.ExportAsync(Everything, ExportFormat.Csv, Token));
    }

    [Fact]
    public async Task FRSEC12_A_file_type_that_cannot_be_written_is_refused()
    {
        var refused = await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ExportAsync(Everything, ExportFormat.Pdf, Token));

        Assert.Contains("Choose another file type", refused.Message);
        _writer.DidNotReceiveWithAnyArgs().Write(default!, default);
    }
}
