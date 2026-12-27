using UA.DataAccess.Implementation.Common;
using Microsoft.EntityFrameworkCore;
using UA.DataAccess.Data;
using UA.DataAccess.Tests.Common;
using UA.Entities.Academics;
using UA.Entities.Academics.Enums;
using UA.Entities.Administration;
using UA.Entities.Administration.Enums;
using UA.Entities.Examinations;
using UA.Entities.Examinations.Enums;
using UA.Framework.Security;

namespace UA.DataAccess.Tests.Academics;

/// <summary>
/// The migrated database matches docs/database/schema/03-academic-management.md (ACA1). Every test works in a transaction
/// that is rolled back, so the tests leave no rows behind.
/// </summary>
[Collection("Audit log")]
public sealed class Aca1Tests(SqlServerFixture fixture) : IAsyncLifetime
{
    private const int Cse = 1;
    private const int CseProgram = 1;
    private const int BbaProgram = 2;

    /// <summary>The seeded scheme IDs of CSE: (department - 1) * 5 + position of the course type.</summary>
    private const int CseTheoryScheme = 1;
    private const int CseSessionalScheme = 2;

    private readonly FixedClock _clock = new();
    private readonly FakeUser _currentUser = new();
    private UniversityAutomationDbContext _context = null!;

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public static TheoryData<string> Tables =>
    [
        "aca.Program", "aca.Course", "aca.CurriculumVersion", "aca.CurriculumCourse", "aca.CoursePrerequisite",
        "aca.ProgramObjective", "aca.ProgramOutcome", "aca.CourseOutcome", "aca.CourseOutcomeMap", "aca.CurriculumEquivalence",
        "aca.CourseEquivalence", "exm.MarkScheme", "exm.MarkSchemeVersion", "exm.MarkSchemeComponent", "aca.AcademicTerm",
        "aca.CalendarEvent", "aca.WeeklyHoliday", "aca.Batch", "aca.Section", "aca.Room", "aca.Offering"
    ];

    public async ValueTask InitializeAsync()
    {
        _context = fixture.CreateContext(_clock, _currentUser);
        await _context.Database.BeginTransactionAsync(Token);
    }

    public ValueTask DisposeAsync() => _context.DisposeAsync();

    [Theory]
    [MemberData(nameof(Tables))]
    public async Task Table_exists_with_its_primary_key(string table) =>
        Assert.Equal(1, await _context.Database.SqlQuery<int>(
            $"SELECT COUNT(*) AS Value FROM sys.key_constraints WHERE type = 'PK' AND parent_object_id = OBJECT_ID({table})").SingleAsync(Token));

    [Fact]
    public async Task FRACA01_Seed_has_one_active_program_per_department()
    {
        var programs = await _context.Programs.AsNoTracking().OrderBy(p => p.Id).ToListAsync(Token);

        Assert.Equal(["BSC-CSE", "BBA", "BSC-CIVIL", "BA-ENG"], programs.Select(p => p.Code));
        Assert.Equal([1, 2, 3, 4], programs.Select(p => p.DepartmentId));
        Assert.All(programs, p => Assert.True(p.IsActive));
    }

    [Fact]
    public async Task FRACA01_A_department_has_only_one_active_program() =>
        await AssertRefusedAsync("UX_Program_DepartmentId", new Program { DepartmentId = Cse, Code = "MSC-CSE", Name = "M.Sc. in CSE" });

    [Fact]
    public async Task BR13_BR14_BR15_Seed_has_a_scheme_of_100_marks_per_department_and_course_type()
    {
        var schemes = await _context.MarkSchemes.AsNoTracking()
            .Select(m => new { m.DepartmentId, m.CourseType, Marks = m.Versions.Single().Components.Sum(c => c.MaxMarks) })
            .ToListAsync(Token);

        Assert.Equal(20, schemes.Count);
        Assert.All(schemes, s => Assert.Equal(100m, s.Marks));
        Assert.Equal(4, schemes.Count(s => s.CourseType == CourseType.VivaVoce));
    }

