using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace UA.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class ACA1_CurriculumCore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "exm");

            migrationBuilder.CreateTable(
                name: "AcademicTerm",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CalendarYear = table.Column<short>(type: "smallint", nullable: false),
                    SemesterNo = table.Column<byte>(type: "tinyint", nullable: false),
                    PublishedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AcademicTerm", x => x.Id);
                    table.CheckConstraint("CK_AcademicTerm_CalendarYear", "[CalendarYear] BETWEEN 2000 AND 2100");
                    table.CheckConstraint("CK_AcademicTerm_SemesterNo", "[SemesterNo] IN (1, 2)");
                    table.ForeignKey(
                        name: "FK_AcademicTerm_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AcademicTerm_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Course",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Course", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Course_Department",
                        column: x => x.DepartmentId,
                        principalSchema: "aca",
                        principalTable: "Department",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Course_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Course_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "MarkScheme",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "100000, 1"),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    CourseType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MarkScheme", x => x.Id);
                    table.UniqueConstraint("UX_MarkScheme_Id_CourseType", x => new { x.Id, x.CourseType });
                    table.CheckConstraint("CK_MarkScheme_CourseType", "[CourseType] IN (N'Theory', N'Sessional', N'ProjectThesis', N'Internship', N'VivaVoce')");
                    table.ForeignKey(
                        name: "FK_MarkScheme_Department",
                        column: x => x.DepartmentId,
                        principalSchema: "aca",
                        principalTable: "Department",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MarkScheme_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MarkScheme_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Program",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "100000, 1"),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Program", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Program_Department",
                        column: x => x.DepartmentId,
                        principalSchema: "aca",
                        principalTable: "Department",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Program_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Program_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Room",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Building = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    RoomType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Capacity = table.Column<short>(type: "smallint", nullable: false),
                    SeatRows = table.Column<byte>(type: "tinyint", nullable: true),
                    SeatColumns = table.Column<byte>(type: "tinyint", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Room", x => x.Id);
                    table.CheckConstraint("CK_Room_Capacity", "[Capacity] >= 1");
                    table.CheckConstraint("CK_Room_Hall", "[RoomType] <> N'ExaminationHall' OR ([SeatRows] IS NOT NULL AND [SeatColumns] IS NOT NULL AND [Capacity] <= CAST([SeatRows] AS int) * CAST([SeatColumns] AS int))");
                    table.CheckConstraint("CK_Room_RoomType", "[RoomType] IN (N'Classroom', N'Laboratory', N'ExaminationHall')");
                    table.CheckConstraint("CK_Room_Seats", "([SeatRows] IS NULL AND [SeatColumns] IS NULL) OR ([SeatRows] IS NOT NULL AND [SeatColumns] IS NOT NULL AND [SeatRows] >= 1 AND [SeatColumns] >= 1)");
                    table.ForeignKey(
                        name: "FK_Room_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Room_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "WeeklyHoliday",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "100000, 1"),
                    DayOfWeek = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeeklyHoliday", x => x.Id);
                    table.CheckConstraint("CK_WeeklyHoliday_DayOfWeek", "[DayOfWeek] IN (N'Sunday', N'Monday', N'Tuesday', N'Wednesday', N'Thursday', N'Friday', N'Saturday')");
                    table.CheckConstraint("CK_WeeklyHoliday_EffectiveTo", "[EffectiveTo] IS NULL OR [EffectiveTo] >= [EffectiveFrom]");
                    table.ForeignKey(
                        name: "FK_WeeklyHoliday_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_WeeklyHoliday_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CalendarEvent",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AcademicTermId = table.Column<int>(type: "int", nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CancelledAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CalendarEvent", x => x.Id);
                    table.CheckConstraint("CK_CalendarEvent_Cancelled", "[CancelledAt] IS NULL OR [EventType] = N'Holiday'");
                    table.CheckConstraint("CK_CalendarEvent_EndDate", "[EndDate] >= [StartDate]");
                    table.CheckConstraint("CK_CalendarEvent_EventType", "[EventType] IN (N'Teaching', N'Registration', N'LateRegistration', N'LastRegistrationDay', N'AttendanceLock', N'ExamEntryForm', N'LateExamEntryForm', N'PreparatoryLeave', N'ExaminationPeriod', N'MakeUpDays', N'ResultDue', N'SemesterFeeDue', N'ExaminationFeeDue', N'Holiday')");
                    table.CheckConstraint("CK_CalendarEvent_SingleDay", "[EventType] NOT IN (N'LastRegistrationDay', N'AttendanceLock', N'ResultDue', N'SemesterFeeDue', N'ExaminationFeeDue') OR [EndDate] = [StartDate]");
                    table.CheckConstraint("CK_CalendarEvent_Title", "([EventType] = N'Holiday' AND [Title] IS NOT NULL) OR ([EventType] <> N'Holiday' AND [Title] IS NULL)");
                    table.ForeignKey(
                        name: "FK_CalendarEvent_AcademicTerm",
                        column: x => x.AcademicTermId,
                        principalSchema: "aca",
                        principalTable: "AcademicTerm",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CalendarEvent_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CalendarEvent_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "MarkSchemeVersion",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "100000, 1"),
                    MarkSchemeId = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_MarkSchemeVersion", x => x.Id);
                    table.CheckConstraint("CK_MarkSchemeVersion_EffectiveFrom", "DAY([EffectiveFrom]) = 1 AND MONTH([EffectiveFrom]) IN (1, 7)");
                    table.CheckConstraint("CK_MarkSchemeVersion_VersionNo", "[VersionNo] >= 1");
                    table.ForeignKey(
                        name: "FK_MarkSchemeVersion_ApprovalRecord",
                        column: x => x.ApprovalRecordId,
                        principalSchema: "sec",
                        principalTable: "ApprovalRecord",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MarkSchemeVersion_MarkScheme",
                        column: x => x.MarkSchemeId,
                        principalSchema: "exm",
                        principalTable: "MarkScheme",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MarkSchemeVersion_MarkSchemeVersion_SupersedesId",
                        column: x => x.SupersedesId,
                        principalSchema: "exm",
                        principalTable: "MarkSchemeVersion",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MarkSchemeVersion_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MarkSchemeVersion_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CurriculumVersion",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProgramId = table.Column<int>(type: "int", nullable: false),
                    VersionNo = table.Column<int>(type: "int", nullable: false),
                    EffectiveFromYear = table.Column<short>(type: "smallint", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ApprovalRecordId = table.Column<int>(type: "int", nullable: true),
                    SupersedesId = table.Column<int>(type: "int", nullable: true),
                    WithdrawalReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ImportBatchId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CurriculumVersion", x => x.Id);
                    table.UniqueConstraint("UX_CurriculumVersion_Id_ProgramId", x => new { x.Id, x.ProgramId });
                    table.CheckConstraint("CK_CurriculumVersion_Approved", "[Status] <> N'Approved' OR [ApprovalRecordId] IS NOT NULL");
                    table.CheckConstraint("CK_CurriculumVersion_EffectiveFromYear", "[EffectiveFromYear] BETWEEN 2000 AND 2100");
                    table.CheckConstraint("CK_CurriculumVersion_Status", "[Status] IN (N'Draft', N'Approved', N'Withdrawn')");
                    table.CheckConstraint("CK_CurriculumVersion_Supersedes", "[SupersedesId] <> [Id]");
                    table.CheckConstraint("CK_CurriculumVersion_VersionNo", "[VersionNo] >= 1");
                    table.CheckConstraint("CK_CurriculumVersion_Withdrawn", "([Status] = N'Withdrawn' AND [WithdrawalReason] IS NOT NULL) OR ([Status] <> N'Withdrawn' AND [WithdrawalReason] IS NULL)");
                    table.ForeignKey(
                        name: "FK_CurriculumVersion_ApprovalRecord",
                        column: x => x.ApprovalRecordId,
                        principalSchema: "sec",
                        principalTable: "ApprovalRecord",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CurriculumVersion_CurriculumVersion_SupersedesId",
                        column: x => x.SupersedesId,
                        principalSchema: "aca",
                        principalTable: "CurriculumVersion",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CurriculumVersion_ImportBatch",
                        column: x => x.ImportBatchId,
                        principalSchema: "sec",
                        principalTable: "ImportBatch",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CurriculumVersion_Program",
                        column: x => x.ProgramId,
                        principalSchema: "aca",
                        principalTable: "Program",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CurriculumVersion_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CurriculumVersion_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "MarkSchemeComponent",
                schema: "exm",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "100000, 1"),
                    MarkSchemeVersionId = table.Column<int>(type: "int", nullable: false),
                    ComponentType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    MaxMarks = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    SortOrder = table.Column<byte>(type: "tinyint", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MarkSchemeComponent", x => x.Id);
                    table.CheckConstraint("CK_MarkSchemeComponent_ComponentType", "[ComponentType] IN (N'Attendance', N'ContinuousAssessment', N'SemesterFinal', N'LabPerformance', N'FinalLabTest', N'VivaVoce', N'Report', N'Presentation')");
                    table.CheckConstraint("CK_MarkSchemeComponent_MaxMarks", "[MaxMarks] > 0 AND [MaxMarks] <= 100");
                    table.ForeignKey(
                        name: "FK_MarkSchemeComponent_MarkSchemeVersion",
                        column: x => x.MarkSchemeVersionId,
                        principalSchema: "exm",
                        principalTable: "MarkSchemeVersion",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MarkSchemeComponent_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MarkSchemeComponent_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Batch",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ProgramId = table.Column<int>(type: "int", nullable: false),
                    AdmissionYear = table.Column<short>(type: "smallint", nullable: false),
                    IntakeNo = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)1),
                    CurriculumVersionId = table.Column<int>(type: "int", nullable: false),
                    Seats = table.Column<short>(type: "smallint", nullable: false),
                    ArchivedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    ImportBatchId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Batch", x => x.Id);
                    table.CheckConstraint("CK_Batch_AdmissionYear", "[AdmissionYear] BETWEEN 2000 AND 2099");
                    table.CheckConstraint("CK_Batch_IntakeNo", "[IntakeNo] BETWEEN 1 AND 9");
                    table.CheckConstraint("CK_Batch_Seats", "[Seats] BETWEEN 1 AND 999");
                    table.ForeignKey(
                        name: "FK_Batch_CurriculumVersion",
                        columns: x => new { x.CurriculumVersionId, x.ProgramId },
                        principalSchema: "aca",
                        principalTable: "CurriculumVersion",
                        principalColumns: new[] { "Id", "ProgramId" });
                    table.ForeignKey(
                        name: "FK_Batch_ImportBatch",
                        column: x => x.ImportBatchId,
                        principalSchema: "sec",
                        principalTable: "ImportBatch",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Batch_Program",
                        column: x => x.ProgramId,
                        principalSchema: "aca",
                        principalTable: "Program",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Batch_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Batch_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CurriculumCourse",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CurriculumVersionId = table.Column<int>(type: "int", nullable: false),
                    CourseId = table.Column<int>(type: "int", nullable: false),
                    YearNo = table.Column<byte>(type: "tinyint", nullable: false),
                    SemesterNo = table.Column<byte>(type: "tinyint", nullable: false),
                    DurationSemesters = table.Column<byte>(type: "tinyint", nullable: false, defaultValue: (byte)1),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Credits = table.Column<decimal>(type: "decimal(4,1)", precision: 4, scale: 1, nullable: false),
                    CourseType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    MarkSchemeId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CurriculumCourse", x => x.Id);
                    table.CheckConstraint("CK_CurriculumCourse_CourseType", "[CourseType] IN (N'Theory', N'Sessional', N'ProjectThesis', N'Internship', N'VivaVoce')");
                    table.CheckConstraint("CK_CurriculumCourse_Credits", "[Credits] > 0");
                    table.CheckConstraint("CK_CurriculumCourse_Duration", "[DurationSemesters] = 1 OR ([DurationSemesters] = 2 AND [CourseType] = N'ProjectThesis' AND NOT ([YearNo] = 4 AND [SemesterNo] = 2))");
                    table.CheckConstraint("CK_CurriculumCourse_SemesterNo", "[SemesterNo] IN (1, 2)");
                    table.CheckConstraint("CK_CurriculumCourse_YearNo", "[YearNo] BETWEEN 1 AND 4");
                    table.ForeignKey(
                        name: "FK_CurriculumCourse_Course",
                        column: x => x.CourseId,
                        principalSchema: "aca",
                        principalTable: "Course",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CurriculumCourse_CurriculumVersion",
                        column: x => x.CurriculumVersionId,
                        principalSchema: "aca",
                        principalTable: "CurriculumVersion",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CurriculumCourse_MarkScheme",
                        columns: x => new { x.MarkSchemeId, x.CourseType },
                        principalSchema: "exm",
                        principalTable: "MarkScheme",
                        principalColumns: new[] { "Id", "CourseType" });
                    table.ForeignKey(
                        name: "FK_CurriculumCourse_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CurriculumCourse_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CurriculumEquivalence",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OldCurriculumVersionId = table.Column<int>(type: "int", nullable: false),
                    NewCurriculumVersionId = table.Column<int>(type: "int", nullable: false),
                    VersionNo = table.Column<int>(type: "int", nullable: false),
                    SupersedesId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ApprovalRecordId = table.Column<int>(type: "int", nullable: true),
                    ApprovedBy = table.Column<int>(type: "int", nullable: true),
                    ApprovedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CurriculumEquivalence", x => x.Id);
                    table.CheckConstraint("CK_CurriculumEquivalence_Approved", "([Status] IN (N'Approved', N'Superseded') AND [ApprovalRecordId] IS NOT NULL AND [ApprovedBy] IS NOT NULL AND [ApprovedAt] IS NOT NULL) OR ([Status] NOT IN (N'Approved', N'Superseded') AND [ApprovalRecordId] IS NULL AND [ApprovedBy] IS NULL AND [ApprovedAt] IS NULL)");
                    table.CheckConstraint("CK_CurriculumEquivalence_NotOwnApproval", "[ApprovedBy] <> [CreatedBy]");
                    table.CheckConstraint("CK_CurriculumEquivalence_Pair", "[OldCurriculumVersionId] <> [NewCurriculumVersionId]");
                    table.CheckConstraint("CK_CurriculumEquivalence_Status", "[Status] IN (N'Draft', N'Approved', N'Superseded', N'Withdrawn')");
                    table.CheckConstraint("CK_CurriculumEquivalence_VersionNo", "[VersionNo] >= 1");
                    table.ForeignKey(
                        name: "FK_CurriculumEquivalence_ApprovalRecord",
                        column: x => x.ApprovalRecordId,
                        principalSchema: "sec",
                        principalTable: "ApprovalRecord",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CurriculumEquivalence_CurriculumEquivalence_SupersedesId",
                        column: x => x.SupersedesId,
                        principalSchema: "aca",
                        principalTable: "CurriculumEquivalence",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CurriculumEquivalence_CurriculumVersion_NewCurriculumVersionId",
                        column: x => x.NewCurriculumVersionId,
                        principalSchema: "aca",
                        principalTable: "CurriculumVersion",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CurriculumEquivalence_CurriculumVersion_OldCurriculumVersionId",
                        column: x => x.OldCurriculumVersionId,
                        principalSchema: "aca",
                        principalTable: "CurriculumVersion",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CurriculumEquivalence_UserAccount_ApprovedBy",
                        column: x => x.ApprovedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CurriculumEquivalence_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CurriculumEquivalence_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ProgramObjective",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CurriculumVersionId = table.Column<int>(type: "int", nullable: false),
                    ObjectiveNo = table.Column<byte>(type: "tinyint", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProgramObjective", x => x.Id);
                    table.CheckConstraint("CK_ProgramObjective_ObjectiveNo", "[ObjectiveNo] >= 1");
                    table.ForeignKey(
                        name: "FK_ProgramObjective_CurriculumVersion",
                        column: x => x.CurriculumVersionId,
                        principalSchema: "aca",
                        principalTable: "CurriculumVersion",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProgramObjective_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProgramObjective_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ProgramOutcome",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CurriculumVersionId = table.Column<int>(type: "int", nullable: false),
                    OutcomeNo = table.Column<byte>(type: "tinyint", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProgramOutcome", x => x.Id);
                    table.CheckConstraint("CK_ProgramOutcome_OutcomeNo", "[OutcomeNo] >= 1");
                    table.ForeignKey(
                        name: "FK_ProgramOutcome_CurriculumVersion",
                        column: x => x.CurriculumVersionId,
                        principalSchema: "aca",
                        principalTable: "CurriculumVersion",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProgramOutcome_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ProgramOutcome_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Section",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BatchId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Capacity = table.Column<short>(type: "smallint", nullable: false),
                    RollFrom = table.Column<short>(type: "smallint", nullable: false),
                    RollTo = table.Column<short>(type: "smallint", nullable: false),
                    ImportBatchId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Section", x => x.Id);
                    table.CheckConstraint("CK_Section_Capacity", "[Capacity] >= 1");
                    table.CheckConstraint("CK_Section_Roll", "[RollFrom] >= 1 AND [RollTo] >= [RollFrom] AND [RollTo] <= 999");
                    table.ForeignKey(
                        name: "FK_Section_Batch",
                        column: x => x.BatchId,
                        principalSchema: "aca",
                        principalTable: "Batch",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Section_ImportBatch",
                        column: x => x.ImportBatchId,
                        principalSchema: "sec",
                        principalTable: "ImportBatch",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Section_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Section_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CourseOutcome",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CurriculumCourseId = table.Column<int>(type: "int", nullable: false),
                    OutcomeNo = table.Column<byte>(type: "tinyint", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseOutcome", x => x.Id);
                    table.CheckConstraint("CK_CourseOutcome_OutcomeNo", "[OutcomeNo] >= 1");
                    table.ForeignKey(
                        name: "FK_CourseOutcome_CurriculumCourse",
                        column: x => x.CurriculumCourseId,
                        principalSchema: "aca",
                        principalTable: "CurriculumCourse",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CourseOutcome_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CourseOutcome_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CoursePrerequisite",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CurriculumCourseId = table.Column<int>(type: "int", nullable: false),
                    RequiredCurriculumCourseId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CoursePrerequisite", x => x.Id);
                    table.CheckConstraint("CK_CoursePrerequisite_NotItself", "[CurriculumCourseId] <> [RequiredCurriculumCourseId]");
                    table.ForeignKey(
                        name: "FK_CoursePrerequisite_CurriculumCourse",
                        column: x => x.CurriculumCourseId,
                        principalSchema: "aca",
                        principalTable: "CurriculumCourse",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CoursePrerequisite_CurriculumCourse_RequiredCurriculumCourseId",
                        column: x => x.RequiredCurriculumCourseId,
                        principalSchema: "aca",
                        principalTable: "CurriculumCourse",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CoursePrerequisite_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CoursePrerequisite_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CourseEquivalence",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CurriculumEquivalenceId = table.Column<int>(type: "int", nullable: false),
                    OldCurriculumCourseId = table.Column<int>(type: "int", nullable: false),
                    NewCurriculumCourseId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseEquivalence", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CourseEquivalence_CurriculumCourse_NewCurriculumCourseId",
                        column: x => x.NewCurriculumCourseId,
                        principalSchema: "aca",
                        principalTable: "CurriculumCourse",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CourseEquivalence_CurriculumCourse_OldCurriculumCourseId",
                        column: x => x.OldCurriculumCourseId,
                        principalSchema: "aca",
                        principalTable: "CurriculumCourse",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CourseEquivalence_CurriculumEquivalence",
                        column: x => x.CurriculumEquivalenceId,
                        principalSchema: "aca",
                        principalTable: "CurriculumEquivalence",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CourseEquivalence_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CourseEquivalence_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Offering",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AcademicTermId = table.Column<int>(type: "int", nullable: false),
                    SectionId = table.Column<int>(type: "int", nullable: false),
                    CurriculumCourseId = table.Column<int>(type: "int", nullable: false),
                    MarkSchemeVersionId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CancellationReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Offering", x => x.Id);
                    table.CheckConstraint("CK_Offering_Cancelled", "([Status] = N'Cancelled' AND [CancellationReason] IS NOT NULL) OR ([Status] <> N'Cancelled' AND [CancellationReason] IS NULL)");
                    table.CheckConstraint("CK_Offering_Status", "[Status] IN (N'Active', N'Cancelled')");
                    table.ForeignKey(
                        name: "FK_Offering_AcademicTerm",
                        column: x => x.AcademicTermId,
                        principalSchema: "aca",
                        principalTable: "AcademicTerm",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Offering_CurriculumCourse",
                        column: x => x.CurriculumCourseId,
                        principalSchema: "aca",
                        principalTable: "CurriculumCourse",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Offering_MarkSchemeVersion",
                        column: x => x.MarkSchemeVersionId,
                        principalSchema: "exm",
                        principalTable: "MarkSchemeVersion",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Offering_Section",
                        column: x => x.SectionId,
                        principalSchema: "aca",
                        principalTable: "Section",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Offering_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Offering_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CourseOutcomeMap",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CourseOutcomeId = table.Column<int>(type: "int", nullable: false),
                    ProgramOutcomeId = table.Column<int>(type: "int", nullable: false),
                    Strength = table.Column<byte>(type: "tinyint", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseOutcomeMap", x => x.Id);
                    table.CheckConstraint("CK_CourseOutcomeMap_Strength", "[Strength] BETWEEN 1 AND 3");
                    table.ForeignKey(
                        name: "FK_CourseOutcomeMap_CourseOutcome",
                        column: x => x.CourseOutcomeId,
                        principalSchema: "aca",
                        principalTable: "CourseOutcome",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CourseOutcomeMap_ProgramOutcome",
                        column: x => x.ProgramOutcomeId,
                        principalSchema: "aca",
                        principalTable: "ProgramOutcome",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CourseOutcomeMap_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CourseOutcomeMap_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.InsertData(
                schema: "exm",
                table: "MarkScheme",
                columns: new[] { "Id", "CourseType", "CreatedAt", "CreatedBy", "DepartmentId", "IsActive", "Name", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 1, "Theory", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 1, true, "Theory", null, null },
                    { 2, "Sessional", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 1, true, "Sessional", null, null },
                    { 3, "ProjectThesis", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 1, true, "Project or thesis", null, null },
                    { 4, "Internship", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 1, true, "Internship", null, null },
                    { 5, "VivaVoce", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 1, true, "Viva voce", null, null },
                    { 6, "Theory", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2, true, "Theory", null, null },
                    { 7, "Sessional", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2, true, "Sessional", null, null },
                    { 8, "ProjectThesis", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2, true, "Project or thesis", null, null },
                    { 9, "Internship", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2, true, "Internship", null, null },
                    { 10, "VivaVoce", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2, true, "Viva voce", null, null },
                    { 11, "Theory", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3, true, "Theory", null, null },
                    { 12, "Sessional", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3, true, "Sessional", null, null },
                    { 13, "ProjectThesis", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3, true, "Project or thesis", null, null },
                    { 14, "Internship", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3, true, "Internship", null, null },
                    { 15, "VivaVoce", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3, true, "Viva voce", null, null },
                    { 16, "Theory", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4, true, "Theory", null, null },
                    { 17, "Sessional", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4, true, "Sessional", null, null },
                    { 18, "ProjectThesis", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4, true, "Project or thesis", null, null },
                    { 19, "Internship", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4, true, "Internship", null, null },
                    { 20, "VivaVoce", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4, true, "Viva voce", null, null }
                });

            migrationBuilder.InsertData(
                schema: "sec",
                table: "Permission",
                columns: new[] { "Id", "Code", "CreatedAt", "CreatedBy", "IsExport", "Name", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 101, "ACA.Program.Manage", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Maintain programs", null, null },
                    { 102, "ACA.Curriculum.View", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "See curricula", null, null },
                    { 103, "ACA.Curriculum.Edit", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Write and change draft curricula", null, null },
                    { 104, "ACA.Curriculum.Approve", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Record the Academic Council's approval of a curriculum", null, null },
                    { 105, "ACA.Equivalence.Edit", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Write and change draft equivalence tables", null, null },
                    { 106, "ACA.Equivalence.Approve", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Approve equivalence tables", null, null },
                    { 107, "ACA.MarkScheme.Manage", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Change mark schemes", null, null },
                    { 108, "ACA.Calendar.Manage", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Set the academic calendar", null, null },
                    { 109, "ACA.Batch.View", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "See batches and sections", null, null },
                    { 110, "ACA.Batch.Manage", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Make batches and sections", null, null },
                    { 111, "ACA.Room.Manage", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Maintain rooms", null, null },
                    { 112, "ACA.Offering.View", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "See offerings", null, null },
                    { 113, "ACA.Offering.Manage", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Generate and change offerings", null, null }
                });

            migrationBuilder.InsertData(
                schema: "aca",
                table: "Program",
                columns: new[] { "Id", "Code", "CreatedAt", "CreatedBy", "DepartmentId", "IsActive", "Name", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 1, "BSC-CSE", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 1, true, "B.Sc. (Engg.) in CSE", null, null },
                    { 2, "BBA", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2, true, "Bachelor of Business Administration (BBA)", null, null },
                    { 3, "BSC-CIVIL", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3, true, "B.Sc. (Engg.) in Civil Engineering", null, null },
                    { 4, "BA-ENG", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4, true, "B.A. (Honours) in English", null, null }
                });

            migrationBuilder.InsertData(
                schema: "aca",
                table: "WeeklyHoliday",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "DayOfWeek", "EffectiveFrom", "EffectiveTo", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Friday", new DateOnly(2000, 1, 1), null, null, null },
                    { 2, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Saturday", new DateOnly(2000, 1, 1), null, null, null }
                });

            migrationBuilder.InsertData(
                schema: "exm",
                table: "MarkSchemeVersion",
                columns: new[] { "Id", "ApprovalRecordId", "CreatedAt", "CreatedBy", "EffectiveFrom", "IsCurrent", "MarkSchemeId", "Reason", "SupersedesId", "UpdatedAt", "UpdatedBy", "VersionNo" },
                values: new object[,]
                {
                    { 1, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new DateOnly(2000, 1, 1), true, 1, null, null, null, null, 1 },
                    { 2, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new DateOnly(2000, 1, 1), true, 2, null, null, null, null, 1 },
                    { 3, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new DateOnly(2000, 1, 1), true, 3, null, null, null, null, 1 },
                    { 4, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new DateOnly(2000, 1, 1), true, 4, null, null, null, null, 1 },
                    { 5, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new DateOnly(2000, 1, 1), true, 5, null, null, null, null, 1 },
                    { 6, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new DateOnly(2000, 1, 1), true, 6, null, null, null, null, 1 },
                    { 7, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new DateOnly(2000, 1, 1), true, 7, null, null, null, null, 1 },
                    { 8, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new DateOnly(2000, 1, 1), true, 8, null, null, null, null, 1 },
                    { 9, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new DateOnly(2000, 1, 1), true, 9, null, null, null, null, 1 },
                    { 10, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new DateOnly(2000, 1, 1), true, 10, null, null, null, null, 1 },
                    { 11, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new DateOnly(2000, 1, 1), true, 11, null, null, null, null, 1 },
                    { 12, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new DateOnly(2000, 1, 1), true, 12, null, null, null, null, 1 },
                    { 13, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new DateOnly(2000, 1, 1), true, 13, null, null, null, null, 1 },
                    { 14, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new DateOnly(2000, 1, 1), true, 14, null, null, null, null, 1 },
                    { 15, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new DateOnly(2000, 1, 1), true, 15, null, null, null, null, 1 },
                    { 16, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new DateOnly(2000, 1, 1), true, 16, null, null, null, null, 1 },
                    { 17, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new DateOnly(2000, 1, 1), true, 17, null, null, null, null, 1 },
                    { 18, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new DateOnly(2000, 1, 1), true, 18, null, null, null, null, 1 },
                    { 19, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new DateOnly(2000, 1, 1), true, 19, null, null, null, null, 1 },
                    { 20, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new DateOnly(2000, 1, 1), true, 20, null, null, null, null, 1 }
                });

            migrationBuilder.InsertData(
                schema: "sec",
                table: "RolePermission",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "IsAllowed", "PermissionId", "RoleId", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 10113, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 101, 13, null, null },
                    { 10205, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 102, 5, null, null },
                    { 10206, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 102, 6, null, null },
                    { 10211, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 102, 11, null, null },
                    { 10212, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 102, 12, null, null },
                    { 10213, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 102, 13, null, null },
                    { 10305, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 103, 5, null, null },
                    { 10306, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 103, 6, null, null },
                    { 10413, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 104, 13, null, null },
                    { 10506, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 105, 6, null, null },
                    { 10605, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 106, 5, null, null },
                    { 10705, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 107, 5, null, null },
                    { 10813, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 108, 13, null, null },
                    { 10905, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 109, 5, null, null },
                    { 10906, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 109, 6, null, null },
                    { 10911, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 109, 11, null, null },
                    { 10912, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 109, 12, null, null },
                    { 10913, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 109, 13, null, null },
                    { 11013, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 110, 13, null, null },
                    { 11113, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 111, 13, null, null },
                    { 11205, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 112, 5, null, null },
                    { 11206, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 112, 6, null, null },
                    { 11211, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 112, 11, null, null },
                    { 11212, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 112, 12, null, null },
                    { 11213, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 112, 13, null, null },
                    { 11305, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 113, 5, null, null },
                    { 11306, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 113, 6, null, null }
                });

            migrationBuilder.InsertData(
                schema: "exm",
                table: "MarkSchemeComponent",
                columns: new[] { "Id", "ComponentType", "CreatedAt", "CreatedBy", "MarkSchemeVersionId", "MaxMarks", "SortOrder", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 11, "Attendance", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 1, 10m, (byte)1, null, null },
                    { 12, "ContinuousAssessment", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 1, 30m, (byte)2, null, null },
                    { 13, "SemesterFinal", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 1, 60m, (byte)3, null, null },
                    { 21, "Attendance", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2, 10m, (byte)1, null, null },
                    { 22, "LabPerformance", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2, 40m, (byte)2, null, null },
                    { 23, "FinalLabTest", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2, 30m, (byte)3, null, null },
                    { 24, "VivaVoce", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2, 20m, (byte)4, null, null },
                    { 31, "Report", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3, 70m, (byte)1, null, null },
                    { 32, "Presentation", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3, 30m, (byte)2, null, null },
                    { 41, "Report", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4, 60m, (byte)1, null, null },
                    { 42, "Presentation", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4, 40m, (byte)2, null, null },
                    { 51, "VivaVoce", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 5, 100m, (byte)1, null, null },
                    { 61, "Attendance", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 6, 10m, (byte)1, null, null },
                    { 62, "ContinuousAssessment", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 6, 30m, (byte)2, null, null },
                    { 63, "SemesterFinal", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 6, 60m, (byte)3, null, null },
                    { 71, "Attendance", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 7, 10m, (byte)1, null, null },
                    { 72, "LabPerformance", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 7, 40m, (byte)2, null, null },
                    { 73, "FinalLabTest", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 7, 30m, (byte)3, null, null },
                    { 74, "VivaVoce", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 7, 20m, (byte)4, null, null },
                    { 81, "Report", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 8, 70m, (byte)1, null, null },
                    { 82, "Presentation", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 8, 30m, (byte)2, null, null },
                    { 91, "Report", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 9, 60m, (byte)1, null, null },
                    { 92, "Presentation", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 9, 40m, (byte)2, null, null },
                    { 101, "VivaVoce", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 10, 100m, (byte)1, null, null },
                    { 111, "Attendance", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 11, 10m, (byte)1, null, null },
                    { 112, "ContinuousAssessment", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 11, 30m, (byte)2, null, null },
                    { 113, "SemesterFinal", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 11, 60m, (byte)3, null, null },
                    { 121, "Attendance", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 12, 10m, (byte)1, null, null },
                    { 122, "LabPerformance", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 12, 40m, (byte)2, null, null },
                    { 123, "FinalLabTest", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 12, 30m, (byte)3, null, null },
                    { 124, "VivaVoce", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 12, 20m, (byte)4, null, null },
                    { 131, "Report", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 13, 70m, (byte)1, null, null },
                    { 132, "Presentation", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 13, 30m, (byte)2, null, null },
                    { 141, "Report", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 14, 60m, (byte)1, null, null },
                    { 142, "Presentation", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 14, 40m, (byte)2, null, null },
                    { 151, "VivaVoce", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 15, 100m, (byte)1, null, null },
                    { 161, "Attendance", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 16, 10m, (byte)1, null, null },
                    { 162, "ContinuousAssessment", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 16, 30m, (byte)2, null, null },
                    { 163, "SemesterFinal", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 16, 60m, (byte)3, null, null },
                    { 171, "Attendance", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 17, 10m, (byte)1, null, null },
                    { 172, "LabPerformance", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 17, 40m, (byte)2, null, null },
                    { 173, "FinalLabTest", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 17, 30m, (byte)3, null, null },
                    { 174, "VivaVoce", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 17, 20m, (byte)4, null, null },
                    { 181, "Report", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 18, 70m, (byte)1, null, null },
                    { 182, "Presentation", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 18, 30m, (byte)2, null, null },
                    { 191, "Report", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 19, 60m, (byte)1, null, null },
                    { 192, "Presentation", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 19, 40m, (byte)2, null, null },
                    { 201, "VivaVoce", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 20, 100m, (byte)1, null, null }
                });

            migrationBuilder.CreateIndex(
                name: "UX_AcademicTerm_CalendarYear_SemesterNo",
                schema: "aca",
                table: "AcademicTerm",
                columns: new[] { "CalendarYear", "SemesterNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Batch_AdmissionYear",
                schema: "aca",
                table: "Batch",
                column: "AdmissionYear");

            migrationBuilder.CreateIndex(
                name: "IX_Batch_CurriculumVersionId_ProgramId",
                schema: "aca",
                table: "Batch",
                columns: new[] { "CurriculumVersionId", "ProgramId" });

            migrationBuilder.CreateIndex(
                name: "IX_Batch_ImportBatchId",
                schema: "aca",
                table: "Batch",
                column: "ImportBatchId");

            migrationBuilder.CreateIndex(
                name: "UX_Batch_ProgramId_AdmissionYear_IntakeNo",
                schema: "aca",
                table: "Batch",
                columns: new[] { "ProgramId", "AdmissionYear", "IntakeNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CalendarEvent_AcademicTermId_StartDate",
                schema: "aca",
                table: "CalendarEvent",
                columns: new[] { "AcademicTermId", "StartDate" });

            migrationBuilder.CreateIndex(
                name: "IX_CalendarEvent_StartDate",
                schema: "aca",
                table: "CalendarEvent",
                column: "StartDate");

            migrationBuilder.CreateIndex(
                name: "UX_CalendarEvent_AcademicTermId_EventType",
                schema: "aca",
                table: "CalendarEvent",
                columns: new[] { "AcademicTermId", "EventType" },
                unique: true,
                filter: "[EventType] <> N'Holiday'");

            migrationBuilder.CreateIndex(
                name: "UX_CalendarEvent_Holiday",
                schema: "aca",
                table: "CalendarEvent",
                columns: new[] { "AcademicTermId", "StartDate", "Title" },
                unique: true,
                filter: "[EventType] = N'Holiday' AND [CancelledAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_Course_DepartmentId_Code",
                schema: "aca",
                table: "Course",
                columns: new[] { "DepartmentId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CourseEquivalence_NewCurriculumCourseId",
                schema: "aca",
                table: "CourseEquivalence",
                column: "NewCurriculumCourseId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseEquivalence_OldCurriculumCourseId",
                schema: "aca",
                table: "CourseEquivalence",
                column: "OldCurriculumCourseId");

            migrationBuilder.CreateIndex(
                name: "UX_CourseEquivalence_CurriculumEquivalenceId_OldCurriculumCourseId",
                schema: "aca",
                table: "CourseEquivalence",
                columns: new[] { "CurriculumEquivalenceId", "OldCurriculumCourseId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_CourseOutcome_CurriculumCourseId_OutcomeNo",
                schema: "aca",
                table: "CourseOutcome",
                columns: new[] { "CurriculumCourseId", "OutcomeNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CourseOutcomeMap_ProgramOutcomeId",
                schema: "aca",
                table: "CourseOutcomeMap",
                column: "ProgramOutcomeId");

            migrationBuilder.CreateIndex(
                name: "UX_CourseOutcomeMap_CourseOutcomeId_ProgramOutcomeId",
                schema: "aca",
                table: "CourseOutcomeMap",
                columns: new[] { "CourseOutcomeId", "ProgramOutcomeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CoursePrerequisite_RequiredCurriculumCourseId",
                schema: "aca",
                table: "CoursePrerequisite",
                column: "RequiredCurriculumCourseId");

            migrationBuilder.CreateIndex(
                name: "UX_CoursePrerequisite_CurriculumCourseId_RequiredCurriculumCourseId",
                schema: "aca",
                table: "CoursePrerequisite",
                columns: new[] { "CurriculumCourseId", "RequiredCurriculumCourseId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumCourse_CourseId",
                schema: "aca",
                table: "CurriculumCourse",
                column: "CourseId");

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumCourse_CurriculumVersionId_YearNo_SemesterNo",
                schema: "aca",
                table: "CurriculumCourse",
                columns: new[] { "CurriculumVersionId", "YearNo", "SemesterNo" });

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumCourse_MarkSchemeId_CourseType",
                schema: "aca",
                table: "CurriculumCourse",
                columns: new[] { "MarkSchemeId", "CourseType" });

            migrationBuilder.CreateIndex(
                name: "UX_CurriculumCourse_CurriculumVersionId_CourseId",
                schema: "aca",
                table: "CurriculumCourse",
                columns: new[] { "CurriculumVersionId", "CourseId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumEquivalence_ApprovalRecordId",
                schema: "aca",
                table: "CurriculumEquivalence",
                column: "ApprovalRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumEquivalence_ApprovedBy",
                schema: "aca",
                table: "CurriculumEquivalence",
                column: "ApprovedBy");

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumEquivalence_NewCurriculumVersionId",
                schema: "aca",
                table: "CurriculumEquivalence",
                column: "NewCurriculumVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumEquivalence_Status",
                schema: "aca",
                table: "CurriculumEquivalence",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumEquivalence_SupersedesId",
                schema: "aca",
                table: "CurriculumEquivalence",
                column: "SupersedesId");

            migrationBuilder.CreateIndex(
                name: "UX_CurriculumEquivalence_Current",
                schema: "aca",
                table: "CurriculumEquivalence",
                columns: new[] { "OldCurriculumVersionId", "NewCurriculumVersionId" },
                unique: true,
                filter: "[Status] = N'Approved'");

            migrationBuilder.CreateIndex(
                name: "UX_CurriculumEquivalence_SupersedesId",
                schema: "aca",
                table: "CurriculumEquivalence",
                column: "SupersedesId",
                unique: true,
                filter: "[SupersedesId] IS NOT NULL AND [Status] <> N'Withdrawn'");

            migrationBuilder.CreateIndex(
                name: "UX_CurriculumEquivalence_Version",
                schema: "aca",
                table: "CurriculumEquivalence",
                columns: new[] { "OldCurriculumVersionId", "NewCurriculumVersionId", "VersionNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumVersion_ApprovalRecordId",
                schema: "aca",
                table: "CurriculumVersion",
                column: "ApprovalRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumVersion_ImportBatchId",
                schema: "aca",
                table: "CurriculumVersion",
                column: "ImportBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumVersion_Status",
                schema: "aca",
                table: "CurriculumVersion",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_CurriculumVersion_SupersedesId",
                schema: "aca",
                table: "CurriculumVersion",
                column: "SupersedesId");

            migrationBuilder.CreateIndex(
                name: "UX_CurriculumVersion_ProgramId_EffectiveFromYear",
                schema: "aca",
                table: "CurriculumVersion",
                columns: new[] { "ProgramId", "EffectiveFromYear" },
                unique: true,
                filter: "[Status] = N'Approved'");

            migrationBuilder.CreateIndex(
                name: "UX_CurriculumVersion_ProgramId_VersionNo",
                schema: "aca",
                table: "CurriculumVersion",
                columns: new[] { "ProgramId", "VersionNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_CurriculumVersion_SupersedesId",
                schema: "aca",
                table: "CurriculumVersion",
                column: "SupersedesId",
                unique: true,
                filter: "[SupersedesId] IS NOT NULL AND [Status] = N'Approved'");

            migrationBuilder.CreateIndex(
                name: "IX_MarkScheme_DepartmentId_CourseType",
                schema: "exm",
                table: "MarkScheme",
                columns: new[] { "DepartmentId", "CourseType" });

            migrationBuilder.CreateIndex(
                name: "UX_MarkScheme_DepartmentId_Name",
                schema: "exm",
                table: "MarkScheme",
                columns: new[] { "DepartmentId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_MarkSchemeComponent_MarkSchemeVersionId_ComponentType",
                schema: "exm",
                table: "MarkSchemeComponent",
                columns: new[] { "MarkSchemeVersionId", "ComponentType" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MarkSchemeVersion_ApprovalRecordId",
                schema: "exm",
                table: "MarkSchemeVersion",
                column: "ApprovalRecordId");

            migrationBuilder.CreateIndex(
                name: "UX_MarkSchemeVersion_MarkSchemeId_EffectiveFrom",
                schema: "exm",
                table: "MarkSchemeVersion",
                columns: new[] { "MarkSchemeId", "EffectiveFrom" },
                unique: true,
                filter: "[IsCurrent] = 1");

            migrationBuilder.CreateIndex(
                name: "UX_MarkSchemeVersion_MarkSchemeId_VersionNo",
                schema: "exm",
                table: "MarkSchemeVersion",
                columns: new[] { "MarkSchemeId", "VersionNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_MarkSchemeVersion_SupersedesId",
                schema: "exm",
                table: "MarkSchemeVersion",
                column: "SupersedesId",
                unique: true,
                filter: "[SupersedesId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Offering_CurriculumCourseId",
                schema: "aca",
                table: "Offering",
                column: "CurriculumCourseId");

            migrationBuilder.CreateIndex(
                name: "IX_Offering_MarkSchemeVersionId",
                schema: "aca",
                table: "Offering",
                column: "MarkSchemeVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_Offering_SectionId",
                schema: "aca",
                table: "Offering",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "UX_Offering_AcademicTermId_SectionId_CurriculumCourseId",
                schema: "aca",
                table: "Offering",
                columns: new[] { "AcademicTermId", "SectionId", "CurriculumCourseId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Program_DepartmentId",
                schema: "aca",
                table: "Program",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "UX_Program_Code",
                schema: "aca",
                table: "Program",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Program_DepartmentId",
                schema: "aca",
                table: "Program",
                column: "DepartmentId",
                unique: true,
                filter: "[IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "UX_Program_Name",
                schema: "aca",
                table: "Program",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_ProgramObjective_CurriculumVersionId_ObjectiveNo",
                schema: "aca",
                table: "ProgramObjective",
                columns: new[] { "CurriculumVersionId", "ObjectiveNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_ProgramOutcome_CurriculumVersionId_OutcomeNo",
                schema: "aca",
                table: "ProgramOutcome",
                columns: new[] { "CurriculumVersionId", "OutcomeNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Room_RoomType_IsActive",
                schema: "aca",
                table: "Room",
                columns: new[] { "RoomType", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "UX_Room_Building_Name",
                schema: "aca",
                table: "Room",
                columns: new[] { "Building", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Section_ImportBatchId",
                schema: "aca",
                table: "Section",
                column: "ImportBatchId");

            migrationBuilder.CreateIndex(
                name: "UX_Section_BatchId_Name",
                schema: "aca",
                table: "Section",
                columns: new[] { "BatchId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Section_BatchId_RollFrom",
                schema: "aca",
                table: "Section",
                columns: new[] { "BatchId", "RollFrom" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_WeeklyHoliday_Current",
                schema: "aca",
                table: "WeeklyHoliday",
                column: "DayOfWeek",
                unique: true,
                filter: "[EffectiveTo] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_WeeklyHoliday_DayOfWeek_EffectiveFrom",
                schema: "aca",
                table: "WeeklyHoliday",
                columns: new[] { "DayOfWeek", "EffectiveFrom" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CalendarEvent",
                schema: "aca");

            migrationBuilder.DropTable(
                name: "CourseEquivalence",
                schema: "aca");

            migrationBuilder.DropTable(
                name: "CourseOutcomeMap",
                schema: "aca");

            migrationBuilder.DropTable(
                name: "CoursePrerequisite",
                schema: "aca");

            migrationBuilder.DropTable(
                name: "MarkSchemeComponent",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "Offering",
                schema: "aca");

            migrationBuilder.DropTable(
                name: "ProgramObjective",
                schema: "aca");

            migrationBuilder.DropTable(
                name: "Room",
                schema: "aca");

            migrationBuilder.DropTable(
                name: "WeeklyHoliday",
                schema: "aca");

            migrationBuilder.DropTable(
                name: "CurriculumEquivalence",
                schema: "aca");

            migrationBuilder.DropTable(
                name: "CourseOutcome",
                schema: "aca");

            migrationBuilder.DropTable(
                name: "ProgramOutcome",
                schema: "aca");

            migrationBuilder.DropTable(
                name: "AcademicTerm",
                schema: "aca");

            migrationBuilder.DropTable(
                name: "MarkSchemeVersion",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "Section",
                schema: "aca");

            migrationBuilder.DropTable(
                name: "CurriculumCourse",
                schema: "aca");

            migrationBuilder.DropTable(
                name: "Batch",
                schema: "aca");

            migrationBuilder.DropTable(
                name: "Course",
                schema: "aca");

            migrationBuilder.DropTable(
                name: "MarkScheme",
                schema: "exm");

            migrationBuilder.DropTable(
                name: "CurriculumVersion",
                schema: "aca");

            migrationBuilder.DropTable(
                name: "Program",
                schema: "aca");

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 10113);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 10205);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 10206);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 10211);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 10212);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 10213);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 10305);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 10306);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 10413);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 10506);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 10605);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 10705);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 10813);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 10905);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 10906);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 10911);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 10912);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 10913);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 11013);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 11113);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 11205);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 11206);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 11211);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 11212);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 11213);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 11305);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 11306);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 101);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 102);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 103);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 104);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 105);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 106);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 107);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 108);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 109);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 110);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 111);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 112);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 113);
        }
    }
}
