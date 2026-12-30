using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Conventions;
using UA.Entities.Academics;
using UA.Entities.Administration;
using UA.Entities.Common;
using UA.Entities.Examinations;
using UA.Entities.Faculty;
using UA.Entities.Finance;
using UA.Entities.Students;
using FacultyMember = UA.Entities.Faculty.Faculty;

namespace UA.DataAccess.Data;

public class UniversityAutomationDbContext(DbContextOptions<UniversityAutomationDbContext> options) : DbContext(options)
{
    // SEC1
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<UserRole> UserRoles => Set<UserRole>();
    public DbSet<Permission> Permissions => Set<Permission>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<ActingAppointment> ActingAppointments => Set<ActingAppointment>();
    public DbSet<VerificationToken> VerificationTokens => Set<VerificationToken>();
    public DbSet<ApprovingBody> ApprovingBodies => Set<ApprovingBody>();
    public DbSet<ApprovalType> ApprovalTypes => Set<ApprovalType>();
    public DbSet<ApprovalRecord> ApprovalRecords => Set<ApprovalRecord>();
    public DbSet<ApprovalRecordDepartment> ApprovalRecordDepartments => Set<ApprovalRecordDepartment>();
    public DbSet<ApprovalRecordRole> ApprovalRecordRoles => Set<ApprovalRecordRole>();
    public DbSet<AppointingAuthority> AppointingAuthorities => Set<AppointingAuthority>();
    public DbSet<AppointingAuthorityChange> AppointingAuthorityChanges => Set<AppointingAuthorityChange>();
    public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();
    public DbSet<AuditEntryChange> AuditEntryChanges => Set<AuditEntryChange>();
    public DbSet<SecurityIncident> SecurityIncidents => Set<SecurityIncident>();
    public DbSet<ConfigurationParameter> ConfigurationParameters => Set<ConfigurationParameter>();
    public DbSet<ConfigurationParameterValue> ConfigurationParameterValues => Set<ConfigurationParameterValue>();
    public DbSet<Notice> Notices => Set<Notice>();
    public DbSet<NoticeVersion> NoticeVersions => Set<NoticeVersion>();
    public DbSet<NotificationEvent> NotificationEvents => Set<NotificationEvent>();
    public DbSet<NotificationTemplate> NotificationTemplates => Set<NotificationTemplate>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<NotificationDelivery> NotificationDeliveries => Set<NotificationDelivery>();
    public DbSet<BackgroundJob> BackgroundJobs => Set<BackgroundJob>();
    public DbSet<ImportBatch> ImportBatches => Set<ImportBatch>();
    public DbSet<ImportError> ImportErrors => Set<ImportError>();
    public DbSet<BackupRun> BackupRuns => Set<BackupRun>();
    public DbSet<RestoreRun> RestoreRuns => Set<RestoreRun>();
    public DbSet<DocumentCategory> DocumentCategories => Set<DocumentCategory>();
    public DbSet<DocumentCategoryFileType> DocumentCategoryFileTypes => Set<DocumentCategoryFileType>();
    public DbSet<UploadedDocument> UploadedDocuments => Set<UploadedDocument>();

    // ACA1
    public DbSet<Program> Programs => Set<Program>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<CurriculumVersion> CurriculumVersions => Set<CurriculumVersion>();
    public DbSet<CurriculumCourse> CurriculumCourses => Set<CurriculumCourse>();
    public DbSet<CoursePrerequisite> CoursePrerequisites => Set<CoursePrerequisite>();
    public DbSet<ProgramObjective> ProgramObjectives => Set<ProgramObjective>();
    public DbSet<ProgramOutcome> ProgramOutcomes => Set<ProgramOutcome>();
    public DbSet<CourseOutcome> CourseOutcomes => Set<CourseOutcome>();
    public DbSet<CourseOutcomeMap> CourseOutcomeMaps => Set<CourseOutcomeMap>();
    public DbSet<CurriculumEquivalence> CurriculumEquivalences => Set<CurriculumEquivalence>();
    public DbSet<CourseEquivalence> CourseEquivalences => Set<CourseEquivalence>();
    public DbSet<MarkScheme> MarkSchemes => Set<MarkScheme>();
    public DbSet<MarkSchemeVersion> MarkSchemeVersions => Set<MarkSchemeVersion>();
    public DbSet<MarkSchemeComponent> MarkSchemeComponents => Set<MarkSchemeComponent>();
    public DbSet<AcademicTerm> AcademicTerms => Set<AcademicTerm>();
    public DbSet<CalendarEvent> CalendarEvents => Set<CalendarEvent>();
    public DbSet<WeeklyHoliday> WeeklyHolidays => Set<WeeklyHoliday>();
    public DbSet<Batch> Batches => Set<Batch>();
    public DbSet<Section> Sections => Set<Section>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Offering> Offerings => Set<Offering>();

