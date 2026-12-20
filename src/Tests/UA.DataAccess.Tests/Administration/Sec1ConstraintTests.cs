using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Data;
using UA.DataAccess.Tests.Common;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Common;

namespace UA.DataAccess.Tests.Administration;

/// <summary>
/// One round trip per aggregate, and the rules the database itself enforces. Every test works in a transaction that
/// is rolled back, so the tests leave no rows behind.
/// </summary>
[Collection("Audit log")]
public sealed class Sec1ConstraintTests(SqlServerFixture fixture) : IAsyncLifetime
{
    private readonly FixedClock _clock = new();
    private readonly FakeUser _currentUser = new();
    private UniversityAutomationDbContext _context = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _context = fixture.CreateContext(_clock, _currentUser);
        await _context.Database.BeginTransactionAsync(Token);
    }

    public ValueTask DisposeAsync() => _context.DisposeAsync();

    [Fact]
    public async Task User_account_with_roles_round_trips()
    {
        var user = NewUser();
        user.DisplayName = "মুশফিকুর রহমান";
        user.Roles.Add(new UserRole { RoleId = await RoleIdAsync("DepartmentChairman"), DepartmentId = 1, StartDate = _clock.Today });
        await SaveAsync(user);

        var saved = await ReadAsync<UserAccount>(user.Id, q => q.Include(u => u.Roles));
        Assert.Equal("মুশফিকুর রহমান", saved.DisplayName);
        Assert.Equal(UserAccountStatus.Active, saved.Status);
        Assert.Equal(_clock.Now, saved.CreatedAt);
        Assert.Equal(1, Assert.Single(saved.Roles).DepartmentId);
    }

    [Fact]
    public async Task User_name_is_unique_without_regard_to_case()
    {
        var first = NewUser();
        await SaveAsync(first);
        var second = NewUser();
        second.UserName = first.UserName.ToUpperInvariant();

        await AssertRefusedAsync("UX_UserAccount_UserName", second);
    }

    [Fact]
    public async Task Open_university_role_cannot_be_given_twice_but_can_after_it_is_revoked()
    {
        var user = NewUser();
        await SaveAsync(user);
        var registrar = await RoleIdAsync("Registrar");
        UserRole NewRole() => new() { UserAccountId = user.Id, RoleId = registrar, StartDate = _clock.Today };
        var first = NewRole();
        await SaveAsync(first);

        await AssertRefusedAsync("UX_UserRole_UserAccountId_RoleId_DepartmentId", NewRole());

        _context.Attach(first);
        first.RevokedAt = _clock.Now;
        first.RevocationReason = "Entered by mistake";
        await _context.SaveChangesAsync(Token);
        await SaveAsync(NewRole());
    }

    [Fact]
    public async Task Approval_record_acting_appointment_and_audit_entry_round_trip()
    {
        var user = NewUser();
        await SaveAsync(user);
        var order = NewApproval("REG-ACT-2027-0001");
        await SaveAsync(order);
        var acting = new ActingAppointment
        {
            UserAccountId = user.Id, RoleId = await RoleIdAsync("Registrar"), ApprovalRecordId = order.Id,
            StartDate = _clock.Today, EndDate = _clock.Today.AddDays(14)
        };
        await SaveAsync(acting);
        var entry = NewAuditEntry();
        entry.UserAccountId = user.Id;
        entry.ActingAppointmentId = acting.Id;
        await SaveAsync(entry);

        var saved = await ReadAsync<AuditEntry>(entry.Id, q => q.Include(e => e.Changes).Include(e => e.ActingAppointment!.ApprovalRecord));
        Assert.Equal("REG-ACT-2027-0001", saved.ActingAppointment!.ApprovalRecord.ReferenceNo);
        Assert.Equal(("Active", "Suspended"), (saved.Changes.Single().OldValue, saved.Changes.Single().NewValue));
    }

    [Theory]
    [InlineData("REG-ACT-27-0001")]
    [InlineData("REG-ACT-2027-001")]
    [InlineData("REG-2027-0001")]
    public async Task BR41_Reference_must_follow_the_format(string referenceNo) =>
        await AssertRefusedAsync("CK_ApprovalRecord_ReferenceNo", NewApproval(referenceNo));

    [Fact]
    public async Task BR41_Correction_replaces_the_current_record_under_the_same_reference()
    {
        var wrong = NewApproval("REG-ACT-2027-0002");
        await SaveAsync(wrong);
        await AssertRefusedAsync("UX_ApprovalRecord_ReferenceNo", NewApproval("REG-ACT-2027-0002"));

        _context.Attach(wrong);
        wrong.IsCurrent = false;
        await _context.SaveChangesAsync(Token);
        var correction = NewApproval("REG-ACT-2027-0002");
        correction.SupersedesId = wrong.Id;
        correction.CorrectionReason = "Wrong date";
        await SaveAsync(correction);

        var withoutReason = NewApproval("REG-ACT-2027-0003");
        withoutReason.SupersedesId = correction.Id;
        await AssertRefusedAsync("CK_ApprovalRecord_Correction", withoutReason);
    }

    [Theory]
    [InlineData(null, null, true)] // made before SEC1a
    [InlineData(null, 1, true)]
    [InlineData(ApprovalScope.University, null, true)]
    [InlineData(ApprovalScope.University, 1, false)]
    [InlineData(ApprovalScope.SelectedDepartments, null, true)]
    [InlineData(ApprovalScope.SelectedDepartments, 1, false)]
    [InlineData(ApprovalScope.OwnDepartment, 1, true)]
    [InlineData(ApprovalScope.OwnDepartment, null, false)]
    public async Task BR41_Scope_agrees_with_the_department_of_the_record(ApprovalScope? scope, int? departmentId, bool isAllowed)
    {
        var record = NewApproval("REG-ACT-2027-0003");
        (record.Scope, record.DepartmentId) = (scope, departmentId);

        if (isAllowed)
            await SaveAsync(record);
        else
            await AssertRefusedAsync("CK_ApprovalRecord_ScopeDepartment", record);
    }

    [Fact]
    public async Task BR41_An_order_names_each_department_and_each_role_once()
    {
        var user = NewUser();
        await SaveAsync(user);
        var order = NewApproval("REG-ROLE-2027-0001");
        order.Scope = ApprovalScope.SelectedDepartments;
        order.Departments.Add(new ApprovalRecordDepartment { DepartmentId = 2 });
        var registrar = await RoleIdAsync("Registrar");
        order.Roles.Add(new ApprovalRecordRole { UserAccountId = user.Id, RoleId = registrar });
        await SaveAsync(order);

        var saved = await ReadAsync<ApprovalRecord>(order.Id, q => q.Include(r => r.Departments).Include(r => r.Roles));
        Assert.Equal((2, registrar), (Assert.Single(saved.Departments).DepartmentId, Assert.Single(saved.Roles).RoleId));
        await AssertRefusedAsync("UX_ApprovalRecordDepartment_ApprovalRecordId_DepartmentId",
            new ApprovalRecordDepartment { ApprovalRecordId = order.Id, DepartmentId = 2 });
        await AssertRefusedAsync("UX_ApprovalRecordRole_ApprovalRecordId_UserAccountId_RoleId_DepartmentId",
            new ApprovalRecordRole { ApprovalRecordId = order.Id, UserAccountId = user.Id, RoleId = registrar });
    }

    [Fact]
    public async Task FRSEC04_A_line_of_an_order_gives_one_role_until_that_is_revoked()
    {
        var user = NewUser();
        await SaveAsync(user);
        var order = NewApproval("REG-ROLE-2027-0002");
        var registrar = await RoleIdAsync("Registrar");
        order.Roles.Add(new ApprovalRecordRole { UserAccountId = user.Id, RoleId = registrar });
        await SaveAsync(order);
        UserRole NewRole() => new()
        {
            UserAccountId = user.Id, RoleId = registrar, StartDate = _clock.Today, EndDate = _clock.Today,
            ApprovalRecordRoleId = order.Roles.Single().Id
        };
        var given = NewRole();
        await SaveAsync(given);
        await AssertRefusedAsync("UX_UserRole_ApprovalRecordRoleId", NewRole());

        _context.Attach(given);
        (given.RevokedAt, given.RevocationReason) = (_clock.Now, "Entered by mistake");
        await _context.SaveChangesAsync(Token);
        await SaveAsync(NewRole());
    }

    [Theory]
    [InlineData("UPDATE sec.AuditEntry SET Summary = N'changed'")]
    [InlineData("DELETE FROM sec.AuditEntryChange")]
    [InlineData("DELETE FROM sec.AuditEntry WHERE Id = -1")]
    public async Task FRSEC07_Audit_log_refuses_updates_and_deletes(string sql)
    {
        await SaveAsync(NewAuditEntry());

        var exception = await Assert.ThrowsAsync<SqlException>(() => _context.Database.ExecuteSqlRawAsync(sql, Token));

        Assert.Equal(51000, exception.Number);
    }

    [Fact]
    public async Task Parameter_default_and_department_value_each_have_unique_versions()
    {
        var parameterId = await _context.ConfigurationParameters.Where(p => p.Code == "ACA.SectionSize").Select(p => p.Id).SingleAsync(Token);
        ConfigurationParameterValue NewValue(int? departmentId, int versionNo, int year) => new()
        {
            ConfigurationParameterId = parameterId, DepartmentId = departmentId, VersionNo = versionNo, Value = "45",
            EffectiveFrom = new DateOnly(year, 1, 1)
        };
        await SaveAsync(NewValue(departmentId: 1, versionNo: 1, year: 2028));
        await SaveAsync(NewValue(departmentId: null, versionNo: 2, year: 2028));

        await AssertRefusedAsync("UX_ConfigurationParameterValue_Version", NewValue(departmentId: null, versionNo: 1, year: 2029));
        await AssertRefusedAsync("UX_ConfigurationParameterValue_Effective", NewValue(departmentId: null, versionNo: 3, year: 2028));
    }

    [Fact]
    public async Task BR43_Author_cannot_approve_the_own_notice()
    {
        var author = NewUser();
        var approver = NewUser();
        await SaveAsync(author);
        await SaveAsync(approver);
        _currentUser.UserId = author.Id;
        Notice NewNotice(int? decidedBy) => new()
        {
            Versions =
            {
                new NoticeVersion
                {
                    VersionNo = 1, Title = "Holiday", Body = "The university is closed.", IsPublic = true, Status = NoticeStatus.Published,
                    PublishedAt = _clock.Now, DecidedBy = decidedBy, DecidedAt = decidedBy is null ? null : _clock.Now
                }
            }
        };

        await AssertRefusedAsync("CK_NoticeVersion_NotOwnApproval", NewNotice(author.Id));
        await AssertRefusedAsync("CK_NoticeVersion_PublicApproved", NewNotice(null));

        var notice = NewNotice(approver.Id);
        await SaveAsync(notice);
        var saved = await ReadAsync<Notice>(notice.Id, q => q.Include(n => n.Versions));
        Assert.Equal(author.Id, Assert.Single(saved.Versions).CreatedBy);
    }

    [Fact]
    public async Task NFRINT09_Same_event_reaches_a_user_once()
    {
        var user = NewUser();
        await SaveAsync(user);
        Notification NewNotification() => new()
        {
            RecipientId = user.Id, NotificationEventId = 1, EventKey = "Application:1", Title = "Application submitted", Body = "...",
            Deliveries = { new NotificationDelivery { Channel = NotificationChannel.Email, Destination = "a@example.com", Subject = "s", Body = "b" } }
        };
        var notification = NewNotification();
        await SaveAsync(notification);

        var saved = await ReadAsync<Notification>(notification.Id, q => q.Include(n => n.Deliveries));
        Assert.Equal(DeliveryStatus.Queued, Assert.Single(saved.Deliveries).Status);
        await AssertRefusedAsync("UX_Notification_RecipientId_NotificationEventId_EventKey", NewNotification());
    }

    [Fact]
    public async Task Verification_token_needs_hash_and_expiry_together()
    {
        var user = NewUser();
        await SaveAsync(user);
        VerificationToken NewToken() => new() { UserAccountId = user.Id, Purpose = VerificationPurpose.PasswordReset, Destination = "a@example.com" };
        var token = NewToken();
        await SaveAsync(token);
        Assert.Null((await ReadAsync<VerificationToken>(token.Id)).TokenHash);

        var half = NewToken();
        half.TokenHash = "hash";
        await AssertRefusedAsync("CK_VerificationToken_Issued", half);
    }

    [Fact]
    public async Task Document_type_must_be_listed_for_its_category()
    {
        UploadedDocument NewPhoto(string contentType) => new()
        {
            DocumentCategoryId = 1, ContentType = contentType, FileName = "photo.jpg", StorageKey = Guid.NewGuid().ToString("N"),
            SizeBytes = 1000, Sha256 = new string('a', 64)
        };
        var photo = NewPhoto("image/jpeg");
        await SaveAsync(photo);
        Assert.Equal("photo.jpg", (await ReadAsync<UploadedDocument>(photo.Id)).FileName);

        await AssertRefusedAsync("FK_UploadedDocument_DocumentCategoryFileType", NewPhoto("application/pdf"));
    }

    [Fact]
    public async Task Import_batch_and_its_job_round_trip_and_a_waiting_job_is_not_queued_twice()
    {
        var file = new UploadedDocument
        {
            DocumentCategoryId = 6, ContentType = "text/csv", FileName = "students.csv", StorageKey = Guid.NewGuid().ToString("N"),
            SizeBytes = 10, Sha256 = new string('b', 64)
        };
        await SaveAsync(file);
        var batch = new ImportBatch
        {
            ImportType = ImportType.Student, SourceDocumentId = file.Id, Status = ImportStatus.Rejected, TotalRows = 1,
            Errors = { new ImportError { RowNo = 2, ColumnName = "Roll", RejectedValue = "x", Message = "Roll must be a number." } }
        };
        await SaveAsync(batch);
        BackgroundJob NewJob() => new() { JobType = "Import.Validate", DeduplicationKey = $"Import:{batch.Id}", ImportBatchId = batch.Id };
        var job = NewJob();
        await SaveAsync(job);

        Assert.Equal(2, Assert.Single((await ReadAsync<ImportBatch>(batch.Id, q => q.Include(b => b.Errors))).Errors).RowNo);
        Assert.Equal((JobStatus.Queued, 0m), ((await ReadAsync<BackgroundJob>(job.Id)).Status, job.ProgressPercent));
        await AssertRefusedAsync("UX_BackgroundJob_DeduplicationKey", NewJob());

        _context.Attach(job);
        job.Status = JobStatus.Completed;
        await _context.SaveChangesAsync(Token);
        await SaveAsync(NewJob());
    }

    [Fact]
    public async Task Backup_restore_and_incident_round_trip()
    {
        var backup = new BackupRun
        {
            Kind = BackupKind.Full, KeepAs = BackupRetention.Daily, StartedAt = _clock.Now, Status = RunStatus.Succeeded,
            FileName = "uas-full.bak", IsEncrypted = true
        };
        await SaveAsync(backup);
        var restore = new RestoreRun
        {
            BackupRunId = backup.Id, Purpose = RestorePurpose.Test, StartedAt = _clock.Now, Status = RunStatus.Succeeded, RestoredTo = _clock.Now
        };
        await SaveAsync(restore);
        var incident = new SecurityIncident { OccurredAt = _clock.Now, Severity = IncidentSeverity.High, Cause = "Many failed sign-ins" };
        await SaveAsync(incident);

        Assert.Equal(BackupRetention.Daily, (await ReadAsync<BackupRun>(backup.Id)).KeepAs);
        Assert.Equal(_clock.Now, (await ReadAsync<RestoreRun>(restore.Id)).RestoredTo);
        Assert.Equal(IncidentSeverity.High, (await ReadAsync<SecurityIncident>(incident.Id)).Severity);

        await AssertRefusedAsync("CK_BackupRun_KeepAs",
            new BackupRun { Kind = BackupKind.Full, StartedAt = _clock.Now, FileName = "no-retention.bak" });
    }

    [Fact]
    public async Task Inactive_reference_row_keeps_its_flag_and_gets_an_id_above_the_seed()
    {
        var type = new ApprovalType { Code = "OLD", Name = "Old type", IsActive = false };
        await SaveAsync(type);

        Assert.False((await ReadAsync<ApprovalType>(type.Id)).IsActive);
        Assert.True(type.Id >= 100_000);
    }

    [Fact]
    public async Task BR42_Protected_row_cannot_be_deleted_but_a_temporary_one_can()
    {
        var user = NewUser();
        await SaveAsync(user);
        _context.Remove(user);
        await Assert.ThrowsAsync<InvalidOperationException>(() => _context.SaveChangesAsync(Token));
        _context.ChangeTracker.Clear();

        var job = new BackgroundJob { JobType = "Cleanup" };
        await SaveAsync(job);
        _context.Remove(job);
        await _context.SaveChangesAsync(Token);
        Assert.False(await _context.BackgroundJobs.AnyAsync(j => j.Id == job.Id, Token));
    }

    private static UserAccount NewUser()
    {
        var name = Guid.NewGuid().ToString("N");
        return new UserAccount { UserName = name, DisplayName = name, Status = UserAccountStatus.Active, SecurityStamp = Guid.NewGuid() };
    }

    private ApprovalRecord NewApproval(string referenceNo) => new()
    {
        ReferenceNo = referenceNo, ApprovalTypeId = 1, ApprovingBodyId = 3, DecisionDate = _clock.Today, Subject = "Acting Registrar"
    };

    private AuditEntry NewAuditEntry() => new()
    {
        OccurredAt = _clock.Now, ModuleCode = "STU", Action = AuditAction.Updated, EntityName = "stu.Student", EntityKey = "25101001",
        Changes = { new AuditEntryChange { FieldName = "Status", OldValue = "Active", NewValue = "Suspended" } }
    };

    private Task<int> RoleIdAsync(string code) => _context.Roles.Where(r => r.Code == code).Select(r => r.Id).SingleAsync(Token);

    private async Task SaveAsync(object entity)
    {
        _context.Add(entity);
        await _context.SaveChangesAsync(Token);
        _context.ChangeTracker.Clear();
    }

    private Task<T> ReadAsync<T>(int id, Func<IQueryable<T>, IQueryable<T>>? shape = null)
        where T : EntityBase
    {
        var query = _context.Set<T>().AsNoTracking();
        return (shape is null ? query : shape(query)).SingleAsync(e => e.Id == id, Token);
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