    [Fact]
    public async Task BR13_Theory_has_attendance_10_continuous_assessment_30_and_final_60() =>
        Assert.Equal(
            [(MarkComponentType.Attendance, 10m), (MarkComponentType.ContinuousAssessment, 30m), (MarkComponentType.SemesterFinal, 60m)],
            (await _context.MarkSchemeComponents.AsNoTracking().Where(c => c.MarkSchemeVersionId == CseTheoryScheme)
                .OrderBy(c => c.SortOrder).ToListAsync(Token)).Select(c => (c.ComponentType, c.MaxMarks)));

    [Fact]
    public async Task BR14_Sessional_has_attendance_10_lab_40_final_lab_test_30_and_viva_20() =>
        Assert.Equal(
            [(MarkComponentType.Attendance, 10m), (MarkComponentType.LabPerformance, 40m), (MarkComponentType.FinalLabTest, 30m), (MarkComponentType.VivaVoce, 20m)],
            (await _context.MarkSchemeComponents.AsNoTracking().Where(c => c.MarkSchemeVersionId == CseSessionalScheme)
                .OrderBy(c => c.SortOrder).ToListAsync(Token)).Select(c => (c.ComponentType, c.MaxMarks)));

    [Fact]
    public async Task Seed_has_Friday_and_Saturday_as_weekly_holidays() =>
        Assert.Equal([DayOfWeek.Friday, DayOfWeek.Saturday],
            await _context.WeeklyHolidays.Where(h => h.EffectiveTo == null).Select(h => h.DayOfWeek).OrderBy(d => d).ToListAsync(Token));

    [Fact]
    public async Task BR43_The_coordinator_edits_equivalence_tables_and_the_chairman_approves_them()
    {
        Assert.Equal([Roles.DepartmentCoordinator], await AllowedRolesAsync(Permissions.EquivalenceEdit));
        Assert.Equal([Roles.DepartmentChairman], await AllowedRolesAsync(Permissions.EquivalenceApprove));
        Assert.Equal([Roles.Registrar], await AllowedRolesAsync(Permissions.CurriculumApprove));
    }

    [Fact]
    public async Task FRACA02_Curriculum_with_courses_and_a_prerequisite_round_trips()
    {
        var version = await NewDraftVersionAsync();
        var first = NewCurriculumCourse(version, await NewCourseAsync("CSE 1101"), 1);
        var second = NewCurriculumCourse(version, await NewCourseAsync("CSE 1201"), 2);
        second.Prerequisites.Add(new CoursePrerequisite { RequiredCurriculumCourse = first });
        version.Courses.Add(first);
        version.Courses.Add(second);
        await SaveAsync(version);

        var saved = await _context.CurriculumVersions.AsNoTracking().Include(v => v.Courses).ThenInclude(c => c.Prerequisites)
            .SingleAsync(v => v.Id == version.Id, Token);
        Assert.Equal(CurriculumStatus.Draft, saved.Status);
        Assert.Equal(3.0m, saved.Courses.First().Credits);
        Assert.Single(saved.Courses.Single(c => c.SemesterNo == 2).Prerequisites);
    }

    [Fact]
    public async Task BR07_A_course_takes_the_type_of_its_mark_scheme()
    {
        var version = await NewDraftVersionAsync();
        await SaveAsync(version);
        var course = NewCurriculumCourse(version, await NewCourseAsync("CSE 1102"), 1);
        course.CurriculumVersion = null!;
        course.CurriculumVersionId = version.Id;
        course.CourseType = CourseType.Sessional;

        await AssertRefusedAsync("FK_CurriculumCourse_MarkScheme", course);
    }

    [Fact]
    public async Task FRACA02_An_approved_version_needs_its_approval_record()
    {
        var version = await NewDraftVersionAsync();
        version.Status = CurriculumStatus.Approved;

        await AssertRefusedAsync("CK_CurriculumVersion_Approved", version);
    }

