using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace UA.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class EXM1_ExaminationResults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_CalendarEvent_EventType",
                schema: "aca",
                table: "CalendarEvent");

            migrationBuilder.CreateTable(
                name: "ExamCommittee",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BatchId = table.Column<int>(type: "int", nullable: false),
                    AcademicTermId = table.Column<int>(type: "int", nullable: false),
                    ApprovalRecordId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamCommittee", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExamCommittee_AcademicTerm",
                        column: x => x.AcademicTermId,
                        principalSchema: "aca",
                        principalTable: "AcademicTerm",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamCommittee_ApprovalRecord",
                        column: x => x.ApprovalRecordId,
                        principalSchema: "sec",
                        principalTable: "ApprovalRecord",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamCommittee_Batch",
                        column: x => x.BatchId,
                        principalSchema: "aca",
                        principalTable: "Batch",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamCommittee_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamCommittee_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ExamEvent",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AcademicTermId = table.Column<int>(type: "int", nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    RoutinePublishedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    SeatPlanPublishedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    CancelledAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    CancellationReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamEvent", x => x.Id);
                    table.CheckConstraint("CK_ExamEvent_Cancelled", "([CancelledAt] IS NULL AND [CancellationReason] IS NULL) OR ([CancelledAt] IS NOT NULL AND [CancellationReason] IS NOT NULL)");
                    table.CheckConstraint("CK_ExamEvent_EventType", "[EventType] IN (N'SemesterFinal', N'Special')");
                    table.ForeignKey(
                        name: "FK_ExamEvent_AcademicTerm",
                        column: x => x.AcademicTermId,
                        principalSchema: "aca",
                        principalTable: "AcademicTerm",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamEvent_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamEvent_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "GradingScale",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "100000, 1"),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    VersionNo = table.Column<int>(type: "int", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    SupersedesId = table.Column<int>(type: "int", nullable: true),
                    IsCurrent = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    ApprovalRecordId = table.Column<int>(type: "int", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GradingScale", x => x.Id);
                    table.CheckConstraint("CK_GradingScale_EffectiveFrom", "DAY([EffectiveFrom]) = 1 AND MONTH([EffectiveFrom]) IN (1, 7)");
                    table.CheckConstraint("CK_GradingScale_VersionNo", "[VersionNo] >= 1");
                    table.ForeignKey(
                        name: "FK_GradingScale_ApprovalRecord",
                        column: x => x.ApprovalRecordId,
                        principalSchema: "sec",
                        principalTable: "ApprovalRecord",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_GradingScale_Department",
                        column: x => x.DepartmentId,
                        principalSchema: "aca",
                        principalTable: "Department",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_GradingScale_GradingScale_SupersedesId",
                        column: x => x.SupersedesId,
                        principalSchema: "exm",
                        principalTable: "GradingScale",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_GradingScale_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_GradingScale_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "InCourseAssessment",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OfferingId = table.Column<int>(type: "int", nullable: false),
                    ComponentType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    AssessmentNo = table.Column<byte>(type: "tinyint", nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    HeldOn = table.Column<DateOnly>(type: "date", nullable: true),
                    MaxMarks = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    CancelledAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InCourseAssessment", x => x.Id);
                    table.UniqueConstraint("UX_InCourseAssessment_Id_OfferingId", x => new { x.Id, x.OfferingId });
                    table.CheckConstraint("CK_InCourseAssessment_AssessmentNo", "[AssessmentNo] >= 1");
                    table.CheckConstraint("CK_InCourseAssessment_ComponentType", "[ComponentType] IN (N'ContinuousAssessment', N'LabPerformance', N'FinalLabTest', N'VivaVoce', N'Report', N'Presentation')");
                    table.CheckConstraint("CK_InCourseAssessment_Kind", "[Kind] IN (N'ClassTest', N'MidSemesterTest', N'Assignment', N'WholeComponent')");
                    table.CheckConstraint("CK_InCourseAssessment_KindOfComponent", "([Kind] = N'WholeComponent' AND [ComponentType] <> N'ContinuousAssessment') OR ([Kind] <> N'WholeComponent' AND [ComponentType] = N'ContinuousAssessment')");
                    table.CheckConstraint("CK_InCourseAssessment_MaxMarks", "[MaxMarks] > 0 AND [MaxMarks] <= 100");
                    table.ForeignKey(
                        name: "FK_InCourseAssessment_Offering",
                        column: x => x.OfferingId,
                        principalSchema: "aca",
                        principalTable: "Offering",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_InCourseAssessment_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_InCourseAssessment_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "OutcomeAttainment",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OfferingId = table.Column<int>(type: "int", nullable: false),
                    CourseOutcomeId = table.Column<int>(type: "int", nullable: false),
                    TargetPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    StudentsCounted = table.Column<int>(type: "int", nullable: false),
                    StudentsReached = table.Column<int>(type: "int", nullable: false),
                    ComputedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OutcomeAttainment", x => x.Id);
                    table.CheckConstraint("CK_OutcomeAttainment_Students", "[StudentsReached] BETWEEN 0 AND [StudentsCounted]");
                    table.CheckConstraint("CK_OutcomeAttainment_Target", "[TargetPercent] BETWEEN 0 AND 100");
                    table.ForeignKey(
                        name: "FK_OutcomeAttainment_CourseOutcome",
                        column: x => x.CourseOutcomeId,
                        principalSchema: "aca",
                        principalTable: "CourseOutcome",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_OutcomeAttainment_Offering",
                        column: x => x.OfferingId,
                        principalSchema: "aca",
                        principalTable: "Offering",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_OutcomeAttainment_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_OutcomeAttainment_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "StudentWorkDuty",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<string>(type: "char(8)", nullable: false),
                    CurriculumCourseId = table.Column<int>(type: "int", nullable: false),
                    DutyType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    FacultyId = table.Column<int>(type: "int", nullable: true),
                    ExternalExaminerId = table.Column<int>(type: "int", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    AssignedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    EndedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    EndReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentWorkDuty", x => x.Id);
                    table.CheckConstraint("CK_StudentWorkDuty_DutyType", "[DutyType] IN (N'Supervisor', N'SecondExaminer', N'ThirdExaminer', N'BoardMember')");
                    table.CheckConstraint("CK_StudentWorkDuty_Ended", "([EndedAt] IS NULL AND [EndReason] IS NULL) OR ([EndedAt] IS NOT NULL AND [EndReason] IS NOT NULL AND [EndedAt] >= [AssignedAt])");
                    table.CheckConstraint("CK_StudentWorkDuty_Person", "([FacultyId] IS NOT NULL AND [ExternalExaminerId] IS NULL) OR ([FacultyId] IS NULL AND [ExternalExaminerId] IS NOT NULL)");
                    table.CheckConstraint("CK_StudentWorkDuty_Title", "[Title] IS NULL OR [DutyType] = N'Supervisor'");
                    table.ForeignKey(
                        name: "FK_StudentWorkDuty_CurriculumCourse",
                        column: x => x.CurriculumCourseId,
                        principalSchema: "aca",
                        principalTable: "CurriculumCourse",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StudentWorkDuty_ExternalExaminer",
                        column: x => x.ExternalExaminerId,
                        principalSchema: "fac",
                        principalTable: "ExternalExaminer",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StudentWorkDuty_Faculty",
                        column: x => x.FacultyId,
                        principalSchema: "fac",
                        principalTable: "Faculty",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StudentWorkDuty_Student",
                        column: x => x.StudentId,
                        principalSchema: "stu",
                        principalTable: "Student",
                        principalColumn: "StudentId");
                    table.ForeignKey(
                        name: "FK_StudentWorkDuty_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StudentWorkDuty_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ExamCommitteeMember",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExamCommitteeId = table.Column<int>(type: "int", nullable: false),
                    MemberRole = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    FacultyId = table.Column<int>(type: "int", nullable: true),
                    ExternalExaminerId = table.Column<int>(type: "int", nullable: true),
                    Designation = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Affiliation = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ReplacesId = table.Column<int>(type: "int", nullable: true),
                    ApprovalRecordId = table.Column<int>(type: "int", nullable: true),
                    AppointedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    EndedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    EndCause = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    EndReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamCommitteeMember", x => x.Id);
                    table.CheckConstraint("CK_ExamCommitteeMember_Designation", "[Designation] IN (N'Lecturer', N'AssistantProfessor', N'AssociateProfessor', N'Professor')");
                    table.CheckConstraint("CK_ExamCommitteeMember_EndCause", "[EndCause] IN (N'ConflictOfInterest', N'Unavailable', N'EnteredByMistake')");
                    table.CheckConstraint("CK_ExamCommitteeMember_Ended", "([EndedAt] IS NULL AND [EndCause] IS NULL AND [EndReason] IS NULL) OR ([EndedAt] IS NOT NULL AND [EndCause] IS NOT NULL AND [EndReason] IS NOT NULL AND [EndedAt] >= [AppointedAt])");
                    table.CheckConstraint("CK_ExamCommitteeMember_MemberRole", "[MemberRole] IN (N'Chairman', N'Internal', N'External')");
                    table.CheckConstraint("CK_ExamCommitteeMember_Person", "([FacultyId] IS NOT NULL AND [ExternalExaminerId] IS NULL) OR ([FacultyId] IS NULL AND [ExternalExaminerId] IS NOT NULL AND [MemberRole] = N'External')");
                    table.CheckConstraint("CK_ExamCommitteeMember_Replaces", "[ReplacesId] IS NULL OR [ApprovalRecordId] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_ExamCommitteeMember_ApprovalRecord",
                        column: x => x.ApprovalRecordId,
                        principalSchema: "sec",
                        principalTable: "ApprovalRecord",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamCommitteeMember_ExamCommittee",
                        column: x => x.ExamCommitteeId,
                        principalSchema: "exm",
                        principalTable: "ExamCommittee",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamCommitteeMember_ExamCommitteeMember_ReplacesId",
                        column: x => x.ReplacesId,
                        principalSchema: "exm",
                        principalTable: "ExamCommitteeMember",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamCommitteeMember_ExternalExaminer",
                        column: x => x.ExternalExaminerId,
                        principalSchema: "fac",
                        principalTable: "ExternalExaminer",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamCommitteeMember_Faculty",
                        column: x => x.FacultyId,
                        principalSchema: "fac",
                        principalTable: "Faculty",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamCommitteeMember_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamCommitteeMember_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ExamBar",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<string>(type: "char(8)", nullable: false),
                    ExamEventId = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ApprovalRecordId = table.Column<int>(type: "int", nullable: false),
                    LiftedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    LiftReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    LiftApprovalRecordId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamBar", x => x.Id);
                    table.CheckConstraint("CK_ExamBar_Lifted", "([LiftedAt] IS NULL AND [LiftReason] IS NULL AND [LiftApprovalRecordId] IS NULL) OR ([LiftedAt] IS NOT NULL AND [LiftReason] IS NOT NULL AND [LiftApprovalRecordId] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_ExamBar_ApprovalRecord",
                        column: x => x.ApprovalRecordId,
                        principalSchema: "sec",
                        principalTable: "ApprovalRecord",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamBar_ApprovalRecord_LiftApprovalRecordId",
                        column: x => x.LiftApprovalRecordId,
                        principalSchema: "sec",
                        principalTable: "ApprovalRecord",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamBar_ExamEvent",
                        column: x => x.ExamEventId,
                        principalSchema: "exm",
                        principalTable: "ExamEvent",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamBar_Student",
                        column: x => x.StudentId,
                        principalSchema: "stu",
                        principalTable: "Student",
                        principalColumn: "StudentId");
                    table.ForeignKey(
                        name: "FK_ExamBar_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamBar_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ExamCourse",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExamEventId = table.Column<int>(type: "int", nullable: false),
                    ExamCommitteeId = table.Column<int>(type: "int", nullable: false),
                    CurriculumCourseId = table.Column<int>(type: "int", nullable: false),
                    MarkSchemeVersionId = table.Column<int>(type: "int", nullable: false),
                    IsSeparatePaper = table.Column<bool>(type: "bit", nullable: false),
                    HasTwoParts = table.Column<bool>(type: "bit", nullable: false),
                    CancelledAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamCourse", x => x.Id);
                    table.UniqueConstraint("UX_ExamCourse_Id_ExamEventId", x => new { x.Id, x.ExamEventId });
                    table.ForeignKey(
                        name: "FK_ExamCourse_CurriculumCourse",
                        column: x => x.CurriculumCourseId,
                        principalSchema: "aca",
                        principalTable: "CurriculumCourse",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamCourse_ExamCommittee",
                        column: x => x.ExamCommitteeId,
                        principalSchema: "exm",
                        principalTable: "ExamCommittee",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamCourse_ExamEvent",
                        column: x => x.ExamEventId,
                        principalSchema: "exm",
                        principalTable: "ExamEvent",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamCourse_MarkSchemeVersion",
                        column: x => x.MarkSchemeVersionId,
                        principalSchema: "exm",
                        principalTable: "MarkSchemeVersion",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamCourse_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamCourse_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ExamEntryForm",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExamEventId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<string>(type: "char(8)", nullable: false),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    IsLate = table.Column<bool>(type: "bit", nullable: false),
                    ExamFeeDueId = table.Column<int>(type: "int", nullable: true),
                    LateFineDueId = table.Column<int>(type: "int", nullable: true),
                    CancelledAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    CancellationReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamEntryForm", x => x.Id);
                    table.UniqueConstraint("UX_ExamEntryForm_Id_ExamEventId", x => new { x.Id, x.ExamEventId });
                    table.CheckConstraint("CK_ExamEntryForm_Cancelled", "([CancelledAt] IS NULL AND [CancellationReason] IS NULL) OR ([CancelledAt] IS NOT NULL AND [CancellationReason] IS NOT NULL)");
                    table.CheckConstraint("CK_ExamEntryForm_LateFine", "[LateFineDueId] IS NULL OR [IsLate] = 1");
                    table.ForeignKey(
                        name: "FK_ExamEntryForm_Due_ExamFeeDueId",
                        column: x => x.ExamFeeDueId,
                        principalSchema: "fin",
                        principalTable: "Due",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamEntryForm_Due_LateFineDueId",
                        column: x => x.LateFineDueId,
                        principalSchema: "fin",
                        principalTable: "Due",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamEntryForm_ExamEvent",
                        column: x => x.ExamEventId,
                        principalSchema: "exm",
                        principalTable: "ExamEvent",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamEntryForm_Student",
                        column: x => x.StudentId,
                        principalSchema: "stu",
                        principalTable: "Student",
                        principalColumn: "StudentId");
                    table.ForeignKey(
                        name: "FK_ExamEntryForm_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamEntryForm_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ExamSlot",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExamEventId = table.Column<int>(type: "int", nullable: false),
                    ExamDate = table.Column<DateOnly>(type: "date", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time(0)", precision: 0, nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time(0)", precision: 0, nullable: false),
                    IsMakeUp = table.Column<bool>(type: "bit", nullable: false),
                    CancelledAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamSlot", x => x.Id);
                    table.UniqueConstraint("UX_ExamSlot_Id_ExamEventId", x => new { x.Id, x.ExamEventId });
                    table.CheckConstraint("CK_ExamSlot_Time", "[EndTime] > [StartTime]");
                    table.ForeignKey(
                        name: "FK_ExamSlot_ExamEvent",
                        column: x => x.ExamEventId,
                        principalSchema: "exm",
                        principalTable: "ExamEvent",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamSlot_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamSlot_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ResultSheet",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExamEventId = table.Column<int>(type: "int", nullable: false),
                    ExamCommitteeId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    RoundNo = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    SubmittedBy = table.Column<int>(type: "int", nullable: true),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    ReturnReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PublishedBy = table.Column<int>(type: "int", nullable: true),
                    PublishedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ResultSheet", x => x.Id);
                    table.CheckConstraint("CK_ResultSheet_NotOwnApproval", "[PublishedBy] <> [SubmittedBy]");
                    table.CheckConstraint("CK_ResultSheet_Published", "([Status] = N'Published' AND [PublishedBy] IS NOT NULL AND [PublishedAt] IS NOT NULL) OR ([Status] <> N'Published' AND [PublishedBy] IS NULL AND [PublishedAt] IS NULL)");
                    table.CheckConstraint("CK_ResultSheet_RoundNo", "[RoundNo] >= 1");
                    table.CheckConstraint("CK_ResultSheet_Status", "[Status] IN (N'Open', N'Tabulation', N'Submitted', N'Published')");
                    table.CheckConstraint("CK_ResultSheet_Submitted", "([Status] IN (N'Submitted', N'Published') AND [SubmittedBy] IS NOT NULL AND [SubmittedAt] IS NOT NULL) OR ([Status] NOT IN (N'Submitted', N'Published') AND [SubmittedBy] IS NULL AND [SubmittedAt] IS NULL)");
                    table.ForeignKey(
                        name: "FK_ResultSheet_ExamCommittee",
                        column: x => x.ExamCommitteeId,
                        principalSchema: "exm",
                        principalTable: "ExamCommittee",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ResultSheet_ExamEvent",
                        column: x => x.ExamEventId,
                        principalSchema: "exm",
                        principalTable: "ExamEvent",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ResultSheet_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ResultSheet_UserAccount_PublishedBy",
                        column: x => x.PublishedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ResultSheet_UserAccount_SubmittedBy",
                        column: x => x.SubmittedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ResultSheet_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "GradingScaleGrade",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "100000, 1"),
                    GradingScaleId = table.Column<int>(type: "int", nullable: false),
                    LetterGrade = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: false),
                    GradePoint = table.Column<decimal>(type: "decimal(3,2)", precision: 3, scale: 2, nullable: false),
                    LowerBound = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GradingScaleGrade", x => x.Id);
                    table.CheckConstraint("CK_GradingScaleGrade_GradePoint", "[GradePoint] BETWEEN 0 AND 4");
                    table.CheckConstraint("CK_GradingScaleGrade_LowerBound", "[LowerBound] >= 0 AND [LowerBound] < 100");
                    table.ForeignKey(
                        name: "FK_GradingScaleGrade_GradingScale",
                        column: x => x.GradingScaleId,
                        principalSchema: "exm",
                        principalTable: "GradingScale",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_GradingScaleGrade_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_GradingScaleGrade_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "MakeUpTest",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InCourseAssessmentId = table.Column<int>(type: "int", nullable: false),
                    OfferingId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<string>(type: "char(8)", nullable: false),
                    Cause = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    EvidenceDocumentId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ApprovalRecordId = table.Column<int>(type: "int", nullable: true),
                    DecidedBy = table.Column<int>(type: "int", nullable: true),
                    DecidedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    DecisionReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MakeUpTest", x => x.Id);
                    table.CheckConstraint("CK_MakeUpTest_Approved", "[Status] <> N'Approved' OR [ApprovalRecordId] IS NOT NULL");
                    table.CheckConstraint("CK_MakeUpTest_Cause", "[Cause] IN (N'Illness', N'Accident', N'Bereavement')");
                    table.CheckConstraint("CK_MakeUpTest_Decided", "([Status] = N'Requested' AND [DecidedBy] IS NULL AND [DecidedAt] IS NULL) OR ([Status] <> N'Requested' AND [DecidedBy] IS NOT NULL AND [DecidedAt] IS NOT NULL)");
                    table.CheckConstraint("CK_MakeUpTest_NotOwnApproval", "[DecidedBy] <> [CreatedBy]");
                    table.CheckConstraint("CK_MakeUpTest_Refused", "[Status] <> N'Refused' OR [DecisionReason] IS NOT NULL");
                    table.CheckConstraint("CK_MakeUpTest_Status", "[Status] IN (N'Requested', N'Approved', N'Refused')");
                    table.ForeignKey(
                        name: "FK_MakeUpTest_ApprovalRecord",
                        column: x => x.ApprovalRecordId,
                        principalSchema: "sec",
                        principalTable: "ApprovalRecord",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MakeUpTest_InCourseAssessment",
                        columns: x => new { x.InCourseAssessmentId, x.OfferingId },
                        principalSchema: "exm",
                        principalTable: "InCourseAssessment",
                        principalColumns: new[] { "Id", "OfferingId" });
                    table.ForeignKey(
                        name: "FK_MakeUpTest_Student",
                        column: x => x.StudentId,
                        principalSchema: "stu",
                        principalTable: "Student",
                        principalColumn: "StudentId");
                    table.ForeignKey(
                        name: "FK_MakeUpTest_UploadedDocument_EvidenceDocumentId",
                        column: x => x.EvidenceDocumentId,
                        principalSchema: "sec",
                        principalTable: "UploadedDocument",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MakeUpTest_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MakeUpTest_UserAccount_DecidedBy",
                        column: x => x.DecidedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MakeUpTest_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "OutcomeItem",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OfferingId = table.Column<int>(type: "int", nullable: false),
                    CourseOutcomeId = table.Column<int>(type: "int", nullable: false),
                    ComponentType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    InCourseAssessmentId = table.Column<int>(type: "int", nullable: true),
                    QuestionLabel = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    MaxMarks = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OutcomeItem", x => x.Id);
                    table.CheckConstraint("CK_OutcomeItem_ComponentType", "[ComponentType] IN (N'ContinuousAssessment', N'SemesterFinal', N'LabPerformance', N'FinalLabTest', N'VivaVoce', N'Report', N'Presentation')");
                    table.CheckConstraint("CK_OutcomeItem_MaxMarks", "[MaxMarks] > 0 AND [MaxMarks] <= 100");
                    table.CheckConstraint("CK_OutcomeItem_Question", "[QuestionLabel] IS NULL OR [ComponentType] = N'SemesterFinal'");
                    table.CheckConstraint("CK_OutcomeItem_Source", "[InCourseAssessmentId] IS NULL OR [QuestionLabel] IS NULL");
                    table.ForeignKey(
                        name: "FK_OutcomeItem_CourseOutcome",
                        column: x => x.CourseOutcomeId,
                        principalSchema: "aca",
                        principalTable: "CourseOutcome",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_OutcomeItem_InCourseAssessment",
                        column: x => x.InCourseAssessmentId,
                        principalSchema: "exm",
                        principalTable: "InCourseAssessment",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_OutcomeItem_Offering",
                        column: x => x.OfferingId,
                        principalSchema: "aca",
                        principalTable: "Offering",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_OutcomeItem_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_OutcomeItem_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ExamDuty",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExamCommitteeId = table.Column<int>(type: "int", nullable: false),
                    ExamCourseId = table.Column<int>(type: "int", nullable: true),
                    DutyType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    PaperPart = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    SectionId = table.Column<int>(type: "int", nullable: true),
                    FacultyId = table.Column<int>(type: "int", nullable: true),
                    ExternalExaminerId = table.Column<int>(type: "int", nullable: true),
                    AssignedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    EndedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    EndReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamDuty", x => x.Id);
                    table.CheckConstraint("CK_ExamDuty_Course", "([DutyType] = N'Tabulator' AND [ExamCourseId] IS NULL) OR ([DutyType] <> N'Tabulator' AND [ExamCourseId] IS NOT NULL)");
                    table.CheckConstraint("CK_ExamDuty_DutyType", "[DutyType] IN (N'QuestionSetter', N'FirstExaminer', N'SecondExaminer', N'ThirdExaminer', N'VivaExaminer', N'Tabulator')");
                    table.CheckConstraint("CK_ExamDuty_Ended", "([EndedAt] IS NULL AND [EndReason] IS NULL) OR ([EndedAt] IS NOT NULL AND [EndReason] IS NOT NULL AND [EndedAt] >= [AssignedAt])");
                    table.CheckConstraint("CK_ExamDuty_PaperPart", "[PaperPart] IS NULL OR ([PaperPart] IN (N'A', N'B') AND [DutyType] IN (N'QuestionSetter', N'FirstExaminer', N'SecondExaminer', N'ThirdExaminer'))");
                    table.CheckConstraint("CK_ExamDuty_Person", "([FacultyId] IS NOT NULL AND [ExternalExaminerId] IS NULL) OR ([FacultyId] IS NULL AND [ExternalExaminerId] IS NOT NULL)");
                    table.CheckConstraint("CK_ExamDuty_Section", "[SectionId] IS NULL OR [DutyType] IN (N'FirstExaminer', N'SecondExaminer')");
                    table.ForeignKey(
                        name: "FK_ExamDuty_ExamCommittee",
                        column: x => x.ExamCommitteeId,
                        principalSchema: "exm",
                        principalTable: "ExamCommittee",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamDuty_ExamCourse",
                        column: x => x.ExamCourseId,
                        principalSchema: "exm",
                        principalTable: "ExamCourse",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamDuty_ExternalExaminer",
                        column: x => x.ExternalExaminerId,
                        principalSchema: "fac",
                        principalTable: "ExternalExaminer",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamDuty_Faculty",
                        column: x => x.FacultyId,
                        principalSchema: "fac",
                        principalTable: "Faculty",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamDuty_Section",
                        column: x => x.SectionId,
                        principalSchema: "aca",
                        principalTable: "Section",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamDuty_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamDuty_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AdmitCard",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExamEntryFormId = table.Column<int>(type: "int", nullable: false),
                    CardNo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IssuedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    RevokedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    RevocationReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdmitCard", x => x.Id);
                    table.CheckConstraint("CK_AdmitCard_Revoked", "([RevokedAt] IS NULL AND [RevocationReason] IS NULL) OR ([RevokedAt] IS NOT NULL AND [RevocationReason] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_AdmitCard_ExamEntryForm",
                        column: x => x.ExamEntryFormId,
                        principalSchema: "exm",
                        principalTable: "ExamEntryForm",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AdmitCard_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AdmitCard_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ExamHall",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExamSlotId = table.Column<int>(type: "int", nullable: false),
                    RoomId = table.Column<int>(type: "int", nullable: false),
                    SeatRows = table.Column<byte>(type: "tinyint", nullable: false),
                    SeatColumns = table.Column<byte>(type: "tinyint", nullable: false),
                    ReleasedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamHall", x => x.Id);
                    table.UniqueConstraint("UX_ExamHall_Id_ExamSlotId", x => new { x.Id, x.ExamSlotId });
                    table.CheckConstraint("CK_ExamHall_Seats", "[SeatRows] >= 1 AND [SeatColumns] >= 1");
                    table.ForeignKey(
                        name: "FK_ExamHall_ExamSlot",
                        column: x => x.ExamSlotId,
                        principalSchema: "exm",
                        principalTable: "ExamSlot",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamHall_Room",
                        column: x => x.RoomId,
                        principalSchema: "aca",
                        principalTable: "Room",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamHall_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamHall_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ExamSitting",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExamSlotId = table.Column<int>(type: "int", nullable: false),
                    ExamCourseId = table.Column<int>(type: "int", nullable: false),
                    ExamEventId = table.Column<int>(type: "int", nullable: false),
                    IsMakeUp = table.Column<bool>(type: "bit", nullable: false),
                    CancelledAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamSitting", x => x.Id);
                    table.UniqueConstraint("UX_ExamSitting_Id_ExamCourseId", x => new { x.Id, x.ExamCourseId });
                    table.UniqueConstraint("UX_ExamSitting_Id_ExamSlotId", x => new { x.Id, x.ExamSlotId });
                    table.ForeignKey(
                        name: "FK_ExamSitting_ExamCourse",
                        columns: x => new { x.ExamCourseId, x.ExamEventId },
                        principalSchema: "exm",
                        principalTable: "ExamCourse",
                        principalColumns: new[] { "Id", "ExamEventId" });
                    table.ForeignKey(
                        name: "FK_ExamSitting_ExamSlot",
                        columns: x => new { x.ExamSlotId, x.ExamEventId },
                        principalSchema: "exm",
                        principalTable: "ExamSlot",
                        principalColumns: new[] { "Id", "ExamEventId" });
                    table.ForeignKey(
                        name: "FK_ExamSitting_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamSitting_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "SemesterResult",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<string>(type: "char(8)", nullable: false),
                    ResultSheetId = table.Column<int>(type: "int", nullable: true),
                    AcademicTermId = table.Column<int>(type: "int", nullable: false),
                    YearNo = table.Column<byte>(type: "tinyint", nullable: true),
                    SemesterNo = table.Column<byte>(type: "tinyint", nullable: true),
                    IsSpecial = table.Column<bool>(type: "bit", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Cause = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Gpa = table.Column<decimal>(type: "decimal(3,2)", precision: 3, scale: 2, nullable: true),
                    Cgpa = table.Column<decimal>(type: "decimal(3,2)", precision: 3, scale: 2, nullable: true),
                    CreditsCounted = table.Column<decimal>(type: "decimal(5,1)", precision: 5, scale: 1, nullable: false),
                    CreditsEarned = table.Column<decimal>(type: "decimal(5,1)", precision: 5, scale: 1, nullable: false),
                    VersionNo = table.Column<int>(type: "int", nullable: false),
                    SupersedesId = table.Column<int>(type: "int", nullable: true),
                    IsCurrent = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PublishedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    ImportBatchId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SemesterResult", x => x.Id);
                    table.CheckConstraint("CK_SemesterResult_Cancelled", "([Status] = N'Cancelled' AND [Cause] = N'Readmission') OR ([Status] <> N'Cancelled' AND [Cause] <> N'Readmission')");
                    table.CheckConstraint("CK_SemesterResult_Cause", "[Cause] IN (N'Publication', N'Migration', N'Release', N'Correction', N'Retake', N'Readmission')");
                    table.CheckConstraint("CK_SemesterResult_Credits", "[CreditsEarned] >= 0 AND [CreditsEarned] <= [CreditsCounted]");
                    table.CheckConstraint("CK_SemesterResult_Points", "([Gpa] IS NULL OR [Gpa] BETWEEN 0 AND 4) AND ([Cgpa] IS NULL OR [Cgpa] BETWEEN 0 AND 4) AND ([Status] <> N'Pending' OR ([Gpa] IS NULL AND [Cgpa] IS NULL)) AND ([Status] <> N'Published' OR [Cgpa] IS NOT NULL) AND ([Gpa] IS NULL OR [YearNo] IS NOT NULL)");
                    table.CheckConstraint("CK_SemesterResult_Semester", "([YearNo] IS NULL AND [SemesterNo] IS NULL) OR ([YearNo] IS NOT NULL AND [SemesterNo] IS NOT NULL AND [YearNo] BETWEEN 1 AND 4 AND [SemesterNo] IN (1, 2))");
                    table.CheckConstraint("CK_SemesterResult_Source", "[ImportBatchId] IS NOT NULL OR [ResultSheetId] IS NOT NULL");
                    table.CheckConstraint("CK_SemesterResult_Status", "[Status] IN (N'Published', N'Pending', N'Cancelled')");
                    table.CheckConstraint("CK_SemesterResult_Version", "([VersionNo] = 1 AND [SupersedesId] IS NULL) OR ([VersionNo] > 1 AND [SupersedesId] IS NOT NULL AND [Reason] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_SemesterResult_AcademicTerm",
                        column: x => x.AcademicTermId,
                        principalSchema: "aca",
                        principalTable: "AcademicTerm",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SemesterResult_ImportBatch",
                        column: x => x.ImportBatchId,
                        principalSchema: "sec",
                        principalTable: "ImportBatch",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SemesterResult_ResultSheet",
                        column: x => x.ResultSheetId,
                        principalSchema: "exm",
                        principalTable: "ResultSheet",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SemesterResult_SemesterResult_SupersedesId",
                        column: x => x.SupersedesId,
                        principalSchema: "exm",
                        principalTable: "SemesterResult",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SemesterResult_Student",
                        column: x => x.StudentId,
                        principalSchema: "stu",
                        principalTable: "Student",
                        principalColumn: "StudentId");
                    table.ForeignKey(
                        name: "FK_SemesterResult_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SemesterResult_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "InCourseMark",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    InCourseAssessmentId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<string>(type: "char(8)", nullable: false),
                    Marks = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    IsAbsent = table.Column<bool>(type: "bit", nullable: false),
                    MakeUpTestId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InCourseMark", x => x.Id);
                    table.CheckConstraint("CK_InCourseMark_MakeUp", "[MakeUpTestId] IS NULL OR [IsAbsent] = 0");
                    table.CheckConstraint("CK_InCourseMark_Marks", "([IsAbsent] = 1 AND [Marks] IS NULL) OR ([IsAbsent] = 0 AND [Marks] IS NOT NULL AND [Marks] >= 0)");
                    table.ForeignKey(
                        name: "FK_InCourseMark_InCourseAssessment",
                        column: x => x.InCourseAssessmentId,
                        principalSchema: "exm",
                        principalTable: "InCourseAssessment",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_InCourseMark_MakeUpTest",
                        column: x => x.MakeUpTestId,
                        principalSchema: "exm",
                        principalTable: "MakeUpTest",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_InCourseMark_Student",
                        column: x => x.StudentId,
                        principalSchema: "stu",
                        principalTable: "Student",
                        principalColumn: "StudentId");
                    table.ForeignKey(
                        name: "FK_InCourseMark_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_InCourseMark_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "OutcomeItemMark",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OutcomeItemId = table.Column<int>(type: "int", nullable: false),
                    StudentId = table.Column<string>(type: "char(8)", nullable: false),
                    Marks = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OutcomeItemMark", x => x.Id);
                    table.CheckConstraint("CK_OutcomeItemMark_Marks", "[Marks] >= 0");
                    table.ForeignKey(
                        name: "FK_OutcomeItemMark_OutcomeItem",
                        column: x => x.OutcomeItemId,
                        principalSchema: "exm",
                        principalTable: "OutcomeItem",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_OutcomeItemMark_Student",
                        column: x => x.StudentId,
                        principalSchema: "stu",
                        principalTable: "Student",
                        principalColumn: "StudentId");
                    table.ForeignKey(
                        name: "FK_OutcomeItemMark_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_OutcomeItemMark_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "TabulationCheck",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ResultSheetId = table.Column<int>(type: "int", nullable: false),
                    RoundNo = table.Column<int>(type: "int", nullable: false),
                    ExamDutyId = table.Column<int>(type: "int", nullable: false),
                    ConfirmedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TabulationCheck", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TabulationCheck_ExamDuty",
                        column: x => x.ExamDutyId,
                        principalSchema: "exm",
                        principalTable: "ExamDuty",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_TabulationCheck_ResultSheet",
                        column: x => x.ResultSheetId,
                        principalSchema: "exm",
                        principalTable: "ResultSheet",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_TabulationCheck_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_TabulationCheck_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "InvigilationDuty",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExamHallId = table.Column<int>(type: "int", nullable: false),
                    ExamSlotId = table.Column<int>(type: "int", nullable: false),
                    FacultyId = table.Column<int>(type: "int", nullable: false),
                    AssignedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    EndedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    EndReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InvigilationDuty", x => x.Id);
                    table.CheckConstraint("CK_InvigilationDuty_Ended", "([EndedAt] IS NULL AND [EndReason] IS NULL) OR ([EndedAt] IS NOT NULL AND [EndReason] IS NOT NULL AND [EndedAt] >= [AssignedAt])");
                    table.ForeignKey(
                        name: "FK_InvigilationDuty_ExamHall",
                        columns: x => new { x.ExamHallId, x.ExamSlotId },
                        principalSchema: "exm",
                        principalTable: "ExamHall",
                        principalColumns: new[] { "Id", "ExamSlotId" });
                    table.ForeignKey(
                        name: "FK_InvigilationDuty_Faculty",
                        column: x => x.FacultyId,
                        principalSchema: "fac",
                        principalTable: "Faculty",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_InvigilationDuty_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_InvigilationDuty_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CgpaDifference",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<string>(type: "char(8)", nullable: false),
                    ImportBatchId = table.Column<int>(type: "int", nullable: false),
                    SemesterResultId = table.Column<int>(type: "int", nullable: false),
                    OfficialCgpa = table.Column<decimal>(type: "decimal(3,2)", precision: 3, scale: 2, nullable: false),
                    ComputedCgpa = table.Column<decimal>(type: "decimal(3,2)", precision: 3, scale: 2, nullable: false),
                    SettledBy = table.Column<int>(type: "int", nullable: true),
                    SettledAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    SettlementNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CgpaDifference", x => x.Id);
                    table.CheckConstraint("CK_CgpaDifference_Differs", "[OfficialCgpa] <> [ComputedCgpa]");
                    table.CheckConstraint("CK_CgpaDifference_Points", "[OfficialCgpa] BETWEEN 0 AND 4 AND [ComputedCgpa] BETWEEN 0 AND 4");
                    table.CheckConstraint("CK_CgpaDifference_Settled", "([SettledBy] IS NULL AND [SettledAt] IS NULL AND [SettlementNote] IS NULL) OR ([SettledBy] IS NOT NULL AND [SettledAt] IS NOT NULL AND [SettlementNote] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_CgpaDifference_ImportBatch",
                        column: x => x.ImportBatchId,
                        principalSchema: "sec",
                        principalTable: "ImportBatch",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CgpaDifference_SemesterResult",
                        column: x => x.SemesterResultId,
                        principalSchema: "exm",
                        principalTable: "SemesterResult",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CgpaDifference_Student",
                        column: x => x.StudentId,
                        principalSchema: "stu",
                        principalTable: "Student",
                        principalColumn: "StudentId");
                    table.ForeignKey(
                        name: "FK_CgpaDifference_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CgpaDifference_UserAccount_SettledBy",
                        column: x => x.SettledBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CgpaDifference_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "IssuedDocument",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DocumentType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    DocumentNo = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    QrToken = table.Column<string>(type: "char(32)", nullable: false),
                    StudentId = table.Column<string>(type: "char(8)", nullable: false),
                    StudentName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ProgramName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Cgpa = table.Column<decimal>(type: "decimal(3,2)", precision: 3, scale: 2, nullable: true),
                    DegreeName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    HasDistinction = table.Column<bool>(type: "bit", nullable: false),
                    SemesterResultId = table.Column<int>(type: "int", nullable: true),
                    IssueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    FileDocumentId = table.Column<int>(type: "int", nullable: true),
                    ReplacesId = table.Column<int>(type: "int", nullable: true),
                    IsDuplicate = table.Column<bool>(type: "bit", nullable: false),
                    RevokedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    RevocationReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IssuedDocument", x => x.Id);
                    table.CheckConstraint("CK_IssuedDocument_Cgpa", "[Cgpa] IS NULL OR [Cgpa] BETWEEN 0 AND 4");
                    table.CheckConstraint("CK_IssuedDocument_Degree", "[DocumentType] NOT IN (N'ProvisionalCertificate', N'OriginalCertificate') OR [DegreeName] IS NOT NULL");
                    table.CheckConstraint("CK_IssuedDocument_DocumentType", "[DocumentType] IN (N'GradeSheet', N'Transcript', N'Testimonial', N'ProvisionalCertificate', N'OriginalCertificate')");
                    table.CheckConstraint("CK_IssuedDocument_Revoked", "([RevokedAt] IS NULL AND [RevocationReason] IS NULL) OR ([RevokedAt] IS NOT NULL AND [RevocationReason] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_IssuedDocument_IssuedDocument_ReplacesId",
                        column: x => x.ReplacesId,
                        principalSchema: "exm",
                        principalTable: "IssuedDocument",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_IssuedDocument_SemesterResult",
                        column: x => x.SemesterResultId,
                        principalSchema: "exm",
                        principalTable: "SemesterResult",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_IssuedDocument_Student",
                        column: x => x.StudentId,
                        principalSchema: "stu",
                        principalTable: "Student",
                        principalColumn: "StudentId");
                    table.ForeignKey(
                        name: "FK_IssuedDocument_UploadedDocument_FileDocumentId",
                        column: x => x.FileDocumentId,
                        principalSchema: "sec",
                        principalTable: "UploadedDocument",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_IssuedDocument_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_IssuedDocument_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CourseResult",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<string>(type: "char(8)", nullable: false),
                    CurriculumCourseId = table.Column<int>(type: "int", nullable: false),
                    AcademicTermId = table.Column<int>(type: "int", nullable: false),
                    AttemptNo = table.Column<byte>(type: "tinyint", nullable: false),
                    EntryType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ExamEntryCourseId = table.Column<int>(type: "int", nullable: true),
                    ResultSheetId = table.Column<int>(type: "int", nullable: true),
                    VersionNo = table.Column<int>(type: "int", nullable: false),
                    SupersedesId = table.Column<int>(type: "int", nullable: true),
                    IsCurrent = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    Cause = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TotalMarks = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    LetterGrade = table.Column<string>(type: "nvarchar(5)", maxLength: 5, nullable: true),
                    GradePoint = table.Column<decimal>(type: "decimal(3,2)", precision: 3, scale: 2, nullable: true),
                    Credits = table.Column<decimal>(type: "decimal(4,1)", precision: 4, scale: 1, nullable: false),
                    IsReplaced = table.Column<bool>(type: "bit", nullable: false),
                    GradingScaleId = table.Column<int>(type: "int", nullable: true),
                    AttendanceScaleId = table.Column<int>(type: "int", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ApprovalRecordId = table.Column<int>(type: "int", nullable: true),
                    PublishedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    ImportBatchId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseResult", x => x.Id);
                    table.CheckConstraint("CK_CourseResult_Approval", "[Cause] IN (N'Publication', N'Completion', N'Migration', N'UnfairMeansReport') OR [ApprovalRecordId] IS NOT NULL");
                    table.CheckConstraint("CK_CourseResult_AttemptNo", "[AttemptNo] >= 1");
                    table.CheckConstraint("CK_CourseResult_Cause", "[Cause] IN (N'Publication', N'Completion', N'Migration', N'UnfairMeansReport', N'Release', N'Correction', N'Rescrutiny', N'UnfairMeans', N'Readmission')");
                    table.CheckConstraint("CK_CourseResult_EntryType", "[EntryType] IN (N'Regular', N'Retake', N'Improvement', N'Special')");
                    table.CheckConstraint("CK_CourseResult_Grade", "([Status] = N'Graded' AND [TotalMarks] IS NOT NULL AND [LetterGrade] IS NOT NULL AND [GradePoint] IS NOT NULL AND [GradingScaleId] IS NOT NULL) OR ([Status] IN (N'Absent', N'Expelled') AND [LetterGrade] IS NOT NULL AND [LetterGrade] = N'F' AND [GradePoint] IS NOT NULL AND [GradePoint] = 0) OR ([Status] IN (N'Withheld', N'Incomplete') AND [TotalMarks] IS NULL AND [LetterGrade] IS NULL AND [GradePoint] IS NULL) OR [Status] = N'Cancelled'");
                    table.CheckConstraint("CK_CourseResult_GradePoint", "[GradePoint] IS NULL OR [GradePoint] BETWEEN 0 AND 4");
                    table.CheckConstraint("CK_CourseResult_Reason", "[Cause] IN (N'Publication', N'Completion', N'Migration') OR [Reason] IS NOT NULL");
                    table.CheckConstraint("CK_CourseResult_Report", "[Cause] <> N'UnfairMeansReport' OR [Status] = N'Withheld'");
                    table.CheckConstraint("CK_CourseResult_Source", "[ImportBatchId] IS NOT NULL OR ([ExamEntryCourseId] IS NOT NULL AND [ResultSheetId] IS NOT NULL)");
                    table.CheckConstraint("CK_CourseResult_Status", "[Status] IN (N'Graded', N'Absent', N'Expelled', N'Withheld', N'Incomplete', N'Cancelled')");
                    table.CheckConstraint("CK_CourseResult_Total", "[TotalMarks] IS NULL OR [TotalMarks] BETWEEN 0 AND 100");
                    table.CheckConstraint("CK_CourseResult_Version", "([VersionNo] = 1 AND [SupersedesId] IS NULL) OR ([VersionNo] <> 1 AND [SupersedesId] IS NOT NULL)");
                    table.CheckConstraint("CK_CourseResult_VersionNo", "[VersionNo] >= 1");
                    table.ForeignKey(
                        name: "FK_CourseResult_AcademicTerm",
                        column: x => x.AcademicTermId,
                        principalSchema: "aca",
                        principalTable: "AcademicTerm",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CourseResult_ApprovalRecord",
                        column: x => x.ApprovalRecordId,
                        principalSchema: "sec",
                        principalTable: "ApprovalRecord",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CourseResult_AttendanceScale",
                        column: x => x.AttendanceScaleId,
                        principalSchema: "aca",
                        principalTable: "AttendanceScale",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CourseResult_CourseResult_SupersedesId",
                        column: x => x.SupersedesId,
                        principalSchema: "exm",
                        principalTable: "CourseResult",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CourseResult_CurriculumCourse",
                        column: x => x.CurriculumCourseId,
                        principalSchema: "aca",
                        principalTable: "CurriculumCourse",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CourseResult_GradingScale",
                        column: x => x.GradingScaleId,
                        principalSchema: "exm",
                        principalTable: "GradingScale",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CourseResult_ImportBatch",
                        column: x => x.ImportBatchId,
                        principalSchema: "sec",
                        principalTable: "ImportBatch",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CourseResult_ResultSheet",
                        column: x => x.ResultSheetId,
                        principalSchema: "exm",
                        principalTable: "ResultSheet",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CourseResult_Student",
                        column: x => x.StudentId,
                        principalSchema: "stu",
                        principalTable: "Student",
                        principalColumn: "StudentId");
                    table.ForeignKey(
                        name: "FK_CourseResult_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CourseResult_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CourseResultComponent",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CourseResultId = table.Column<int>(type: "int", nullable: false),
                    ComponentType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    MaxMarks = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    Marks = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseResultComponent", x => x.Id);
                    table.CheckConstraint("CK_CourseResultComponent_ComponentType", "[ComponentType] IN (N'Attendance', N'ContinuousAssessment', N'SemesterFinal', N'LabPerformance', N'FinalLabTest', N'VivaVoce', N'Report', N'Presentation')");
                    table.CheckConstraint("CK_CourseResultComponent_Marks", "[Marks] BETWEEN 0 AND [MaxMarks]");
                    table.ForeignKey(
                        name: "FK_CourseResultComponent_CourseResult",
                        column: x => x.CourseResultId,
                        principalSchema: "exm",
                        principalTable: "CourseResult",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CourseResultComponent_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CourseResultComponent_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ExamEntryCourse",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExamEntryFormId = table.Column<int>(type: "int", nullable: false),
                    ExamEventId = table.Column<int>(type: "int", nullable: false),
                    ExamCourseId = table.Column<int>(type: "int", nullable: false),
                    EntryType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    OfferingId = table.Column<int>(type: "int", nullable: true),
                    EarlierResultId = table.Column<int>(type: "int", nullable: true),
                    MarkingSectionId = table.Column<int>(type: "int", nullable: true),
                    CourseFeeDueId = table.Column<int>(type: "int", nullable: true),
                    MakeUpSittingId = table.Column<int>(type: "int", nullable: true),
                    IsAbsent = table.Column<bool>(type: "bit", nullable: true),
                    AbsenceRecordedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    RemovedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExamEntryCourse", x => x.Id);
                    table.CheckConstraint("CK_ExamEntryCourse_Absence", "([IsAbsent] IS NULL AND [AbsenceRecordedAt] IS NULL) OR ([IsAbsent] IS NOT NULL AND [AbsenceRecordedAt] IS NOT NULL)");
                    table.CheckConstraint("CK_ExamEntryCourse_EntryType", "[EntryType] IN (N'Regular', N'Retake', N'Improvement', N'Special')");
                    table.CheckConstraint("CK_ExamEntryCourse_Source", "([EntryType] = N'Regular' AND [OfferingId] IS NOT NULL AND [EarlierResultId] IS NULL) OR ([EntryType] <> N'Regular' AND [OfferingId] IS NULL AND [EarlierResultId] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_ExamEntryCourse_CourseResult_EarlierResultId",
                        column: x => x.EarlierResultId,
                        principalSchema: "exm",
                        principalTable: "CourseResult",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamEntryCourse_Due_CourseFeeDueId",
                        column: x => x.CourseFeeDueId,
                        principalSchema: "fin",
                        principalTable: "Due",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamEntryCourse_ExamCourse",
                        columns: x => new { x.ExamCourseId, x.ExamEventId },
                        principalSchema: "exm",
                        principalTable: "ExamCourse",
                        principalColumns: new[] { "Id", "ExamEventId" });
                    table.ForeignKey(
                        name: "FK_ExamEntryCourse_ExamEntryForm",
                        columns: x => new { x.ExamEntryFormId, x.ExamEventId },
                        principalSchema: "exm",
                        principalTable: "ExamEntryForm",
                        principalColumns: new[] { "Id", "ExamEventId" });
                    table.ForeignKey(
                        name: "FK_ExamEntryCourse_ExamSitting",
                        columns: x => new { x.MakeUpSittingId, x.ExamCourseId },
                        principalSchema: "exm",
                        principalTable: "ExamSitting",
                        principalColumns: new[] { "Id", "ExamCourseId" });
                    table.ForeignKey(
                        name: "FK_ExamEntryCourse_Offering",
                        column: x => x.OfferingId,
                        principalSchema: "aca",
                        principalTable: "Offering",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamEntryCourse_Section_MarkingSectionId",
                        column: x => x.MarkingSectionId,
                        principalSchema: "aca",
                        principalTable: "Section",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamEntryCourse_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExamEntryCourse_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "RescrutinyRequest",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CourseResultId = table.Column<int>(type: "int", nullable: false),
                    AppliedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    FeeDueId = table.Column<int>(type: "int", nullable: false),
                    Outcome = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    OutcomeNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    DecidedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    NewCourseResultId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RescrutinyRequest", x => x.Id);
                    table.CheckConstraint("CK_RescrutinyRequest_Decided", "([Outcome] IS NULL AND [DecidedAt] IS NULL) OR ([Outcome] IS NOT NULL AND [DecidedAt] IS NOT NULL)");
                    table.CheckConstraint("CK_RescrutinyRequest_New", "[NewCourseResultId] IS NULL OR [Outcome] = N'Changed'");
                    table.CheckConstraint("CK_RescrutinyRequest_Outcome", "[Outcome] IN (N'Unchanged', N'Changed', N'Lapsed')");
                    table.ForeignKey(
                        name: "FK_RescrutinyRequest_CourseResult",
                        column: x => x.CourseResultId,
                        principalSchema: "exm",
                        principalTable: "CourseResult",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RescrutinyRequest_CourseResult_NewCourseResultId",
                        column: x => x.NewCourseResultId,
                        principalSchema: "exm",
                        principalTable: "CourseResult",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RescrutinyRequest_Due_FeeDueId",
                        column: x => x.FeeDueId,
                        principalSchema: "fin",
                        principalTable: "Due",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RescrutinyRequest_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RescrutinyRequest_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ExaminerMark",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExamEntryCourseId = table.Column<int>(type: "int", nullable: false),
                    ExamDutyId = table.Column<int>(type: "int", nullable: false),
                    ComponentType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Marks = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    SupersedesId = table.Column<int>(type: "int", nullable: true),
                    IsCurrent = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    ChangeReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExaminerMark", x => x.Id);
                    table.CheckConstraint("CK_ExaminerMark_Change", "([SupersedesId] IS NULL AND [ChangeReason] IS NULL) OR ([SupersedesId] IS NOT NULL AND [ChangeReason] IS NOT NULL)");
                    table.CheckConstraint("CK_ExaminerMark_ComponentType", "[ComponentType] IN (N'SemesterFinal', N'FinalLabTest', N'VivaVoce')");
                    table.CheckConstraint("CK_ExaminerMark_Marks", "[Marks] >= 0 AND [Marks] = FLOOR([Marks])");
                    table.ForeignKey(
                        name: "FK_ExaminerMark_ExamDuty",
                        column: x => x.ExamDutyId,
                        principalSchema: "exm",
                        principalTable: "ExamDuty",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExaminerMark_ExamEntryCourse",
                        column: x => x.ExamEntryCourseId,
                        principalSchema: "exm",
                        principalTable: "ExamEntryCourse",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExaminerMark_ExaminerMark_SupersedesId",
                        column: x => x.SupersedesId,
                        principalSchema: "exm",
                        principalTable: "ExaminerMark",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExaminerMark_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExaminerMark_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "MarkQuery",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ResultSheetId = table.Column<int>(type: "int", nullable: false),
                    ExamDutyId = table.Column<int>(type: "int", nullable: false),
                    ExamEntryCourseId = table.Column<int>(type: "int", nullable: false),
                    ComponentType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    AskedUserId = table.Column<int>(type: "int", nullable: false),
                    Question = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Answer = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    AnsweredAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MarkQuery", x => x.Id);
                    table.CheckConstraint("CK_MarkQuery_Answered", "([Answer] IS NULL AND [AnsweredAt] IS NULL) OR ([Answer] IS NOT NULL AND [AnsweredAt] IS NOT NULL)");
                    table.CheckConstraint("CK_MarkQuery_ComponentType", "[ComponentType] IN (N'Attendance', N'ContinuousAssessment', N'SemesterFinal', N'LabPerformance', N'FinalLabTest', N'VivaVoce', N'Report', N'Presentation')");
                    table.ForeignKey(
                        name: "FK_MarkQuery_ExamDuty",
                        column: x => x.ExamDutyId,
                        principalSchema: "exm",
                        principalTable: "ExamDuty",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MarkQuery_ExamEntryCourse",
                        column: x => x.ExamEntryCourseId,
                        principalSchema: "exm",
                        principalTable: "ExamEntryCourse",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MarkQuery_ResultSheet",
                        column: x => x.ResultSheetId,
                        principalSchema: "exm",
                        principalTable: "ResultSheet",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MarkQuery_UserAccount_AskedUserId",
                        column: x => x.AskedUserId,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MarkQuery_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MarkQuery_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "SeatAllocation",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExamEntryCourseId = table.Column<int>(type: "int", nullable: false),
                    ExamSittingId = table.Column<int>(type: "int", nullable: false),
                    ExamSlotId = table.Column<int>(type: "int", nullable: false),
                    ExamHallId = table.Column<int>(type: "int", nullable: true),
                    SeatRow = table.Column<byte>(type: "tinyint", nullable: true),
                    SeatColumn = table.Column<byte>(type: "tinyint", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SeatAllocation", x => x.Id);
                    table.CheckConstraint("CK_SeatAllocation_Seat", "([ExamHallId] IS NULL AND [SeatRow] IS NULL AND [SeatColumn] IS NULL) OR ([ExamHallId] IS NOT NULL AND [SeatRow] IS NOT NULL AND [SeatColumn] IS NOT NULL AND [SeatRow] >= 1 AND [SeatColumn] >= 1)");
                    table.ForeignKey(
                        name: "FK_SeatAllocation_ExamEntryCourse",
                        column: x => x.ExamEntryCourseId,
                        principalSchema: "exm",
                        principalTable: "ExamEntryCourse",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SeatAllocation_ExamHall",
                        columns: x => new { x.ExamHallId, x.ExamSlotId },
                        principalSchema: "exm",
                        principalTable: "ExamHall",
                        principalColumns: new[] { "Id", "ExamSlotId" });
                    table.ForeignKey(
                        name: "FK_SeatAllocation_ExamSitting",
                        columns: x => new { x.ExamSittingId, x.ExamSlotId },
                        principalSchema: "exm",
                        principalTable: "ExamSitting",
                        principalColumns: new[] { "Id", "ExamSlotId" });
                    table.ForeignKey(
                        name: "FK_SeatAllocation_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SeatAllocation_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "StudentWorkMark",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExamEntryCourseId = table.Column<int>(type: "int", nullable: false),
                    StudentWorkDutyId = table.Column<int>(type: "int", nullable: false),
                    ComponentType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Marks = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    SupersedesId = table.Column<int>(type: "int", nullable: true),
                    IsCurrent = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    ChangeReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StudentWorkMark", x => x.Id);
                    table.CheckConstraint("CK_StudentWorkMark_Change", "([SupersedesId] IS NULL AND [ChangeReason] IS NULL) OR ([SupersedesId] IS NOT NULL AND [ChangeReason] IS NOT NULL)");
                    table.CheckConstraint("CK_StudentWorkMark_ComponentType", "[ComponentType] IN (N'Report', N'Presentation')");
                    table.CheckConstraint("CK_StudentWorkMark_Marks", "[Marks] >= 0 AND [Marks] = FLOOR([Marks])");
                    table.ForeignKey(
                        name: "FK_StudentWorkMark_ExamEntryCourse",
                        column: x => x.ExamEntryCourseId,
                        principalSchema: "exm",
                        principalTable: "ExamEntryCourse",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StudentWorkMark_StudentWorkDuty",
                        column: x => x.StudentWorkDutyId,
                        principalSchema: "exm",
                        principalTable: "StudentWorkDuty",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StudentWorkMark_StudentWorkMark_SupersedesId",
                        column: x => x.SupersedesId,
                        principalSchema: "exm",
                        principalTable: "StudentWorkMark",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StudentWorkMark_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_StudentWorkMark_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "UnfairMeansCase",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExamEntryCourseId = table.Column<int>(type: "int", nullable: false),
                    ReportedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    ReportDocumentId = table.Column<int>(type: "int", nullable: true),
                    Effect = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    ApprovalRecordId = table.Column<int>(type: "int", nullable: true),
                    StudentStatusHistoryId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UnfairMeansCase", x => x.Id);
                    table.CheckConstraint("CK_UnfairMeansCase_Decided", "([Effect] IS NULL AND [ApprovalRecordId] IS NULL) OR ([Effect] IS NOT NULL AND [ApprovalRecordId] IS NOT NULL)");
                    table.CheckConstraint("CK_UnfairMeansCase_Effect", "[Effect] IN (N'CourseCancelled', N'SemesterCancelled', N'SuspendedForPeriod', N'Expelled', N'NotProven')");
                    table.CheckConstraint("CK_UnfairMeansCase_Status", "[StudentStatusHistoryId] IS NULL OR [Effect] IN (N'SemesterCancelled', N'SuspendedForPeriod', N'Expelled')");
                    table.ForeignKey(
                        name: "FK_UnfairMeansCase_ApprovalRecord",
                        column: x => x.ApprovalRecordId,
                        principalSchema: "sec",
                        principalTable: "ApprovalRecord",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_UnfairMeansCase_ExamEntryCourse",
                        column: x => x.ExamEntryCourseId,
                        principalSchema: "exm",
                        principalTable: "ExamEntryCourse",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_UnfairMeansCase_StudentStatusHistory",
                        column: x => x.StudentStatusHistoryId,
                        principalSchema: "stu",
                        principalTable: "StudentStatusHistory",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_UnfairMeansCase_UploadedDocument_ReportDocumentId",
                        column: x => x.ReportDocumentId,
                        principalSchema: "sec",
                        principalTable: "UploadedDocument",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_UnfairMeansCase_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_UnfairMeansCase_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ThirdExaminerCase",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ExamEntryCourseId = table.Column<int>(type: "int", nullable: false),
                    PaperPart = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    FirstMarkId = table.Column<int>(type: "int", nullable: false),
                    SecondMarkId = table.Column<int>(type: "int", nullable: false),
                    ExamDutyId = table.Column<int>(type: "int", nullable: true),
                    ClosedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThirdExaminerCase", x => x.Id);
                    table.CheckConstraint("CK_ThirdExaminerCase_Marks", "[FirstMarkId] <> [SecondMarkId]");
                    table.CheckConstraint("CK_ThirdExaminerCase_PaperPart", "[PaperPart] IS NULL OR [PaperPart] IN (N'A', N'B')");
                    table.ForeignKey(
                        name: "FK_ThirdExaminerCase_ExamDuty",
                        column: x => x.ExamDutyId,
                        principalSchema: "exm",
                        principalTable: "ExamDuty",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ThirdExaminerCase_ExamEntryCourse",
                        column: x => x.ExamEntryCourseId,
                        principalSchema: "exm",
                        principalTable: "ExamEntryCourse",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ThirdExaminerCase_ExaminerMark_FirstMarkId",
                        column: x => x.FirstMarkId,
                        principalSchema: "exm",
                        principalTable: "ExaminerMark",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ThirdExaminerCase_ExaminerMark_SecondMarkId",
                        column: x => x.SecondMarkId,
                        principalSchema: "exm",
                        principalTable: "ExaminerMark",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ThirdExaminerCase_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ThirdExaminerCase_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.InsertData(
                schema: "exm",
                table: "GradingScale",
                columns: new[] { "Id", "ApprovalRecordId", "CreatedAt", "CreatedBy", "DepartmentId", "EffectiveFrom", "IsCurrent", "Reason", "SupersedesId", "UpdatedAt", "UpdatedBy", "VersionNo" },
                values: new object[,]
                {
                    { 1, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 1, new DateOnly(2000, 1, 1), true, null, null, null, null, 1 },
                    { 2, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2, new DateOnly(2000, 1, 1), true, null, null, null, null, 1 },
                    { 3, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3, new DateOnly(2000, 1, 1), true, null, null, null, null, 1 },
                    { 4, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4, new DateOnly(2000, 1, 1), true, null, null, null, null, 1 }
                });

            migrationBuilder.InsertData(
                schema: "sec",
                table: "Permission",
                columns: new[] { "Id", "Code", "CreatedAt", "CreatedBy", "IsExport", "Name", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 501, "EXM.Scale.Manage", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Change the grading scale", null, null },
                    { 502, "EXM.Event.Manage", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Create examinations", null, null },
                    { 503, "EXM.Schedule.Manage", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Prepare the exam routine, halls, seats and invigilators", null, null },
                    { 504, "EXM.Schedule.Publish", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Publish the exam routine and seat plan", null, null },
                    { 505, "EXM.Schedule.View", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "See exam routines and seat plans", null, null },
                    { 506, "EXM.Committee.Manage", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Record examination committees", null, null },
                    { 507, "EXM.Committee.View", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "See examination committees", null, null },
                    { 508, "EXM.Duty.Assign", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Assign setters, examiners and tabulators", null, null },
                    { 509, "EXM.Entry.View", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "See exam entry forms and admit cards", null, null },
                    { 510, "EXM.Attendance.Record", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Record the attendance at examinations", null, null },
                    { 511, "EXM.InCourseMark.Enter", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Enter in-course marks", null, null },
                    { 512, "EXM.MakeUpTest.Request", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Enter requests for make-up tests", null, null },
                    { 513, "EXM.MakeUpTest.Approve", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Approve make-up tests", null, null },
                    { 514, "EXM.ExaminerMark.Enter", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Enter marks as an examiner", null, null },
                    { 515, "EXM.Tabulation.Check", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Check results as a tabulator", null, null },
                    { 516, "EXM.Result.Submit", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Submit results", null, null },
                    { 517, "EXM.Result.Publish", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Publish results", null, null },
                    { 518, "EXM.Result.Correct", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Correct published results", null, null },
                    { 519, "EXM.Result.View", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "See published results", null, null },
                    { 520, "EXM.Result.Export", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Export results", null, null },
                    { 521, "EXM.UnfairMeans.Record", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Record unfair means", null, null },
                    { 522, "EXM.Rescrutiny.Decide", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Decide on re-scrutiny", null, null },
                    { 523, "EXM.Document.Issue", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Issue grade sheets, transcripts and certificates", null, null }
                });

            migrationBuilder.InsertData(
                schema: "exm",
                table: "GradingScaleGrade",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "GradePoint", "GradingScaleId", "LetterGrade", "LowerBound", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4.00m, 1, "A+", 80m, null, null },
                    { 2, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3.75m, 1, "A", 75m, null, null },
                    { 3, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3.50m, 1, "A-", 70m, null, null },
                    { 4, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3.25m, 1, "B+", 65m, null, null },
                    { 5, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3.00m, 1, "B", 60m, null, null },
                    { 6, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2.75m, 1, "B-", 55m, null, null },
                    { 7, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2.50m, 1, "C+", 50m, null, null },
                    { 8, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2.25m, 1, "C", 45m, null, null },
                    { 9, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2.00m, 1, "D", 40m, null, null },
                    { 10, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 0.00m, 1, "F", 0m, null, null },
                    { 11, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4.00m, 2, "A+", 80m, null, null },
                    { 12, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3.75m, 2, "A", 75m, null, null },
                    { 13, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3.50m, 2, "A-", 70m, null, null },
                    { 14, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3.25m, 2, "B+", 65m, null, null },
                    { 15, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3.00m, 2, "B", 60m, null, null },
                    { 16, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2.75m, 2, "B-", 55m, null, null },
                    { 17, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2.50m, 2, "C+", 50m, null, null },
                    { 18, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2.25m, 2, "C", 45m, null, null },
                    { 19, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2.00m, 2, "D", 40m, null, null },
                    { 20, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 0.00m, 2, "F", 0m, null, null },
                    { 21, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4.00m, 3, "A+", 80m, null, null },
                    { 22, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3.75m, 3, "A", 75m, null, null },
                    { 23, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3.50m, 3, "A-", 70m, null, null },
                    { 24, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3.25m, 3, "B+", 65m, null, null },
                    { 25, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3.00m, 3, "B", 60m, null, null },
                    { 26, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2.75m, 3, "B-", 55m, null, null },
                    { 27, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2.50m, 3, "C+", 50m, null, null },
                    { 28, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2.25m, 3, "C", 45m, null, null },
                    { 29, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2.00m, 3, "D", 40m, null, null },
                    { 30, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 0.00m, 3, "F", 0m, null, null },
                    { 31, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4.00m, 4, "A+", 80m, null, null },
                    { 32, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3.75m, 4, "A", 75m, null, null },
                    { 33, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3.50m, 4, "A-", 70m, null, null },
                    { 34, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3.25m, 4, "B+", 65m, null, null },
                    { 35, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3.00m, 4, "B", 60m, null, null },
                    { 36, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2.75m, 4, "B-", 55m, null, null },
                    { 37, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2.50m, 4, "C+", 50m, null, null },
                    { 38, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2.25m, 4, "C", 45m, null, null },
                    { 39, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2.00m, 4, "D", 40m, null, null },
                    { 40, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 0.00m, 4, "F", 0m, null, null }
                });

            migrationBuilder.InsertData(
                schema: "sec",
                table: "RolePermission",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "IsAllowed", "PermissionId", "RoleId", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 50111, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 501, 11, null, null },
                    { 50211, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 502, 11, null, null },
                    { 50311, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 503, 11, null, null },
                    { 50312, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 503, 12, null, null },
                    { 50411, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 504, 11, null, null },
                    { 50505, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 505, 5, null, null },
                    { 50506, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 505, 6, null, null },
                    { 50511, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 505, 11, null, null },
                    { 50512, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 505, 12, null, null },
                    { 50513, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 505, 13, null, null },
                    { 50605, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 506, 5, null, null },
                    { 50705, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 507, 5, null, null },
                    { 50706, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 507, 6, null, null },
                    { 50711, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 507, 11, null, null },
                    { 50712, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 507, 12, null, null },
                    { 50807, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 508, 7, null, null },
                    { 50905, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 509, 5, null, null },
                    { 50906, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 509, 6, null, null },
                    { 50911, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 509, 11, null, null },
                    { 50912, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 509, 12, null, null },
                    { 51012, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 510, 12, null, null },
                    { 51103, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 511, 3, null, null },
                    { 51206, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 512, 6, null, null },
                    { 51305, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 513, 5, null, null },
                    { 51403, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 514, 3, null, null },
                    { 51409, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 514, 9, null, null },
                    { 51510, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 515, 10, null, null },
                    { 51607, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 516, 7, null, null },
                    { 51711, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 517, 11, null, null },
                    { 51811, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 518, 11, null, null },
                    { 51905, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 519, 5, null, null },
                    { 51906, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 519, 6, null, null },
                    { 51911, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 519, 11, null, null },
                    { 51912, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 519, 12, null, null },
                    { 51913, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 519, 13, null, null },
                    { 52005, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 520, 5, null, null },
                    { 52011, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 520, 11, null, null },
                    { 52012, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 520, 12, null, null },
                    { 52111, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 521, 11, null, null },
                    { 52112, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 521, 12, null, null },
                    { 52207, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 522, 7, null, null },
                    { 52311, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 523, 11, null, null }
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_CalendarEvent_EventType",
                schema: "aca",
                table: "CalendarEvent",
                sql: "[EventType] IN (N'Teaching', N'Registration', N'LateRegistration', N'LastRegistrationDay', N'AttendanceLock', N'ExamEntryForm', N'LateExamEntryForm', N'PreparatoryLeave', N'ExaminationPeriod', N'MakeUpDays', N'ResultDue', N'SemesterFeeDue', N'ExaminationFeeDue', N'Holiday', N'SpecialExamEntryForm', N'SpecialExamination')");

            migrationBuilder.CreateIndex(
                name: "IX_AdmitCard_ExamEntryFormId",
                schema: "exm",
                table: "AdmitCard",
                column: "ExamEntryFormId");

            migrationBuilder.CreateIndex(
                name: "UX_AdmitCard_CardNo",
                schema: "exm",
                table: "AdmitCard",
                column: "CardNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_AdmitCard_ExamEntryFormId",
                schema: "exm",
                table: "AdmitCard",
                column: "ExamEntryFormId",
                unique: true,
                filter: "[RevokedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CgpaDifference_ImportBatchId_SettledAt",
                schema: "exm",
                table: "CgpaDifference",
                columns: new[] { "ImportBatchId", "SettledAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CgpaDifference_SettledBy",
                schema: "exm",
                table: "CgpaDifference",
                column: "SettledBy");

            migrationBuilder.CreateIndex(
                name: "IX_CgpaDifference_StudentId",
                schema: "exm",
                table: "CgpaDifference",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "UX_CgpaDifference_SemesterResultId",
                schema: "exm",
                table: "CgpaDifference",
                column: "SemesterResultId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CourseResult_AcademicTermId",
                schema: "exm",
                table: "CourseResult",
                column: "AcademicTermId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseResult_ApprovalRecordId",
                schema: "exm",
                table: "CourseResult",
                column: "ApprovalRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseResult_AttendanceScaleId",
                schema: "exm",
                table: "CourseResult",
                column: "AttendanceScaleId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseResult_CurriculumCourseId_LetterGrade",
                schema: "exm",
                table: "CourseResult",
                columns: new[] { "CurriculumCourseId", "LetterGrade" });

            migrationBuilder.CreateIndex(
                name: "IX_CourseResult_ExamEntryCourseId",
                schema: "exm",
                table: "CourseResult",
                column: "ExamEntryCourseId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseResult_GradingScaleId",
                schema: "exm",
                table: "CourseResult",
                column: "GradingScaleId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseResult_ImportBatchId",
                schema: "exm",
                table: "CourseResult",
                column: "ImportBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseResult_ResultSheetId",
                schema: "exm",
                table: "CourseResult",
                column: "ResultSheetId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseResult_Status",
                schema: "exm",
                table: "CourseResult",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_CourseResult_StudentId_AcademicTermId",
                schema: "exm",
                table: "CourseResult",
                columns: new[] { "StudentId", "AcademicTermId" });

            migrationBuilder.CreateIndex(
                name: "UX_CourseResult_Current",
                schema: "exm",
                table: "CourseResult",
                columns: new[] { "StudentId", "CurriculumCourseId", "AttemptNo" },
                unique: true,
                filter: "[IsCurrent] = 1");

            migrationBuilder.CreateIndex(
                name: "UX_CourseResult_SupersedesId",
                schema: "exm",
                table: "CourseResult",
                column: "SupersedesId",
                unique: true,
                filter: "[SupersedesId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_CourseResult_Version",
                schema: "exm",
                table: "CourseResult",
                columns: new[] { "StudentId", "CurriculumCourseId", "AttemptNo", "VersionNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_CourseResultComponent_CourseResultId_ComponentType",
                schema: "exm",
                table: "CourseResultComponent",
                columns: new[] { "CourseResultId", "ComponentType" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExamBar_ApprovalRecordId",
                schema: "exm",
                table: "ExamBar",
                column: "ApprovalRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamBar_ExamEventId",
                schema: "exm",
                table: "ExamBar",
                column: "ExamEventId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamBar_LiftApprovalRecordId",
                schema: "exm",
                table: "ExamBar",
                column: "LiftApprovalRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamBar_StudentId",
                schema: "exm",
                table: "ExamBar",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "UX_ExamBar_StudentId_ExamEventId",
                schema: "exm",
                table: "ExamBar",
                columns: new[] { "StudentId", "ExamEventId" },
                unique: true,
                filter: "[LiftedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ExamCommittee_AcademicTermId",
                schema: "exm",
                table: "ExamCommittee",
                column: "AcademicTermId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamCommittee_ApprovalRecordId",
                schema: "exm",
                table: "ExamCommittee",
                column: "ApprovalRecordId");

            migrationBuilder.CreateIndex(
                name: "UX_ExamCommittee_BatchId_AcademicTermId",
                schema: "exm",
                table: "ExamCommittee",
                columns: new[] { "BatchId", "AcademicTermId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExamCommitteeMember_ApprovalRecordId",
                schema: "exm",
                table: "ExamCommitteeMember",
                column: "ApprovalRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamCommitteeMember_ExamCommitteeId",
                schema: "exm",
                table: "ExamCommitteeMember",
                column: "ExamCommitteeId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamCommitteeMember_ExternalExaminerId_EndedAt",
                schema: "exm",
                table: "ExamCommitteeMember",
                columns: new[] { "ExternalExaminerId", "EndedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ExamCommitteeMember_FacultyId_EndedAt",
                schema: "exm",
                table: "ExamCommitteeMember",
                columns: new[] { "FacultyId", "EndedAt" });

            migrationBuilder.CreateIndex(
                name: "UX_ExamCommitteeMember_Chairman",
                schema: "exm",
                table: "ExamCommitteeMember",
                column: "ExamCommitteeId",
                unique: true,
                filter: "[MemberRole] = N'Chairman' AND [EndedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_ExamCommitteeMember_External",
                schema: "exm",
                table: "ExamCommitteeMember",
                column: "ExamCommitteeId",
                unique: true,
                filter: "[MemberRole] = N'External' AND [EndedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_ExamCommitteeMember_Faculty",
                schema: "exm",
                table: "ExamCommitteeMember",
                columns: new[] { "ExamCommitteeId", "FacultyId" },
                unique: true,
                filter: "[FacultyId] IS NOT NULL AND [EndedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_ExamCommitteeMember_ReplacesId",
                schema: "exm",
                table: "ExamCommitteeMember",
                column: "ReplacesId",
                unique: true,
                filter: "[ReplacesId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ExamCourse_CurriculumCourseId",
                schema: "exm",
                table: "ExamCourse",
                column: "CurriculumCourseId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamCourse_ExamCommitteeId",
                schema: "exm",
                table: "ExamCourse",
                column: "ExamCommitteeId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamCourse_ExamEventId",
                schema: "exm",
                table: "ExamCourse",
                column: "ExamEventId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamCourse_MarkSchemeVersionId",
                schema: "exm",
                table: "ExamCourse",
                column: "MarkSchemeVersionId");

            migrationBuilder.CreateIndex(
                name: "UX_ExamCourse_ExamEventId_CurriculumCourseId",
                schema: "exm",
                table: "ExamCourse",
                columns: new[] { "ExamEventId", "CurriculumCourseId" },
                unique: true,
                filter: "[CancelledAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ExamDuty_ExamCommitteeId_DutyType",
                schema: "exm",
                table: "ExamDuty",
                columns: new[] { "ExamCommitteeId", "DutyType" });

            migrationBuilder.CreateIndex(
                name: "IX_ExamDuty_ExamCourseId",
                schema: "exm",
                table: "ExamDuty",
                column: "ExamCourseId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamDuty_ExternalExaminerId_EndedAt",
                schema: "exm",
                table: "ExamDuty",
                columns: new[] { "ExternalExaminerId", "EndedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ExamDuty_FacultyId_EndedAt",
                schema: "exm",
                table: "ExamDuty",
                columns: new[] { "FacultyId", "EndedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ExamDuty_SectionId",
                schema: "exm",
                table: "ExamDuty",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "UX_ExamDuty_Examiner",
                schema: "exm",
                table: "ExamDuty",
                columns: new[] { "ExamCourseId", "DutyType", "PaperPart", "SectionId" },
                unique: true,
                filter: "[EndedAt] IS NULL AND [DutyType] IN (N'FirstExaminer', N'SecondExaminer')");

            migrationBuilder.CreateIndex(
                name: "UX_ExamDuty_External",
                schema: "exm",
                table: "ExamDuty",
                columns: new[] { "ExamCommitteeId", "ExamCourseId", "DutyType", "PaperPart", "SectionId", "ExternalExaminerId" },
                unique: true,
                filter: "[EndedAt] IS NULL AND [ExternalExaminerId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_ExamDuty_Faculty",
                schema: "exm",
                table: "ExamDuty",
                columns: new[] { "ExamCommitteeId", "ExamCourseId", "DutyType", "PaperPart", "SectionId", "FacultyId" },
                unique: true,
                filter: "[EndedAt] IS NULL AND [FacultyId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ExamEntryCourse_CourseFeeDueId",
                schema: "exm",
                table: "ExamEntryCourse",
                column: "CourseFeeDueId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamEntryCourse_EarlierResultId",
                schema: "exm",
                table: "ExamEntryCourse",
                column: "EarlierResultId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamEntryCourse_EntryType",
                schema: "exm",
                table: "ExamEntryCourse",
                column: "EntryType");

            migrationBuilder.CreateIndex(
                name: "IX_ExamEntryCourse_ExamCourseId_ExamEventId",
                schema: "exm",
                table: "ExamEntryCourse",
                columns: new[] { "ExamCourseId", "ExamEventId" });

            migrationBuilder.CreateIndex(
                name: "IX_ExamEntryCourse_ExamEntryFormId_ExamEventId",
                schema: "exm",
                table: "ExamEntryCourse",
                columns: new[] { "ExamEntryFormId", "ExamEventId" });

            migrationBuilder.CreateIndex(
                name: "IX_ExamEntryCourse_MakeUpSittingId_ExamCourseId",
                schema: "exm",
                table: "ExamEntryCourse",
                columns: new[] { "MakeUpSittingId", "ExamCourseId" });

            migrationBuilder.CreateIndex(
                name: "IX_ExamEntryCourse_MarkingSectionId",
                schema: "exm",
                table: "ExamEntryCourse",
                column: "MarkingSectionId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamEntryCourse_OfferingId",
                schema: "exm",
                table: "ExamEntryCourse",
                column: "OfferingId");

            migrationBuilder.CreateIndex(
                name: "UX_ExamEntryCourse_Line",
                schema: "exm",
                table: "ExamEntryCourse",
                columns: new[] { "ExamEntryFormId", "ExamCourseId", "EarlierResultId" },
                unique: true,
                filter: "[RemovedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ExamEntryForm_ExamEventId",
                schema: "exm",
                table: "ExamEntryForm",
                column: "ExamEventId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamEntryForm_ExamFeeDueId",
                schema: "exm",
                table: "ExamEntryForm",
                column: "ExamFeeDueId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamEntryForm_LateFineDueId",
                schema: "exm",
                table: "ExamEntryForm",
                column: "LateFineDueId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamEntryForm_StudentId",
                schema: "exm",
                table: "ExamEntryForm",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "UX_ExamEntryForm_ExamEventId_StudentId",
                schema: "exm",
                table: "ExamEntryForm",
                columns: new[] { "ExamEventId", "StudentId" },
                unique: true,
                filter: "[CancelledAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ExamEvent_AcademicTermId",
                schema: "exm",
                table: "ExamEvent",
                column: "AcademicTermId");

            migrationBuilder.CreateIndex(
                name: "UX_ExamEvent_AcademicTermId_EventType",
                schema: "exm",
                table: "ExamEvent",
                columns: new[] { "AcademicTermId", "EventType" },
                unique: true,
                filter: "[CancelledAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_ExamEvent_Name",
                schema: "exm",
                table: "ExamEvent",
                column: "Name",
                unique: true,
                filter: "[CancelledAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ExamHall_ExamSlotId",
                schema: "exm",
                table: "ExamHall",
                column: "ExamSlotId");

            migrationBuilder.CreateIndex(
                name: "IX_ExamHall_RoomId",
                schema: "exm",
                table: "ExamHall",
                column: "RoomId");

            migrationBuilder.CreateIndex(
                name: "UX_ExamHall_ExamSlotId_RoomId",
                schema: "exm",
                table: "ExamHall",
                columns: new[] { "ExamSlotId", "RoomId" },
                unique: true,
                filter: "[ReleasedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ExaminerMark_ExamDutyId_SubmittedAt",
                schema: "exm",
                table: "ExaminerMark",
                columns: new[] { "ExamDutyId", "SubmittedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ExaminerMark_ExamEntryCourseId",
                schema: "exm",
                table: "ExaminerMark",
                column: "ExamEntryCourseId");

            migrationBuilder.CreateIndex(
                name: "UX_ExaminerMark_Current",
                schema: "exm",
                table: "ExaminerMark",
                columns: new[] { "ExamEntryCourseId", "ExamDutyId", "ComponentType" },
                unique: true,
                filter: "[IsCurrent] = 1");

            migrationBuilder.CreateIndex(
                name: "UX_ExaminerMark_SupersedesId",
                schema: "exm",
                table: "ExaminerMark",
                column: "SupersedesId",
                unique: true,
                filter: "[SupersedesId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ExamSitting_ExamCourseId_ExamEventId",
                schema: "exm",
                table: "ExamSitting",
                columns: new[] { "ExamCourseId", "ExamEventId" });

            migrationBuilder.CreateIndex(
                name: "IX_ExamSitting_ExamSlotId_ExamEventId",
                schema: "exm",
                table: "ExamSitting",
                columns: new[] { "ExamSlotId", "ExamEventId" });

            migrationBuilder.CreateIndex(
                name: "UX_ExamSitting_ExamCourseId_Ordinary",
                schema: "exm",
                table: "ExamSitting",
                column: "ExamCourseId",
                unique: true,
                filter: "[IsMakeUp] = 0 AND [CancelledAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_ExamSitting_ExamSlotId_ExamCourseId",
                schema: "exm",
                table: "ExamSitting",
                columns: new[] { "ExamSlotId", "ExamCourseId" },
                unique: true,
                filter: "[CancelledAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ExamSlot_ExamDate",
                schema: "exm",
                table: "ExamSlot",
                column: "ExamDate");

            migrationBuilder.CreateIndex(
                name: "IX_ExamSlot_ExamEventId",
                schema: "exm",
                table: "ExamSlot",
                column: "ExamEventId");

            migrationBuilder.CreateIndex(
                name: "UX_ExamSlot_ExamEventId_ExamDate_StartTime_EndTime",
                schema: "exm",
                table: "ExamSlot",
                columns: new[] { "ExamEventId", "ExamDate", "StartTime", "EndTime" },
                unique: true,
                filter: "[CancelledAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_GradingScale_ApprovalRecordId",
                schema: "exm",
                table: "GradingScale",
                column: "ApprovalRecordId");

            migrationBuilder.CreateIndex(
                name: "UX_GradingScale_DepartmentId_EffectiveFrom",
                schema: "exm",
                table: "GradingScale",
                columns: new[] { "DepartmentId", "EffectiveFrom" },
                unique: true,
                filter: "[IsCurrent] = 1");

            migrationBuilder.CreateIndex(
                name: "UX_GradingScale_DepartmentId_VersionNo",
                schema: "exm",
                table: "GradingScale",
                columns: new[] { "DepartmentId", "VersionNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_GradingScale_SupersedesId",
                schema: "exm",
                table: "GradingScale",
                column: "SupersedesId",
                unique: true,
                filter: "[SupersedesId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_GradingScaleGrade_GradingScaleId_LetterGrade",
                schema: "exm",
                table: "GradingScaleGrade",
                columns: new[] { "GradingScaleId", "LetterGrade" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_GradingScaleGrade_GradingScaleId_LowerBound",
                schema: "exm",
                table: "GradingScaleGrade",
                columns: new[] { "GradingScaleId", "LowerBound" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InCourseAssessment_OfferingId",
                schema: "exm",
                table: "InCourseAssessment",
                column: "OfferingId");

            migrationBuilder.CreateIndex(
                name: "UX_InCourseAssessment_OfferingId_ComponentType_AssessmentNo",
                schema: "exm",
                table: "InCourseAssessment",
                columns: new[] { "OfferingId", "ComponentType", "AssessmentNo" },
                unique: true,
                filter: "[CancelledAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_InCourseMark_StudentId",
                schema: "exm",
                table: "InCourseMark",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "UX_InCourseMark_InCourseAssessmentId_StudentId",
                schema: "exm",
                table: "InCourseMark",
                columns: new[] { "InCourseAssessmentId", "StudentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_InCourseMark_MakeUpTestId",
                schema: "exm",
                table: "InCourseMark",
                column: "MakeUpTestId",
                unique: true,
                filter: "[MakeUpTestId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_InvigilationDuty_ExamHallId_ExamSlotId",
                schema: "exm",
                table: "InvigilationDuty",
                columns: new[] { "ExamHallId", "ExamSlotId" });

            migrationBuilder.CreateIndex(
                name: "IX_InvigilationDuty_FacultyId_EndedAt",
                schema: "exm",
                table: "InvigilationDuty",
                columns: new[] { "FacultyId", "EndedAt" });

            migrationBuilder.CreateIndex(
                name: "UX_InvigilationDuty_ExamSlotId_FacultyId",
                schema: "exm",
                table: "InvigilationDuty",
                columns: new[] { "ExamSlotId", "FacultyId" },
                unique: true,
                filter: "[EndedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_IssuedDocument_FileDocumentId",
                schema: "exm",
                table: "IssuedDocument",
                column: "FileDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_IssuedDocument_ReplacesId",
                schema: "exm",
                table: "IssuedDocument",
                column: "ReplacesId");

            migrationBuilder.CreateIndex(
                name: "IX_IssuedDocument_SemesterResultId",
                schema: "exm",
                table: "IssuedDocument",
                column: "SemesterResultId");

            migrationBuilder.CreateIndex(
                name: "IX_IssuedDocument_StudentId_DocumentType",
                schema: "exm",
                table: "IssuedDocument",
                columns: new[] { "StudentId", "DocumentType" });

            migrationBuilder.CreateIndex(
                name: "UX_IssuedDocument_DocumentNo",
                schema: "exm",
                table: "IssuedDocument",
                column: "DocumentNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_IssuedDocument_QrToken",
                schema: "exm",
                table: "IssuedDocument",
                column: "QrToken",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MakeUpTest_ApprovalRecordId",
                schema: "exm",
                table: "MakeUpTest",
                column: "ApprovalRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_MakeUpTest_DecidedBy",
                schema: "exm",
                table: "MakeUpTest",
                column: "DecidedBy");

            migrationBuilder.CreateIndex(
                name: "IX_MakeUpTest_EvidenceDocumentId",
                schema: "exm",
                table: "MakeUpTest",
                column: "EvidenceDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_MakeUpTest_InCourseAssessmentId_OfferingId",
                schema: "exm",
                table: "MakeUpTest",
                columns: new[] { "InCourseAssessmentId", "OfferingId" });

            migrationBuilder.CreateIndex(
                name: "IX_MakeUpTest_Status",
                schema: "exm",
                table: "MakeUpTest",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_MakeUpTest_StudentId",
                schema: "exm",
                table: "MakeUpTest",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "UX_MakeUpTest_OfferingId_StudentId",
                schema: "exm",
                table: "MakeUpTest",
                columns: new[] { "OfferingId", "StudentId" },
                unique: true,
                filter: "[Status] <> N'Refused'");

            migrationBuilder.CreateIndex(
                name: "IX_MarkQuery_AskedUserId_AnsweredAt",
                schema: "exm",
                table: "MarkQuery",
                columns: new[] { "AskedUserId", "AnsweredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_MarkQuery_ExamDutyId",
                schema: "exm",
                table: "MarkQuery",
                column: "ExamDutyId");

            migrationBuilder.CreateIndex(
                name: "IX_MarkQuery_ExamEntryCourseId",
                schema: "exm",
                table: "MarkQuery",
                column: "ExamEntryCourseId");

            migrationBuilder.CreateIndex(
                name: "IX_MarkQuery_ResultSheetId_AnsweredAt",
                schema: "exm",
                table: "MarkQuery",
                columns: new[] { "ResultSheetId", "AnsweredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_OutcomeAttainment_CourseOutcomeId",
                schema: "exm",
                table: "OutcomeAttainment",
                column: "CourseOutcomeId");

            migrationBuilder.CreateIndex(
                name: "UX_OutcomeAttainment_OfferingId_CourseOutcomeId",
                schema: "exm",
                table: "OutcomeAttainment",
                columns: new[] { "OfferingId", "CourseOutcomeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OutcomeItem_CourseOutcomeId",
                schema: "exm",
                table: "OutcomeItem",
                column: "CourseOutcomeId");

            migrationBuilder.CreateIndex(
                name: "IX_OutcomeItem_InCourseAssessmentId",
                schema: "exm",
                table: "OutcomeItem",
                column: "InCourseAssessmentId");

            migrationBuilder.CreateIndex(
                name: "UX_OutcomeItem",
                schema: "exm",
                table: "OutcomeItem",
                columns: new[] { "OfferingId", "CourseOutcomeId", "ComponentType", "InCourseAssessmentId", "QuestionLabel" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OutcomeItemMark_StudentId",
                schema: "exm",
                table: "OutcomeItemMark",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "UX_OutcomeItemMark_OutcomeItemId_StudentId",
                schema: "exm",
                table: "OutcomeItemMark",
                columns: new[] { "OutcomeItemId", "StudentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RescrutinyRequest_CourseResultId",
                schema: "exm",
                table: "RescrutinyRequest",
                column: "CourseResultId");

            migrationBuilder.CreateIndex(
                name: "IX_RescrutinyRequest_Outcome",
                schema: "exm",
                table: "RescrutinyRequest",
                column: "Outcome");

            migrationBuilder.CreateIndex(
                name: "UX_RescrutinyRequest_CourseResultId_Open",
                schema: "exm",
                table: "RescrutinyRequest",
                column: "CourseResultId",
                unique: true,
                filter: "[Outcome] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_RescrutinyRequest_FeeDueId",
                schema: "exm",
                table: "RescrutinyRequest",
                column: "FeeDueId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_RescrutinyRequest_NewCourseResultId",
                schema: "exm",
                table: "RescrutinyRequest",
                column: "NewCourseResultId",
                unique: true,
                filter: "[NewCourseResultId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ResultSheet_ExamCommitteeId",
                schema: "exm",
                table: "ResultSheet",
                column: "ExamCommitteeId");

            migrationBuilder.CreateIndex(
                name: "IX_ResultSheet_PublishedBy",
                schema: "exm",
                table: "ResultSheet",
                column: "PublishedBy");

            migrationBuilder.CreateIndex(
                name: "IX_ResultSheet_Status",
                schema: "exm",
                table: "ResultSheet",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_ResultSheet_SubmittedBy",
                schema: "exm",
                table: "ResultSheet",
                column: "SubmittedBy");

            migrationBuilder.CreateIndex(
                name: "UX_ResultSheet_ExamEventId_ExamCommitteeId",
                schema: "exm",
                table: "ResultSheet",
                columns: new[] { "ExamEventId", "ExamCommitteeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SeatAllocation_ExamHallId_ExamSlotId",
                schema: "exm",
                table: "SeatAllocation",
                columns: new[] { "ExamHallId", "ExamSlotId" });

            migrationBuilder.CreateIndex(
                name: "IX_SeatAllocation_ExamSittingId_ExamSlotId",
                schema: "exm",
                table: "SeatAllocation",
                columns: new[] { "ExamSittingId", "ExamSlotId" });

            migrationBuilder.CreateIndex(
                name: "UX_SeatAllocation_ExamEntryCourseId",
                schema: "exm",
                table: "SeatAllocation",
                column: "ExamEntryCourseId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_SeatAllocation_Seat",
                schema: "exm",
                table: "SeatAllocation",
                columns: new[] { "ExamHallId", "SeatRow", "SeatColumn" },
                unique: true,
                filter: "[ExamHallId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SemesterResult_AcademicTermId_YearNo_SemesterNo",
                schema: "exm",
                table: "SemesterResult",
                columns: new[] { "AcademicTermId", "YearNo", "SemesterNo" });

            migrationBuilder.CreateIndex(
                name: "IX_SemesterResult_ImportBatchId",
                schema: "exm",
                table: "SemesterResult",
                column: "ImportBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_SemesterResult_ResultSheetId",
                schema: "exm",
                table: "SemesterResult",
                column: "ResultSheetId");

            migrationBuilder.CreateIndex(
                name: "IX_SemesterResult_Status",
                schema: "exm",
                table: "SemesterResult",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "UX_SemesterResult_Current",
                schema: "exm",
                table: "SemesterResult",
                columns: new[] { "StudentId", "AcademicTermId", "IsSpecial" },
                unique: true,
                filter: "[IsCurrent] = 1");

            migrationBuilder.CreateIndex(
                name: "UX_SemesterResult_SupersedesId",
                schema: "exm",
                table: "SemesterResult",
                column: "SupersedesId",
                unique: true,
                filter: "[SupersedesId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_SemesterResult_Version",
                schema: "exm",
                table: "SemesterResult",
                columns: new[] { "StudentId", "AcademicTermId", "IsSpecial", "VersionNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StudentWorkDuty_CurriculumCourseId",
                schema: "exm",
                table: "StudentWorkDuty",
                column: "CurriculumCourseId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentWorkDuty_ExternalExaminerId_EndedAt",
                schema: "exm",
                table: "StudentWorkDuty",
                columns: new[] { "ExternalExaminerId", "EndedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentWorkDuty_FacultyId_EndedAt",
                schema: "exm",
                table: "StudentWorkDuty",
                columns: new[] { "FacultyId", "EndedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_StudentWorkDuty_StudentId",
                schema: "exm",
                table: "StudentWorkDuty",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "UX_StudentWorkDuty_Examiner",
                schema: "exm",
                table: "StudentWorkDuty",
                columns: new[] { "StudentId", "CurriculumCourseId", "DutyType" },
                unique: true,
                filter: "[EndedAt] IS NULL AND [DutyType] <> N'BoardMember'");

            migrationBuilder.CreateIndex(
                name: "UX_StudentWorkDuty_External",
                schema: "exm",
                table: "StudentWorkDuty",
                columns: new[] { "StudentId", "CurriculumCourseId", "DutyType", "ExternalExaminerId" },
                unique: true,
                filter: "[EndedAt] IS NULL AND [ExternalExaminerId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_StudentWorkDuty_Faculty",
                schema: "exm",
                table: "StudentWorkDuty",
                columns: new[] { "StudentId", "CurriculumCourseId", "DutyType", "FacultyId" },
                unique: true,
                filter: "[EndedAt] IS NULL AND [FacultyId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_StudentWorkMark_ExamEntryCourseId",
                schema: "exm",
                table: "StudentWorkMark",
                column: "ExamEntryCourseId");

            migrationBuilder.CreateIndex(
                name: "IX_StudentWorkMark_StudentWorkDutyId",
                schema: "exm",
                table: "StudentWorkMark",
                column: "StudentWorkDutyId");

            migrationBuilder.CreateIndex(
                name: "UX_StudentWorkMark_Current",
                schema: "exm",
                table: "StudentWorkMark",
                columns: new[] { "ExamEntryCourseId", "StudentWorkDutyId", "ComponentType" },
                unique: true,
                filter: "[IsCurrent] = 1");

            migrationBuilder.CreateIndex(
                name: "UX_StudentWorkMark_SupersedesId",
                schema: "exm",
                table: "StudentWorkMark",
                column: "SupersedesId",
                unique: true,
                filter: "[SupersedesId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_TabulationCheck_ExamDutyId",
                schema: "exm",
                table: "TabulationCheck",
                column: "ExamDutyId");

            migrationBuilder.CreateIndex(
                name: "UX_TabulationCheck_ResultSheetId_RoundNo_ExamDutyId",
                schema: "exm",
                table: "TabulationCheck",
                columns: new[] { "ResultSheetId", "RoundNo", "ExamDutyId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ThirdExaminerCase_ExamDutyId",
                schema: "exm",
                table: "ThirdExaminerCase",
                column: "ExamDutyId");

            migrationBuilder.CreateIndex(
                name: "IX_ThirdExaminerCase_ExamEntryCourseId",
                schema: "exm",
                table: "ThirdExaminerCase",
                column: "ExamEntryCourseId");

            migrationBuilder.CreateIndex(
                name: "IX_ThirdExaminerCase_FirstMarkId",
                schema: "exm",
                table: "ThirdExaminerCase",
                column: "FirstMarkId");

            migrationBuilder.CreateIndex(
                name: "IX_ThirdExaminerCase_SecondMarkId",
                schema: "exm",
                table: "ThirdExaminerCase",
                column: "SecondMarkId");

            migrationBuilder.CreateIndex(
                name: "UX_ThirdExaminerCase_ExamEntryCourseId_PaperPart",
                schema: "exm",
                table: "ThirdExaminerCase",
                columns: new[] { "ExamEntryCourseId", "PaperPart" },
                unique: true,
                filter: "[ClosedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_UnfairMeansCase_ApprovalRecordId",
                schema: "exm",
                table: "UnfairMeansCase",
                column: "ApprovalRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_UnfairMeansCase_Effect",
                schema: "exm",
                table: "UnfairMeansCase",
                column: "Effect");

            migrationBuilder.CreateIndex(
                name: "IX_UnfairMeansCase_ExamEntryCourseId",
                schema: "exm",
                table: "UnfairMeansCase",
                column: "ExamEntryCourseId");

            migrationBuilder.CreateIndex(
                name: "IX_UnfairMeansCase_ReportDocumentId",
                schema: "exm",
                table: "UnfairMeansCase",
                column: "ReportDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_UnfairMeansCase_StudentStatusHistoryId",
                schema: "exm",
                table: "UnfairMeansCase",
                column: "StudentStatusHistoryId");

            migrationBuilder.CreateIndex(
                name: "UX_UnfairMeansCase_ExamEntryCourseId",
                schema: "exm",
                table: "UnfairMeansCase",
                column: "ExamEntryCourseId",
                unique: true,
                filter: "[Effect] IS NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_CourseResult_ExamEntryCourse",
                schema: "exm",
                table: "CourseResult",
                column: "ExamEntryCourseId",
                principalSchema: "exm",
                principalTable: "ExamEntryCourse",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ExamEntryCourse_ExamEntryForm",
                schema: "exm",
                table: "ExamEntryCourse");

            migrationBuilder.DropForeignKey(
                name: "FK_CourseResult_ExamEntryCourse",
                schema: "exm",
                table: "CourseResult");

            migrationBuilder.DropTable(
                name: "AdmitCard",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "CgpaDifference",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "CourseResultComponent",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "ExamBar",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "ExamCommitteeMember",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "GradingScaleGrade",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "InCourseMark",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "InvigilationDuty",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "IssuedDocument",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "MarkQuery",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "OutcomeAttainment",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "OutcomeItemMark",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "RescrutinyRequest",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "SeatAllocation",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "StudentWorkMark",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "TabulationCheck",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "ThirdExaminerCase",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "UnfairMeansCase",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "MakeUpTest",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "SemesterResult",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "OutcomeItem",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "ExamHall",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "StudentWorkDuty",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "ExaminerMark",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "InCourseAssessment",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "ExamDuty",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "ExamEntryForm",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "ExamEntryCourse",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "CourseResult",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "ExamSitting",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "GradingScale",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "ResultSheet",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "ExamCourse",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "ExamSlot",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "ExamCommittee",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "ExamEvent",
                schema: "exm");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CalendarEvent_EventType",
                schema: "aca",
                table: "CalendarEvent");

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 50111);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 50211);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 50311);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 50312);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 50411);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 50505);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 50506);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 50511);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 50512);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 50513);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 50605);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 50705);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 50706);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 50711);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 50712);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 50807);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 50905);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 50906);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 50911);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 50912);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 51012);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 51103);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 51206);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 51305);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 51403);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 51409);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 51510);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 51607);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 51711);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 51811);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 51905);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 51906);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 51911);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 51912);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 51913);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 52005);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 52011);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 52012);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 52111);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 52112);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 52207);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 52311);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 501);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 502);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 503);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 504);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 505);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 506);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 507);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 508);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 509);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 510);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 511);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 512);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 513);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 514);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 515);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 516);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 517);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 518);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 519);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 520);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 521);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 522);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 523);

            migrationBuilder.AddCheckConstraint(
                name: "CK_CalendarEvent_EventType",
                schema: "aca",
                table: "CalendarEvent",
                sql: "[EventType] IN (N'Teaching', N'Registration', N'LateRegistration', N'LastRegistrationDay', N'AttendanceLock', N'ExamEntryForm', N'LateExamEntryForm', N'PreparatoryLeave', N'ExaminationPeriod', N'MakeUpDays', N'ResultDue', N'SemesterFeeDue', N'ExaminationFeeDue', N'Holiday')");
        }
    }
}