    // ACA2
    public DbSet<Registration> Registrations => Set<Registration>();
    public DbSet<RegistrationCourse> RegistrationCourses => Set<RegistrationCourse>();
    public DbSet<ClassPeriodSet> ClassPeriodSets => Set<ClassPeriodSet>();
    public DbSet<ClassPeriod> ClassPeriods => Set<ClassPeriod>();
    public DbSet<ClassRoutine> ClassRoutines => Set<ClassRoutine>();
    public DbSet<RoutineSlot> RoutineSlots => Set<RoutineSlot>();
    public DbSet<ClassSession> ClassSessions => Set<ClassSession>();
    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
    public DbSet<ClassSessionCorrection> ClassSessionCorrections => Set<ClassSessionCorrection>();
    public DbSet<ExcusedAbsence> ExcusedAbsences => Set<ExcusedAbsence>();
    public DbSet<AttendanceScale> AttendanceScales => Set<AttendanceScale>();
    public DbSet<AttendanceScaleBand> AttendanceScaleBands => Set<AttendanceScaleBand>();
    public DbSet<AttendanceStanding> AttendanceStandings => Set<AttendanceStanding>();
    public DbSet<CourseAttendance> CourseAttendances => Set<CourseAttendance>();

    // FAC1
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<EmployeeStatusHistory> EmployeeStatusHistories => Set<EmployeeStatusHistory>();
    public DbSet<FacultyMember> Faculties => Set<FacultyMember>();
    public DbSet<FacultyQualification> FacultyQualifications => Set<FacultyQualification>();
    public DbSet<Office> Offices => Set<Office>();
    public DbSet<Staff> Staff => Set<Staff>();
    public DbSet<ExternalExaminer> ExternalExaminers => Set<ExternalExaminer>();

    // FAC2
    public DbSet<OfferingTeacher> OfferingTeachers => Set<OfferingTeacher>();
    public DbSet<OfferingTeacherDuty> OfferingTeacherDuties => Set<OfferingTeacherDuty>();
    public DbSet<MentorAssignment> MentorAssignments => Set<MentorAssignment>();

    // STU1
    public DbSet<Student> Students => Set<Student>();
    public DbSet<StudentStatusHistory> StudentStatusHistories => Set<StudentStatusHistory>();
    public DbSet<StudentPlacement> StudentPlacements => Set<StudentPlacement>();
    public DbSet<StudentPriorExam> StudentPriorExams => Set<StudentPriorExam>();
    public DbSet<StudentPriorExamSubject> StudentPriorExamSubjects => Set<StudentPriorExamSubject>();
    public DbSet<StudentDocument> StudentDocuments => Set<StudentDocument>();
    public DbSet<StudentRecordChange> StudentRecordChanges => Set<StudentRecordChange>();

    // FIN1
    public DbSet<FeeType> FeeTypes => Set<FeeType>();
    public DbSet<FeeRate> FeeRates => Set<FeeRate>();
    public DbSet<LedgerAccount> LedgerAccounts => Set<LedgerAccount>();
    public DbSet<Due> Dues => Set<Due>();
    public DbSet<DueLine> DueLines => Set<DueLine>();
    public DbSet<Waiver> Waivers => Set<Waiver>();
    public DbSet<GatewayPayment> GatewayPayments => Set<GatewayPayment>();
    public DbSet<GatewayPaymentDue> GatewayPaymentDues => Set<GatewayPaymentDue>();
    public DbSet<GatewayCallback> GatewayCallbacks => Set<GatewayCallback>();
    public DbSet<GatewaySettlementLine> GatewaySettlementLines => Set<GatewaySettlementLine>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<PaymentAllocation> PaymentAllocations => Set<PaymentAllocation>();
    public DbSet<Receipt> Receipts => Set<Receipt>();
    public DbSet<ReceiptLine> ReceiptLines => Set<ReceiptLine>();
    public DbSet<Refund> Refunds => Set<Refund>();
    public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();