    /// <summary>Two rows exchange a value of the unique index in one save; the order of their IDs must not matter.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task FRSEC14_An_imported_version_takes_its_place_between_two_approved_ones(bool isDraftOlder)
    {
        var approval = NewApproval($"AC-CUR-2027-09{(isDraftOlder ? 1 : 2)}1");
        var oldest = await NewDraftVersionAsync();
        (oldest.EffectiveFromYear, oldest.Status, oldest.ApprovalRecord) = (2001, CurriculumStatus.Approved, approval);
        await SaveAsync(oldest);
        var draft = await NewDraftVersionAsync(1);
        draft.EffectiveFromYear = 2002;
        if (isDraftOlder)
            await SaveAsync(draft);
        var newest = await NewDraftVersionAsync(isDraftOlder ? 1 : 2);
        (newest.EffectiveFromYear, newest.Status, newest.ApprovalRecordId, newest.SupersedesId) =
            (2003, CurriculumStatus.Approved, approval.Id, oldest.Id);
        await SaveAsync(newest);
        if (!isDraftOlder)
            await SaveAsync(draft);

        var loaded = await _context.CurriculumVersions.SingleAsync(v => v.Id == draft.Id, Token);
        (loaded.Status, loaded.ApprovalRecordId, loaded.SupersedesId) = (CurriculumStatus.Approved, approval.Id, oldest.Id);
        (await _context.CurriculumVersions.SingleAsync(v => v.Id == newest.Id, Token)).SupersedesId = draft.Id;
        await _context.SaveChangesAsync(Token);

        Assert.Equal(draft.Id, await _context.CurriculumVersions.Where(v => v.Id == newest.Id).Select(v => v.SupersedesId).SingleAsync(Token));
    }

    [Fact]
    public async Task SR12_An_imported_curriculum_is_saved_whole_or_not_at_all()
    {
        var import = new ImportBatch
        {
            ImportType = ImportType.Curriculum, Status = ImportStatus.Validated, TotalRows = 2,
            SourceDocument = new UploadedDocument
            {
                DocumentCategoryId = await _context.Set<DocumentCategory>().Where(c => c.Code == "ImportFile").Select(c => c.Id).SingleAsync(Token),
                ContentType = "text/csv", FileName = "curricula.csv", StorageKey = Guid.NewGuid().ToString("N"), SizeBytes = 1, Sha256 = new string('0', 64)
            }
        };
        _context.Add(import);
        await _context.SaveChangesAsync(Token);

        // One save with new courses, their lines and a link between two new lines, as the import makes them.
        async Task RunAsync(short year, string firstCode, string secondCode)
        {
            var version = await NewDraftVersionAsync(year - 2000);
            (version.EffectiveFromYear, version.ImportBatch) = (year, import);
            var (firstCourse, secondCourse) = (new Course { DepartmentId = Cse, Code = firstCode }, new Course { DepartmentId = Cse, Code = secondCode });
            var first = NewCurriculumCourse(version, firstCourse, 1);
            var second = NewCurriculumCourse(version, secondCourse, 2);
            (first.Course, second.Course) = (firstCourse, secondCourse);
            second.Prerequisites.Add(new CoursePrerequisite { CurriculumCourse = second, RequiredCurriculumCourse = first });
            version.Courses.Add(first);
            version.Courses.Add(second);
            _context.Add(version);
            (import.Status, import.ImportedAt) = (ImportStatus.Imported, _clock.Now);
            await _context.SaveChangesAsync(Token);
        }

        await Assert.ThrowsAsync<DbUpdateException>(() => RunAsync(2001, "IMP 1101", "IMP 1101")); // the last row breaks a unique index
        _context.ChangeTracker.Clear();
        Assert.False(await _context.CurriculumVersions.AnyAsync(v => v.ImportBatchId == import.Id, Token));
        Assert.False(await _context.Courses.AnyAsync(c => c.Code == "IMP 1101", Token));
        import = await _context.Set<ImportBatch>().SingleAsync(i => i.Id == import.Id, Token);
        Assert.Equal(ImportStatus.Validated, import.Status);

        await RunAsync(2002, "IMP 1101", "IMP 1201");
        _context.ChangeTracker.Clear();
        var saved = await _context.CurriculumVersions.Include(v => v.Courses).ThenInclude(c => c.Prerequisites).SingleAsync(v => v.ImportBatchId == import.Id, Token);
        Assert.Equal(2, saved.Courses.Count);
        Assert.Equal(saved.Courses.Single(c => c.SemesterNo == 1).Id, saved.Courses.Single(c => c.SemesterNo == 2).Prerequisites.Single().RequiredCurriculumCourseId);
    }

    [Fact]
    public async Task BR42_A_draft_line_can_be_removed_but_not_once_the_version_is_approved()
    {
        var version = await NewDraftVersionAsync();
        var line = NewCurriculumCourse(version, await NewCourseAsync("CSE 1103"), 1);
        version.Courses.Add(line);
        version.Courses.Add(NewCurriculumCourse(version, await NewCourseAsync("CSE 1104"), 1));
        await SaveAsync(version);

        _context.Remove(await _context.CurriculumCourses.SingleAsync(c => c.Id == line.Id, Token));
        await _context.SaveChangesAsync(Token);
        _context.ChangeTracker.Clear();

        var approved = await _context.CurriculumVersions.Include(v => v.Courses).SingleAsync(v => v.Id == version.Id, Token);
        approved.Status = CurriculumStatus.Approved;
        approved.ApprovalRecord = NewApproval("AC-CUR-2027-0001");
        await _context.SaveChangesAsync(Token);
        _context.Remove(approved.Courses.Single());
        await Assert.ThrowsAsync<InvalidOperationException>(() => _context.SaveChangesAsync(Token));
        _context.ChangeTracker.Clear();

        _context.Remove(await _context.CurriculumVersions.SingleAsync(v => v.Id == version.Id, Token));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _context.SaveChangesAsync(Token));
    }

    [Fact]
    public async Task BR43_Whoever_entered_an_equivalence_table_cannot_approve_it()
    {
        var (oldVersion, newVersion) = (await NewDraftVersionAsync(), await NewDraftVersionAsync(2));
        _context.AddRange(oldVersion, newVersion);
        var author = new UserAccount { UserName = "coordinator", DisplayName = "Coordinator", Status = UserAccountStatus.Active, SecurityStamp = Guid.NewGuid() };
        await SaveAsync(author);
        _currentUser.UserId = author.Id;

        await AssertRefusedAsync("CK_CurriculumEquivalence_NotOwnApproval", new CurriculumEquivalence
        {
            OldCurriculumVersionId = oldVersion.Id, NewCurriculumVersionId = newVersion.Id, VersionNo = 1, Status = EquivalenceStatus.Approved,
            ApprovalRecord = NewApproval("CHR-EQV-2027-0001"), ApprovedBy = author.Id, ApprovedAt = _clock.Now
        });
    }

    [Fact]
    public async Task BR03_Batch_with_sections_and_an_offering_round_trips()
    {
        var version = await NewDraftVersionAsync();
        var course = NewCurriculumCourse(version, await NewCourseAsync("CSE 1105"), 1);
        version.Courses.Add(course);
        var batch = new Batch { ProgramId = CseProgram, AdmissionYear = 2027, CurriculumVersion = version, Seats = 120 };
        var section = new Section { Name = "A", Capacity = 40, RollFrom = 1, RollTo = 40 };
        batch.Sections.Add(section);
        batch.Sections.Add(new Section { Name = "B", Capacity = 40, RollFrom = 41, RollTo = 80 });
        var term = new AcademicTerm { CalendarYear = 2027, SemesterNo = 1 };
        _context.Add(new Offering { AcademicTerm = term, Section = section, CurriculumCourse = course, MarkSchemeVersionId = CseTheoryScheme });
        await SaveAsync(batch);

        var saved = await _context.Batches.AsNoTracking().Include(b => b.Sections).SingleAsync(b => b.Id == batch.Id, Token);
        Assert.Equal(1, saved.IntakeNo);
        Assert.Equal(["A", "B"], saved.Sections.Select(s => s.Name).Order());
        Assert.Equal(OfferingStatus.Active, (await _context.Offerings.AsNoTracking().SingleAsync(o => o.SectionId == section.Id, Token)).Status);
    }

    [Fact]
    public async Task FRACA06_A_batch_follows_only_a_curriculum_of_its_own_program()
    {
        var version = await NewDraftVersionAsync();
        await SaveAsync(version);

        await AssertRefusedAsync("FK_Batch_CurriculumVersion",
            new Batch { ProgramId = BbaProgram, AdmissionYear = 2027, CurriculumVersionId = version.Id, Seats = 120 });
    }

    [Fact]
    public async Task BR03_Two_batches_of_the_same_intake_are_refused()
    {
        var version = await NewDraftVersionAsync();
        _context.Add(new Batch { ProgramId = CseProgram, AdmissionYear = 2027, CurriculumVersion = version, Seats = 120 });
        await _context.SaveChangesAsync(Token);

        await AssertRefusedAsync("UX_Batch_ProgramId_AdmissionYear_IntakeNo",
            new Batch { ProgramId = CseProgram, AdmissionYear = 2027, CurriculumVersionId = version.Id, Seats = 100 });
    }

    [Theory]
    [InlineData(CalendarEventType.LastRegistrationDay, 0, null, null)]
    [InlineData(CalendarEventType.LastRegistrationDay, 1, null, "CK_CalendarEvent_SingleDay")]
    [InlineData(CalendarEventType.Holiday, 0, null, "CK_CalendarEvent_Title")]
    [InlineData(CalendarEventType.Holiday, 2, "Victory Day", null)]
    [InlineData(CalendarEventType.Registration, -1, null, "CK_CalendarEvent_EndDate")]
    public async Task FRACA05_Calendar_dates_follow_their_type(CalendarEventType type, int extraDays, string? title, string? refusedBy)
    {
        var term = new AcademicTerm { CalendarYear = 2027, SemesterNo = 1 };
        var start = new DateOnly(2027, 1, 20);
        term.Events.Add(new CalendarEvent { EventType = type, StartDate = start, EndDate = start.AddDays(extraDays), Title = title });

        if (refusedBy is null)
            await SaveAsync(term);
        else
            await AssertRefusedAsync(refusedBy, term);
    }

    [Fact]
    public async Task FRACA10_An_examination_hall_of_more_than_255_seats_is_saved_and_a_hall_needs_its_seat_grid()
    {
        await SaveAsync(new Room { Building = "Academic Building 1", Name = "Hall 1", RoomType = RoomType.ExaminationHall, Capacity = 400, SeatRows = 20, SeatColumns = 20 });

        await AssertRefusedAsync("CK_Room_Hall",
            new Room { Building = "Academic Building 1", Name = "Hall 2", RoomType = RoomType.ExaminationHall, Capacity = 60 });
    }

    [Fact]
    public async Task SR03_A_mark_scheme_version_starts_on_1_January_or_1_July() =>
        await AssertRefusedAsync("CK_MarkSchemeVersion_EffectiveFrom",
            new MarkSchemeVersion { MarkSchemeId = CseTheoryScheme, VersionNo = 2, EffectiveFrom = new DateOnly(2027, 3, 1) });

    [Fact]
    public async Task FRACA02_A_draft_line_is_removed_through_its_repository_and_only_the_touched_version_changes()
    {
        var version = await NewDraftVersionAsync();
        var removed = NewCurriculumCourse(version, await NewCourseAsync("CSE 1105"), 1);
        var kept = NewCurriculumCourse(version, await NewCourseAsync("CSE 1106"), 1);
        version.Courses.Add(removed);
        version.Courses.Add(kept);
        await SaveAsync(version);

        var loaded = await _context.CurriculumVersions.SingleAsync(v => v.Id == version.Id, Token);
        var before = loaded.RowVersion;
        await _context.CurriculumCourses.Where(c => c.CurriculumVersionId == version.Id).ToListAsync(Token);
        new DraftLineRepository<CurriculumCourse>(_context).Remove(_context.CurriculumCourses.Local.Single(c => c.Id == removed.Id));
        new Repository<CurriculumVersion>(_context).Update(loaded);
        await _context.SaveChangesAsync(Token);
        _context.ChangeTracker.Clear();

        var lines = await _context.CurriculumCourses.AsNoTracking().Where(c => c.CurriculumVersionId == version.Id).ToListAsync(Token);
        Assert.Equal(kept.Id, Assert.Single(lines).Id);
        Assert.Null(lines[0].UpdatedAt);
        var after = await _context.CurriculumVersions.AsNoTracking().SingleAsync(v => v.Id == version.Id, Token);
        Assert.NotEqual(before, after.RowVersion);
        Assert.NotNull(after.UpdatedAt);
    }

    [Fact]
    public async Task FRACA03_Outcomes_round_trip_are_audited_and_leave_only_a_draft()
    {
        var version = await NewDraftVersionAsync();
        var course = NewCurriculumCourse(version, await NewCourseAsync("CSE 1107"), 1);
        version.Courses.Add(course);
        var programOutcome = new ProgramOutcome { CurriculumVersion = version, OutcomeNo = 1, Title = "প্রকৌশল জ্ঞান" };
        var courseOutcome = new CourseOutcome { CurriculumCourse = course, OutcomeNo = 1, Description = "Explain pointers" };
        var map = new CourseOutcomeMap { CourseOutcome = courseOutcome, ProgramOutcome = programOutcome, Strength = 3 };
        _context.AddRange(new ProgramObjective { CurriculumVersion = version, ObjectiveNo = 1, Description = "Lead" }, programOutcome, map);
        await SaveAsync(version);

        var saved = await _context.Set<CourseOutcomeMap>().Include(m => m.CourseOutcome).Include(m => m.ProgramOutcome).SingleAsync(m => m.Id == map.Id, Token);
        Assert.Equal(((byte)3, "প্রকৌশল জ্ঞান", true), (saved.Strength, saved.ProgramOutcome.Title, saved.IsActive));
        var courseOutcomeKey = courseOutcome.Id.ToString(System.Globalization.CultureInfo.InvariantCulture);
        Assert.True(await _context.Set<AuditEntry>().AnyAsync(e => e.EntityName == "aca.CourseOutcomeMap"
            && e.Changes.Any(c => c.FieldName == nameof(CourseOutcomeMap.CourseOutcomeId) && c.NewValue == courseOutcomeKey), Token));

        _context.RemoveRange(saved, saved.CourseOutcome);
        await _context.SaveChangesAsync(Token);
        _context.ChangeTracker.Clear();

        var approved = await _context.CurriculumVersions.SingleAsync(v => v.Id == version.Id, Token);
        approved.Status = CurriculumStatus.Approved;
        approved.ApprovalRecord = NewApproval("AC-CUR-2027-0003");
        await _context.SaveChangesAsync(Token);
        _context.Remove(await _context.Set<ProgramOutcome>().SingleAsync(o => o.Id == programOutcome.Id, Token));
        await Assert.ThrowsAsync<InvalidOperationException>(() => _context.SaveChangesAsync(Token));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(4)]
    public async Task FRACA03_The_strength_of_a_mapping_is_1_to_3(byte strength)
    {
        var version = await NewDraftVersionAsync();
        var course = NewCurriculumCourse(version, await NewCourseAsync("CSE 1108"), 1);
        var programOutcome = new ProgramOutcome { CurriculumVersion = version, OutcomeNo = 1, Title = "Knowledge" };
        var courseOutcome = new CourseOutcome { CurriculumCourse = course, OutcomeNo = 1, Description = "Explain" };
        _context.AddRange(programOutcome, courseOutcome);
        await _context.SaveChangesAsync(Token);
        _context.ChangeTracker.Clear();

        await AssertRefusedAsync("CK_CourseOutcomeMap_Strength",
            new CourseOutcomeMap { CourseOutcomeId = courseOutcome.Id, ProgramOutcomeId = programOutcome.Id, Strength = strength });
    }

    private Task<List<string>> AllowedRolesAsync(string permission) => _context.RolePermissions
        .Where(p => p.Permission.Code == permission && p.IsAllowed).Select(p => p.Role.Code).OrderBy(c => c).ToListAsync(Token);

    private async Task<CurriculumVersion> NewDraftVersionAsync(int versionNo = 1)
    {
        var next = await _context.CurriculumVersions.Where(v => v.ProgramId == CseProgram).MaxAsync(v => (int?)v.VersionNo, Token) ?? 0;
        return new CurriculumVersion { ProgramId = CseProgram, VersionNo = next + versionNo, EffectiveFromYear = 2027 };
    }

    private async Task<Course> NewCourseAsync(string code)
    {
        var course = new Course { DepartmentId = Cse, Code = code };
        _context.Add(course);
        await _context.SaveChangesAsync(Token);
        return course;
    }

    private static CurriculumCourse NewCurriculumCourse(CurriculumVersion version, Course course, byte semesterNo) => new()
    {
        CurriculumVersion = version, CourseId = course.Id, YearNo = 1, SemesterNo = semesterNo, Title = "Structured Programming",
        Credits = 3.0m, CourseType = CourseType.Theory, MarkSchemeId = CseTheoryScheme
    };

    private ApprovalRecord NewApproval(string referenceNo) => new()
    {
        ReferenceNo = referenceNo, ApprovalTypeId = 1, ApprovingBodyId = 2, DecisionDate = _clock.Today, Subject = "Curriculum",
        Scope = ApprovalScope.University
    };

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