    // EXM1
    public DbSet<GradingScale> GradingScales => Set<GradingScale>();
    public DbSet<GradingScaleGrade> GradingScaleGrades => Set<GradingScaleGrade>();
    public DbSet<ExamEvent> ExamEvents => Set<ExamEvent>();
    public DbSet<ExamCommittee> ExamCommittees => Set<ExamCommittee>();
    public DbSet<ExamCommitteeMember> ExamCommitteeMembers => Set<ExamCommitteeMember>();
    public DbSet<ExamCourse> ExamCourses => Set<ExamCourse>();
    public DbSet<ExamDuty> ExamDuties => Set<ExamDuty>();
    public DbSet<ExamEntryForm> ExamEntryForms => Set<ExamEntryForm>();
    public DbSet<ExamEntryCourse> ExamEntryCourses => Set<ExamEntryCourse>();
    public DbSet<ExamBar> ExamBars => Set<ExamBar>();
    public DbSet<AdmitCard> AdmitCards => Set<AdmitCard>();
    public DbSet<ExamSlot> ExamSlots => Set<ExamSlot>();
    public DbSet<ExamSitting> ExamSittings => Set<ExamSitting>();
    public DbSet<ExamHall> ExamHalls => Set<ExamHall>();
    public DbSet<SeatAllocation> SeatAllocations => Set<SeatAllocation>();
    public DbSet<InvigilationDuty> InvigilationDuties => Set<InvigilationDuty>();
    public DbSet<InCourseAssessment> InCourseAssessments => Set<InCourseAssessment>();
    public DbSet<InCourseMark> InCourseMarks => Set<InCourseMark>();
    public DbSet<MakeUpTest> MakeUpTests => Set<MakeUpTest>();
    public DbSet<ExaminerMark> ExaminerMarks => Set<ExaminerMark>();
    public DbSet<ThirdExaminerCase> ThirdExaminerCases => Set<ThirdExaminerCase>();
    public DbSet<StudentWorkDuty> StudentWorkDuties => Set<StudentWorkDuty>();
    public DbSet<StudentWorkMark> StudentWorkMarks => Set<StudentWorkMark>();
    public DbSet<ResultSheet> ResultSheets => Set<ResultSheet>();
    public DbSet<TabulationCheck> TabulationChecks => Set<TabulationCheck>();
    public DbSet<MarkQuery> MarkQueries => Set<MarkQuery>();
    public DbSet<CourseResult> CourseResults => Set<CourseResult>();
    public DbSet<CourseResultComponent> CourseResultComponents => Set<CourseResultComponent>();
    public DbSet<SemesterResult> SemesterResults => Set<SemesterResult>();
    public DbSet<CgpaDifference> CgpaDifferences => Set<CgpaDifference>();
    public DbSet<UnfairMeansCase> UnfairMeansCases => Set<UnfairMeansCase>();
    public DbSet<RescrutinyRequest> RescrutinyRequests => Set<RescrutinyRequest>();
    public DbSet<IssuedDocument> IssuedDocuments => Set<IssuedDocument>();
    public DbSet<OutcomeItem> OutcomeItems => Set<OutcomeItem>();
    public DbSet<OutcomeItemMark> OutcomeItemMarks => Set<OutcomeItemMark>();
    public DbSet<OutcomeAttainment> OutcomeAttainments => Set<OutcomeAttainment>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(30);
        configurationBuilder.Properties<DateTimeOffset>().HavePrecision(0);

        // Each configuration names its own indexes, as the approved design does. Without this, EF Core would also
        // index CreatedBy and UpdatedBy, which the design leaves out.
        configurationBuilder.Conventions.Remove<ForeignKeyIndexConvention>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(UniversityAutomationDbContext).Assembly);

        foreach (var entity in modelBuilder.Model.GetEntityTypes().ToList())
        {
            if (entity.ClrType.IsAssignableTo(typeof(IAuditable)))
                AddAuditForeignKeys(modelBuilder, entity.ClrType);
            ApplyNames(entity);
        }
    }

    private static void AddAuditForeignKeys(ModelBuilder modelBuilder, Type entityType)
    {
        foreach (var column in new[] { nameof(IAuditable.CreatedBy), nameof(IAuditable.UpdatedBy) })
        {
            modelBuilder.Entity(entityType).HasOne(typeof(UserAccount)).WithMany().HasForeignKey(column)
                .OnDelete(DeleteBehavior.NoAction);
        }
    }

    /// <summary>Constraint names of docs/database/schema.md: FK_Table_Referenced, plus the column when its name says more.</summary>
    private static void ApplyNames(IMutableEntityType entity)
    {
        var table = entity.GetTableName();
        foreach (var foreignKey in entity.GetForeignKeys())
        {
            var referenced = foreignKey.PrincipalEntityType.GetTableName();
            var name = $"FK_{table}_{referenced}";
            if (foreignKey.Properties is [var column] && column.Name != referenced + "Id")
                name += "_" + column.Name;
            foreignKey.SetConstraintName(name);
        }

        foreach (var index in entity.GetIndexes().Where(index => index.IsUnique && index.Name is null))
            index.SetDatabaseName($"UX_{table}_{string.Join('_', index.Properties.Select(property => property.Name))}");
    }
}
