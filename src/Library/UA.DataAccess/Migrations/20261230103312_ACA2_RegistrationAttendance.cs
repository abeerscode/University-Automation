using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace UA.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class ACA2_RegistrationAttendance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "UX_Offering_Id_AcademicTermId",
                schema: "aca",
                table: "Offering",
                columns: new[] { "Id", "AcademicTermId" });

            migrationBuilder.CreateTable(
                name: "AttendanceScale",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "100000, 1"),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    VersionNo = table.Column<int>(type: "int", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    MaximumMarks = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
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
                    table.PrimaryKey("PK_AttendanceScale", x => x.Id);
                    table.CheckConstraint("CK_AttendanceScale_EffectiveFrom", "DAY([EffectiveFrom]) = 1 AND MONTH([EffectiveFrom]) IN (1, 7)");
                    table.CheckConstraint("CK_AttendanceScale_MaximumMarks", "[MaximumMarks] > 0 AND [MaximumMarks] <= 100");
                    table.CheckConstraint("CK_AttendanceScale_VersionNo", "[VersionNo] >= 1");
                    table.ForeignKey(
                        name: "FK_AttendanceScale_ApprovalRecord",
                        column: x => x.ApprovalRecordId,
                        principalSchema: "sec",
                        principalTable: "ApprovalRecord",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AttendanceScale_AttendanceScale_SupersedesId",
                        column: x => x.SupersedesId,
                        principalSchema: "aca",
                        principalTable: "AttendanceScale",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AttendanceScale_Department",
                        column: x => x.DepartmentId,
                        principalSchema: "aca",
                        principalTable: "Department",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AttendanceScale_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AttendanceScale_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClassPeriodSet",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "100000, 1"),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    VersionNo = table.Column<int>(type: "int", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    SupersedesId = table.Column<int>(type: "int", nullable: true),
                    IsCurrent = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassPeriodSet", x => x.Id);
                    table.CheckConstraint("CK_ClassPeriodSet_EffectiveFrom", "DAY([EffectiveFrom]) = 1 AND MONTH([EffectiveFrom]) IN (1, 7)");
                    table.CheckConstraint("CK_ClassPeriodSet_VersionNo", "[VersionNo] >= 1");
                    table.ForeignKey(
                        name: "FK_ClassPeriodSet_ClassPeriodSet_SupersedesId",
                        column: x => x.SupersedesId,
                        principalSchema: "aca",
                        principalTable: "ClassPeriodSet",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClassPeriodSet_Department",
                        column: x => x.DepartmentId,
                        principalSchema: "aca",
                        principalTable: "Department",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClassPeriodSet_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClassPeriodSet_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClassRoutine",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AcademicTermId = table.Column<int>(type: "int", nullable: false),
                    SectionId = table.Column<int>(type: "int", nullable: false),
                    PublishedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    PublishedBy = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassRoutine", x => x.Id);
                    table.UniqueConstraint("UX_ClassRoutine_Id_AcademicTermId", x => new { x.Id, x.AcademicTermId });
                    table.CheckConstraint("CK_ClassRoutine_Published", "([PublishedAt] IS NULL AND [PublishedBy] IS NULL) OR ([PublishedAt] IS NOT NULL AND [PublishedBy] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_ClassRoutine_AcademicTerm",
                        column: x => x.AcademicTermId,
                        principalSchema: "aca",
                        principalTable: "AcademicTerm",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClassRoutine_Section",
                        column: x => x.SectionId,
                        principalSchema: "aca",
                        principalTable: "Section",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClassRoutine_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClassRoutine_UserAccount_PublishedBy",
                        column: x => x.PublishedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClassRoutine_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Registration",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<string>(type: "char(8)", nullable: false),
                    AcademicTermId = table.Column<int>(type: "int", nullable: false),
                    SectionId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    IsLate = table.Column<bool>(type: "bit", nullable: false),
                    ConfirmedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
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
                    table.PrimaryKey("PK_Registration", x => x.Id);
                    table.UniqueConstraint("UX_Registration_Id_AcademicTermId", x => new { x.Id, x.AcademicTermId });
                    table.CheckConstraint("CK_Registration_Cancelled", "([Status] = N'Cancelled' AND [CancelledAt] IS NOT NULL AND [CancellationReason] IS NOT NULL) OR ([Status] <> N'Cancelled' AND [CancelledAt] IS NULL AND [CancellationReason] IS NULL)");
                    table.CheckConstraint("CK_Registration_Confirmed", "([Status] <> N'Confirmed' OR [ConfirmedAt] IS NOT NULL) AND ([Status] NOT IN (N'Provisional', N'Submitted') OR [ConfirmedAt] IS NULL)");
                    table.CheckConstraint("CK_Registration_Late", "[IsLate] = 0 OR [SubmittedAt] IS NOT NULL");
                    table.CheckConstraint("CK_Registration_Status", "[Status] IN (N'Provisional', N'Submitted', N'Confirmed', N'Cancelled')");
                    table.CheckConstraint("CK_Registration_Submitted", "([Status] <> N'Provisional' OR [SubmittedAt] IS NULL) AND ([Status] NOT IN (N'Submitted', N'Confirmed') OR [SubmittedAt] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_Registration_AcademicTerm",
                        column: x => x.AcademicTermId,
                        principalSchema: "aca",
                        principalTable: "AcademicTerm",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Registration_Section",
                        column: x => x.SectionId,
                        principalSchema: "aca",
                        principalTable: "Section",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Registration_Student",
                        column: x => x.StudentId,
                        principalSchema: "stu",
                        principalTable: "Student",
                        principalColumn: "StudentId");
                    table.ForeignKey(
                        name: "FK_Registration_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Registration_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AttendanceScaleBand",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "100000, 1"),
                    AttendanceScaleId = table.Column<int>(type: "int", nullable: false),
                    LowerBound = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    Marks = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceScaleBand", x => x.Id);
                    table.CheckConstraint("CK_AttendanceScaleBand_LowerBound", "[LowerBound] BETWEEN 0 AND 100");
                    table.CheckConstraint("CK_AttendanceScaleBand_Marks", "[Marks] >= 0");
                    table.ForeignKey(
                        name: "FK_AttendanceScaleBand_AttendanceScale",
                        column: x => x.AttendanceScaleId,
                        principalSchema: "aca",
                        principalTable: "AttendanceScale",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AttendanceScaleBand_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AttendanceScaleBand_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClassPeriod",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "100000, 1"),
                    ClassPeriodSetId = table.Column<int>(type: "int", nullable: false),
                    PeriodType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    PeriodNo = table.Column<byte>(type: "tinyint", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time(0)", precision: 0, nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time(0)", precision: 0, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassPeriod", x => x.Id);
                    table.CheckConstraint("CK_ClassPeriod_Length", "[EndTime] > [StartTime] AND DATEDIFF(minute, [StartTime], [EndTime]) = CASE [PeriodType] WHEN N'Theory' THEN 60 ELSE 90 END");
                    table.CheckConstraint("CK_ClassPeriod_PeriodNo", "[PeriodNo] >= 1");
                    table.CheckConstraint("CK_ClassPeriod_PeriodType", "[PeriodType] IN (N'Theory', N'Sessional')");
                    table.ForeignKey(
                        name: "FK_ClassPeriod_ClassPeriodSet",
                        column: x => x.ClassPeriodSetId,
                        principalSchema: "aca",
                        principalTable: "ClassPeriodSet",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClassPeriod_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClassPeriod_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AttendanceStanding",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RegistrationId = table.Column<int>(type: "int", nullable: false),
                    AveragePercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    Standing = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CollegiateThreshold = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    DisCollegiateThreshold = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false),
                    FixedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceStanding", x => x.Id);
                    table.CheckConstraint("CK_AttendanceStanding_AveragePercent", "[AveragePercent] IS NULL OR [AveragePercent] BETWEEN 0 AND 100");
                    table.CheckConstraint("CK_AttendanceStanding_Standing", "([Standing] = N'NotApplicable' AND [AveragePercent] IS NULL) OR ([AveragePercent] IS NOT NULL AND (([Standing] = N'Collegiate' AND [AveragePercent] >= [CollegiateThreshold]) OR ([Standing] = N'NonCollegiate' AND [AveragePercent] >= [DisCollegiateThreshold] AND [AveragePercent] < [CollegiateThreshold]) OR ([Standing] = N'DisCollegiate' AND [AveragePercent] < [DisCollegiateThreshold])))");
                    table.CheckConstraint("CK_AttendanceStanding_Thresholds", "[CollegiateThreshold] >= 75 AND [CollegiateThreshold] <= 100 AND [DisCollegiateThreshold] >= 0 AND [DisCollegiateThreshold] < [CollegiateThreshold]");
                    table.ForeignKey(
                        name: "FK_AttendanceStanding_Registration",
                        column: x => x.RegistrationId,
                        principalSchema: "aca",
                        principalTable: "Registration",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AttendanceStanding_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AttendanceStanding_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ExcusedAbsence",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RegistrationId = table.Column<int>(type: "int", nullable: false),
                    FromDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ToDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CertificateDocumentId = table.Column<int>(type: "int", nullable: false),
                    EndorsedBy = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    EndorsedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ApprovalRecordId = table.Column<int>(type: "int", nullable: true),
                    DecidedBy = table.Column<int>(type: "int", nullable: true),
                    DecidedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    DecisionReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RevokedBy = table.Column<int>(type: "int", nullable: true),
                    RevokedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    RevocationReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CorrectsId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExcusedAbsence", x => x.Id);
                    table.CheckConstraint("CK_ExcusedAbsence_Approved", "([Status] IN (N'Approved', N'Revoked') AND [ApprovalRecordId] IS NOT NULL) OR ([Status] NOT IN (N'Approved', N'Revoked') AND [ApprovalRecordId] IS NULL)");
                    table.CheckConstraint("CK_ExcusedAbsence_Dates", "[ToDate] >= [FromDate]");
                    table.CheckConstraint("CK_ExcusedAbsence_Decided", "([Status] IN (N'Approved', N'Refused', N'Revoked') AND [DecidedBy] IS NOT NULL AND [DecidedAt] IS NOT NULL) OR ([Status] IN (N'Requested', N'Withdrawn') AND [DecidedBy] IS NULL AND [DecidedAt] IS NULL)");
                    table.CheckConstraint("CK_ExcusedAbsence_NotOwnApproval", "[DecidedBy] IS NULL OR [DecidedBy] <> [CreatedBy]");
                    table.CheckConstraint("CK_ExcusedAbsence_Refused", "[Status] <> N'Refused' OR [DecisionReason] IS NOT NULL");
                    table.CheckConstraint("CK_ExcusedAbsence_Revoked", "([Status] = N'Revoked' AND [RevokedBy] IS NOT NULL AND [RevokedAt] IS NOT NULL AND [RevocationReason] IS NOT NULL) OR ([Status] <> N'Revoked' AND [RevokedBy] IS NULL AND [RevokedAt] IS NULL AND [RevocationReason] IS NULL)");
                    table.CheckConstraint("CK_ExcusedAbsence_Status", "[Status] IN (N'Requested', N'Approved', N'Refused', N'Withdrawn', N'Revoked')");
                    table.ForeignKey(
                        name: "FK_ExcusedAbsence_ApprovalRecord",
                        column: x => x.ApprovalRecordId,
                        principalSchema: "sec",
                        principalTable: "ApprovalRecord",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExcusedAbsence_ExcusedAbsence_CorrectsId",
                        column: x => x.CorrectsId,
                        principalSchema: "aca",
                        principalTable: "ExcusedAbsence",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExcusedAbsence_Registration",
                        column: x => x.RegistrationId,
                        principalSchema: "aca",
                        principalTable: "Registration",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExcusedAbsence_UploadedDocument_CertificateDocumentId",
                        column: x => x.CertificateDocumentId,
                        principalSchema: "sec",
                        principalTable: "UploadedDocument",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExcusedAbsence_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExcusedAbsence_UserAccount_DecidedBy",
                        column: x => x.DecidedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExcusedAbsence_UserAccount_RevokedBy",
                        column: x => x.RevokedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ExcusedAbsence_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "RegistrationCourse",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RegistrationId = table.Column<int>(type: "int", nullable: false),
                    AcademicTermId = table.Column<int>(type: "int", nullable: false),
                    OfferingId = table.Column<int>(type: "int", nullable: false),
                    RemovedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    RemovalReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegistrationCourse", x => x.Id);
                    table.UniqueConstraint("UX_RegistrationCourse_Id_OfferingId", x => new { x.Id, x.OfferingId });
                    table.CheckConstraint("CK_RegistrationCourse_Removed", "([RemovedAt] IS NULL AND [RemovalReason] IS NULL) OR ([RemovedAt] IS NOT NULL AND [RemovalReason] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_RegistrationCourse_Offering",
                        columns: x => new { x.OfferingId, x.AcademicTermId },
                        principalSchema: "aca",
                        principalTable: "Offering",
                        principalColumns: new[] { "Id", "AcademicTermId" });
                    table.ForeignKey(
                        name: "FK_RegistrationCourse_Registration",
                        columns: x => new { x.RegistrationId, x.AcademicTermId },
                        principalSchema: "aca",
                        principalTable: "Registration",
                        principalColumns: new[] { "Id", "AcademicTermId" });
                    table.ForeignKey(
                        name: "FK_RegistrationCourse_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RegistrationCourse_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "RoutineSlot",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClassRoutineId = table.Column<int>(type: "int", nullable: false),
                    AcademicTermId = table.Column<int>(type: "int", nullable: false),
                    OfferingId = table.Column<int>(type: "int", nullable: false),
                    FacultyId = table.Column<int>(type: "int", nullable: false),
                    RoomId = table.Column<int>(type: "int", nullable: false),
                    DayOfWeek = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    FirstPeriodId = table.Column<int>(type: "int", nullable: false),
                    LastPeriodId = table.Column<int>(type: "int", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    EffectiveTo = table.Column<DateOnly>(type: "date", nullable: true),
                    CancelledAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoutineSlot", x => x.Id);
                    table.UniqueConstraint("UX_RoutineSlot_Id_OfferingId", x => new { x.Id, x.OfferingId });
                    table.CheckConstraint("CK_RoutineSlot_DayOfWeek", "[DayOfWeek] IN (N'Sunday', N'Monday', N'Tuesday', N'Wednesday', N'Thursday', N'Friday', N'Saturday')");
                    table.CheckConstraint("CK_RoutineSlot_EffectiveTo", "[EffectiveTo] IS NULL OR [EffectiveTo] >= [EffectiveFrom]");
                    table.ForeignKey(
                        name: "FK_RoutineSlot_ClassPeriod_FirstPeriodId",
                        column: x => x.FirstPeriodId,
                        principalSchema: "aca",
                        principalTable: "ClassPeriod",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RoutineSlot_ClassPeriod_LastPeriodId",
                        column: x => x.LastPeriodId,
                        principalSchema: "aca",
                        principalTable: "ClassPeriod",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RoutineSlot_ClassRoutine",
                        columns: x => new { x.ClassRoutineId, x.AcademicTermId },
                        principalSchema: "aca",
                        principalTable: "ClassRoutine",
                        principalColumns: new[] { "Id", "AcademicTermId" });
                    table.ForeignKey(
                        name: "FK_RoutineSlot_Faculty",
                        column: x => x.FacultyId,
                        principalSchema: "fac",
                        principalTable: "Faculty",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RoutineSlot_Offering",
                        columns: x => new { x.OfferingId, x.AcademicTermId },
                        principalSchema: "aca",
                        principalTable: "Offering",
                        principalColumns: new[] { "Id", "AcademicTermId" });
                    table.ForeignKey(
                        name: "FK_RoutineSlot_Room",
                        column: x => x.RoomId,
                        principalSchema: "aca",
                        principalTable: "Room",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RoutineSlot_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RoutineSlot_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "CourseAttendance",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AttendanceStandingId = table.Column<int>(type: "int", nullable: false),
                    RegistrationCourseId = table.Column<int>(type: "int", nullable: false),
                    ClassesCounted = table.Column<short>(type: "smallint", nullable: false),
                    ClassesAttended = table.Column<short>(type: "smallint", nullable: false),
                    ClassesExcused = table.Column<short>(type: "smallint", nullable: false),
                    AttendancePercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    AttendanceScaleId = table.Column<int>(type: "int", nullable: false),
                    Marks = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CourseAttendance", x => x.Id);
                    table.CheckConstraint("CK_CourseAttendance_Classes", "[ClassesCounted] >= 0 AND [ClassesExcused] >= 0 AND [ClassesAttended] BETWEEN 0 AND [ClassesCounted]");
                    table.CheckConstraint("CK_CourseAttendance_Percent", "([ClassesCounted] = 0 AND [AttendancePercent] IS NULL AND [Marks] IS NULL) OR ([ClassesCounted] > 0 AND [AttendancePercent] IS NOT NULL AND [Marks] IS NOT NULL AND [AttendancePercent] BETWEEN 0 AND 100 AND [Marks] >= 0)");
                    table.ForeignKey(
                        name: "FK_CourseAttendance_AttendanceScale",
                        column: x => x.AttendanceScaleId,
                        principalSchema: "aca",
                        principalTable: "AttendanceScale",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CourseAttendance_AttendanceStanding",
                        column: x => x.AttendanceStandingId,
                        principalSchema: "aca",
                        principalTable: "AttendanceStanding",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CourseAttendance_RegistrationCourse",
                        column: x => x.RegistrationCourseId,
                        principalSchema: "aca",
                        principalTable: "RegistrationCourse",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CourseAttendance_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_CourseAttendance_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClassSession",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OfferingId = table.Column<int>(type: "int", nullable: false),
                    RoutineSlotId = table.Column<int>(type: "int", nullable: true),
                    MakesUpForId = table.Column<int>(type: "int", nullable: true),
                    ClassDate = table.Column<DateOnly>(type: "date", nullable: false),
                    StartTime = table.Column<TimeOnly>(type: "time(0)", precision: 0, nullable: false),
                    EndTime = table.Column<TimeOnly>(type: "time(0)", precision: 0, nullable: false),
                    RoomId = table.Column<int>(type: "int", nullable: false),
                    FacultyId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CancellationReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RecordedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassSession", x => x.Id);
                    table.UniqueConstraint("UX_ClassSession_Id_OfferingId", x => new { x.Id, x.OfferingId });
                    table.CheckConstraint("CK_ClassSession_Cancelled", "([Status] = N'Cancelled' AND [CancellationReason] IS NOT NULL) OR ([Status] <> N'Cancelled' AND [CancellationReason] IS NULL)");
                    table.CheckConstraint("CK_ClassSession_MakeUp", "[MakesUpForId] IS NULL OR ([RoutineSlotId] IS NULL AND [MakesUpForId] <> [Id])");
                    table.CheckConstraint("CK_ClassSession_Planned", "[Status] <> N'Planned' OR [RoutineSlotId] IS NULL");
                    table.CheckConstraint("CK_ClassSession_Recorded", "([Status] = N'Planned' AND [RecordedAt] IS NULL) OR ([Status] <> N'Planned' AND [RecordedAt] IS NOT NULL)");
                    table.CheckConstraint("CK_ClassSession_Status", "[Status] IN (N'Planned', N'Held', N'Cancelled')");
                    table.CheckConstraint("CK_ClassSession_Times", "[EndTime] > [StartTime]");
                    table.ForeignKey(
                        name: "FK_ClassSession_ClassSession",
                        columns: x => new { x.MakesUpForId, x.OfferingId },
                        principalSchema: "aca",
                        principalTable: "ClassSession",
                        principalColumns: new[] { "Id", "OfferingId" });
                    table.ForeignKey(
                        name: "FK_ClassSession_Faculty",
                        column: x => x.FacultyId,
                        principalSchema: "fac",
                        principalTable: "Faculty",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClassSession_Offering",
                        column: x => x.OfferingId,
                        principalSchema: "aca",
                        principalTable: "Offering",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClassSession_Room",
                        column: x => x.RoomId,
                        principalSchema: "aca",
                        principalTable: "Room",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClassSession_RoutineSlot",
                        columns: x => new { x.RoutineSlotId, x.OfferingId },
                        principalSchema: "aca",
                        principalTable: "RoutineSlot",
                        principalColumns: new[] { "Id", "OfferingId" });
                    table.ForeignKey(
                        name: "FK_ClassSession_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClassSession_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AttendanceRecord",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClassSessionId = table.Column<int>(type: "int", nullable: false),
                    RegistrationCourseId = table.Column<int>(type: "int", nullable: false),
                    OfferingId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceRecord", x => x.Id);
                    table.CheckConstraint("CK_AttendanceRecord_Status", "[Status] IN (N'Present', N'Absent', N'Late')");
                    table.ForeignKey(
                        name: "FK_AttendanceRecord_ClassSession",
                        columns: x => new { x.ClassSessionId, x.OfferingId },
                        principalSchema: "aca",
                        principalTable: "ClassSession",
                        principalColumns: new[] { "Id", "OfferingId" });
                    table.ForeignKey(
                        name: "FK_AttendanceRecord_RegistrationCourse",
                        columns: x => new { x.RegistrationCourseId, x.OfferingId },
                        principalSchema: "aca",
                        principalTable: "RegistrationCourse",
                        principalColumns: new[] { "Id", "OfferingId" });
                    table.ForeignKey(
                        name: "FK_AttendanceRecord_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AttendanceRecord_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ClassSessionCorrection",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ClassSessionId = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClassSessionCorrection", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ClassSessionCorrection_ClassSession",
                        column: x => x.ClassSessionId,
                        principalSchema: "aca",
                        principalTable: "ClassSession",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClassSessionCorrection_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ClassSessionCorrection_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.InsertData(
                schema: "aca",
                table: "AttendanceScale",
                columns: new[] { "Id", "ApprovalRecordId", "CreatedAt", "CreatedBy", "DepartmentId", "EffectiveFrom", "IsCurrent", "MaximumMarks", "Reason", "SupersedesId", "UpdatedAt", "UpdatedBy", "VersionNo" },
                values: new object[,]
                {
                    { 1, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 1, new DateOnly(2000, 1, 1), true, 10m, null, null, null, null, 1 },
                    { 2, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2, new DateOnly(2000, 1, 1), true, 10m, null, null, null, null, 1 },
                    { 3, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3, new DateOnly(2000, 1, 1), true, 10m, null, null, null, null, 1 },
                    { 4, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4, new DateOnly(2000, 1, 1), true, 10m, null, null, null, null, 1 }
                });

            migrationBuilder.InsertData(
                schema: "aca",
                table: "ClassPeriodSet",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "DepartmentId", "EffectiveFrom", "IsCurrent", "Reason", "SupersedesId", "UpdatedAt", "UpdatedBy", "VersionNo" },
                values: new object[,]
                {
                    { 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 1, new DateOnly(2000, 1, 1), true, null, null, null, null, 1 },
                    { 2, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2, new DateOnly(2000, 1, 1), true, null, null, null, null, 1 },
                    { 3, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3, new DateOnly(2000, 1, 1), true, null, null, null, null, 1 },
                    { 4, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4, new DateOnly(2000, 1, 1), true, null, null, null, null, 1 }
                });

            migrationBuilder.InsertData(
                schema: "sec",
                table: "Permission",
                columns: new[] { "Id", "Code", "CreatedAt", "CreatedBy", "IsExport", "Name", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 114, "ACA.Registration.View", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "See registrations", null, null },
                    { 115, "ACA.Registration.Manage", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Start the opening of the registrations again", null, null },
                    { 116, "ACA.Registration.Export", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Export registration lists", null, null },
                    { 117, "ACA.ClassPeriod.Manage", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Set the class periods", null, null },
                    { 118, "ACA.Routine.View", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "See class routines", null, null },
                    { 119, "ACA.Routine.Manage", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Write and publish class routines", null, null },
                    { 120, "ACA.Routine.Export", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Export class routines", null, null },
                    { 121, "ACA.Attendance.Record", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Record the attendance of the own classes", null, null },
                    { 122, "ACA.Attendance.Correct", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Correct attendance after the 3 days", null, null },
                    { 123, "ACA.Attendance.View", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "See attendance and standing", null, null },
                    { 124, "ACA.Attendance.Export", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Export attendance lists", null, null },
                    { 125, "ACA.ExcusedAbsence.Request", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Enter requests for excused absence", null, null },
                    { 126, "ACA.ExcusedAbsence.Approve", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Approve excused absence", null, null },
                    { 127, "ACA.AttendanceScale.Manage", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Change the attendance scale", null, null }
                });

            migrationBuilder.InsertData(
                schema: "aca",
                table: "AttendanceScaleBand",
                columns: new[] { "Id", "AttendanceScaleId", "CreatedAt", "CreatedBy", "LowerBound", "Marks", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 1, 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 90m, 10m, null, null },
                    { 2, 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 85m, 9m, null, null },
                    { 3, 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 80m, 8m, null, null },
                    { 4, 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 75m, 7m, null, null },
                    { 5, 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 70m, 6m, null, null },
                    { 6, 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 65m, 5m, null, null },
                    { 7, 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 60m, 4m, null, null },
                    { 8, 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 0m, 0m, null, null },
                    { 9, 2, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 90m, 10m, null, null },
                    { 10, 2, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 85m, 9m, null, null },
                    { 11, 2, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 80m, 8m, null, null },
                    { 12, 2, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 75m, 7m, null, null },
                    { 13, 2, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 70m, 6m, null, null },
                    { 14, 2, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 65m, 5m, null, null },
                    { 15, 2, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 60m, 4m, null, null },
                    { 16, 2, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 0m, 0m, null, null },
                    { 17, 3, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 90m, 10m, null, null },
                    { 18, 3, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 85m, 9m, null, null },
                    { 19, 3, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 80m, 8m, null, null },
                    { 20, 3, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 75m, 7m, null, null },
                    { 21, 3, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 70m, 6m, null, null },
                    { 22, 3, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 65m, 5m, null, null },
                    { 23, 3, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 60m, 4m, null, null },
                    { 24, 3, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 0m, 0m, null, null },
                    { 25, 4, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 90m, 10m, null, null },
                    { 26, 4, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 85m, 9m, null, null },
                    { 27, 4, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 80m, 8m, null, null },
                    { 28, 4, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 75m, 7m, null, null },
                    { 29, 4, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 70m, 6m, null, null },
                    { 30, 4, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 65m, 5m, null, null },
                    { 31, 4, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 60m, 4m, null, null },
                    { 32, 4, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 0m, 0m, null, null }
                });

            migrationBuilder.InsertData(
                schema: "aca",
                table: "ClassPeriod",
                columns: new[] { "Id", "ClassPeriodSetId", "CreatedAt", "CreatedBy", "EndTime", "PeriodNo", "PeriodType", "StartTime", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 1, 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(9, 0, 0), (byte)1, "Theory", new TimeOnly(8, 0, 0), null, null },
                    { 2, 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(10, 0, 0), (byte)2, "Theory", new TimeOnly(9, 0, 0), null, null },
                    { 3, 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(11, 0, 0), (byte)3, "Theory", new TimeOnly(10, 0, 0), null, null },
                    { 4, 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(12, 0, 0), (byte)4, "Theory", new TimeOnly(11, 0, 0), null, null },
                    { 5, 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(13, 0, 0), (byte)5, "Theory", new TimeOnly(12, 0, 0), null, null },
                    { 6, 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(15, 0, 0), (byte)6, "Theory", new TimeOnly(14, 0, 0), null, null },
                    { 7, 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(16, 0, 0), (byte)7, "Theory", new TimeOnly(15, 0, 0), null, null },
                    { 8, 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(17, 0, 0), (byte)8, "Theory", new TimeOnly(16, 0, 0), null, null },
                    { 9, 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(9, 30, 0), (byte)1, "Sessional", new TimeOnly(8, 0, 0), null, null },
                    { 10, 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(11, 0, 0), (byte)2, "Sessional", new TimeOnly(9, 30, 0), null, null },
                    { 11, 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(12, 30, 0), (byte)3, "Sessional", new TimeOnly(11, 0, 0), null, null },
                    { 12, 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(15, 30, 0), (byte)4, "Sessional", new TimeOnly(14, 0, 0), null, null },
                    { 13, 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(17, 0, 0), (byte)5, "Sessional", new TimeOnly(15, 30, 0), null, null },
                    { 14, 2, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(9, 0, 0), (byte)1, "Theory", new TimeOnly(8, 0, 0), null, null },
                    { 15, 2, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(10, 0, 0), (byte)2, "Theory", new TimeOnly(9, 0, 0), null, null },
                    { 16, 2, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(11, 0, 0), (byte)3, "Theory", new TimeOnly(10, 0, 0), null, null },
                    { 17, 2, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(12, 0, 0), (byte)4, "Theory", new TimeOnly(11, 0, 0), null, null },
                    { 18, 2, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(13, 0, 0), (byte)5, "Theory", new TimeOnly(12, 0, 0), null, null },
                    { 19, 2, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(15, 0, 0), (byte)6, "Theory", new TimeOnly(14, 0, 0), null, null },
                    { 20, 2, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(16, 0, 0), (byte)7, "Theory", new TimeOnly(15, 0, 0), null, null },
                    { 21, 2, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(17, 0, 0), (byte)8, "Theory", new TimeOnly(16, 0, 0), null, null },
                    { 22, 2, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(9, 30, 0), (byte)1, "Sessional", new TimeOnly(8, 0, 0), null, null },
                    { 23, 2, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(11, 0, 0), (byte)2, "Sessional", new TimeOnly(9, 30, 0), null, null },
                    { 24, 2, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(12, 30, 0), (byte)3, "Sessional", new TimeOnly(11, 0, 0), null, null },
                    { 25, 2, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(15, 30, 0), (byte)4, "Sessional", new TimeOnly(14, 0, 0), null, null },
                    { 26, 2, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(17, 0, 0), (byte)5, "Sessional", new TimeOnly(15, 30, 0), null, null },
                    { 27, 3, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(9, 0, 0), (byte)1, "Theory", new TimeOnly(8, 0, 0), null, null },
                    { 28, 3, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(10, 0, 0), (byte)2, "Theory", new TimeOnly(9, 0, 0), null, null },
                    { 29, 3, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(11, 0, 0), (byte)3, "Theory", new TimeOnly(10, 0, 0), null, null },
                    { 30, 3, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(12, 0, 0), (byte)4, "Theory", new TimeOnly(11, 0, 0), null, null },
                    { 31, 3, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(13, 0, 0), (byte)5, "Theory", new TimeOnly(12, 0, 0), null, null },
                    { 32, 3, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(15, 0, 0), (byte)6, "Theory", new TimeOnly(14, 0, 0), null, null },
                    { 33, 3, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(16, 0, 0), (byte)7, "Theory", new TimeOnly(15, 0, 0), null, null },
                    { 34, 3, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(17, 0, 0), (byte)8, "Theory", new TimeOnly(16, 0, 0), null, null },
                    { 35, 3, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(9, 30, 0), (byte)1, "Sessional", new TimeOnly(8, 0, 0), null, null },
                    { 36, 3, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(11, 0, 0), (byte)2, "Sessional", new TimeOnly(9, 30, 0), null, null },
                    { 37, 3, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(12, 30, 0), (byte)3, "Sessional", new TimeOnly(11, 0, 0), null, null },
                    { 38, 3, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(15, 30, 0), (byte)4, "Sessional", new TimeOnly(14, 0, 0), null, null },
                    { 39, 3, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(17, 0, 0), (byte)5, "Sessional", new TimeOnly(15, 30, 0), null, null },
                    { 40, 4, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(9, 0, 0), (byte)1, "Theory", new TimeOnly(8, 0, 0), null, null },
                    { 41, 4, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(10, 0, 0), (byte)2, "Theory", new TimeOnly(9, 0, 0), null, null },
                    { 42, 4, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(11, 0, 0), (byte)3, "Theory", new TimeOnly(10, 0, 0), null, null },
                    { 43, 4, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(12, 0, 0), (byte)4, "Theory", new TimeOnly(11, 0, 0), null, null },
                    { 44, 4, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(13, 0, 0), (byte)5, "Theory", new TimeOnly(12, 0, 0), null, null },
                    { 45, 4, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(15, 0, 0), (byte)6, "Theory", new TimeOnly(14, 0, 0), null, null },
                    { 46, 4, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(16, 0, 0), (byte)7, "Theory", new TimeOnly(15, 0, 0), null, null },
                    { 47, 4, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(17, 0, 0), (byte)8, "Theory", new TimeOnly(16, 0, 0), null, null },
                    { 48, 4, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(9, 30, 0), (byte)1, "Sessional", new TimeOnly(8, 0, 0), null, null },
                    { 49, 4, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(11, 0, 0), (byte)2, "Sessional", new TimeOnly(9, 30, 0), null, null },
                    { 50, 4, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(12, 30, 0), (byte)3, "Sessional", new TimeOnly(11, 0, 0), null, null },
                    { 51, 4, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(15, 30, 0), (byte)4, "Sessional", new TimeOnly(14, 0, 0), null, null },
                    { 52, 4, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, new TimeOnly(17, 0, 0), (byte)5, "Sessional", new TimeOnly(15, 30, 0), null, null }
                });

            migrationBuilder.InsertData(
                schema: "sec",
                table: "RolePermission",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "IsAllowed", "PermissionId", "RoleId", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 11405, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 114, 5, null, null },
                    { 11406, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 114, 6, null, null },
                    { 11411, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 114, 11, null, null },
                    { 11412, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 114, 12, null, null },
                    { 11413, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 114, 13, null, null },
                    { 11513, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 115, 13, null, null },
                    { 11605, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 116, 5, null, null },
                    { 11613, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 116, 13, null, null },
                    { 11705, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 117, 5, null, null },
                    { 11803, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 118, 3, null, null },
                    { 11805, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 118, 5, null, null },
                    { 11806, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 118, 6, null, null },
                    { 11813, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 118, 13, null, null },
                    { 11905, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 119, 5, null, null },
                    { 11906, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 119, 6, null, null },
                    { 12005, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 120, 5, null, null },
                    { 12006, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 120, 6, null, null },
                    { 12103, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 121, 3, null, null },
                    { 12205, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 122, 5, null, null },
                    { 12305, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 123, 5, null, null },
                    { 12306, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 123, 6, null, null },
                    { 12311, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 123, 11, null, null },
                    { 12312, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 123, 12, null, null },
                    { 12313, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 123, 13, null, null },
                    { 12405, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 124, 5, null, null },
                    { 12411, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 124, 11, null, null },
                    { 12506, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 125, 6, null, null },
                    { 12605, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 126, 5, null, null },
                    { 12705, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 127, 5, null, null }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecord_ClassSessionId_OfferingId",
                schema: "aca",
                table: "AttendanceRecord",
                columns: new[] { "ClassSessionId", "OfferingId" });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecord_RegistrationCourseId_OfferingId",
                schema: "aca",
                table: "AttendanceRecord",
                columns: new[] { "RegistrationCourseId", "OfferingId" })
                .Annotation("SqlServer:Include", new[] { "Status" });

            migrationBuilder.CreateIndex(
                name: "UX_AttendanceRecord_ClassSessionId_RegistrationCourseId",
                schema: "aca",
                table: "AttendanceRecord",
                columns: new[] { "ClassSessionId", "RegistrationCourseId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceScale_ApprovalRecordId",
                schema: "aca",
                table: "AttendanceScale",
                column: "ApprovalRecordId");

            migrationBuilder.CreateIndex(
                name: "UX_AttendanceScale_DepartmentId_EffectiveFrom",
                schema: "aca",
                table: "AttendanceScale",
                columns: new[] { "DepartmentId", "EffectiveFrom" },
                unique: true,
                filter: "[IsCurrent] = 1");

            migrationBuilder.CreateIndex(
                name: "UX_AttendanceScale_DepartmentId_VersionNo",
                schema: "aca",
                table: "AttendanceScale",
                columns: new[] { "DepartmentId", "VersionNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_AttendanceScale_SupersedesId",
                schema: "aca",
                table: "AttendanceScale",
                column: "SupersedesId",
                unique: true,
                filter: "[SupersedesId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_AttendanceScaleBand_AttendanceScaleId_LowerBound",
                schema: "aca",
                table: "AttendanceScaleBand",
                columns: new[] { "AttendanceScaleId", "LowerBound" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceStanding_Standing",
                schema: "aca",
                table: "AttendanceStanding",
                column: "Standing");

            migrationBuilder.CreateIndex(
                name: "UX_AttendanceStanding_RegistrationId",
                schema: "aca",
                table: "AttendanceStanding",
                column: "RegistrationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_ClassPeriod_ClassPeriodSetId_PeriodType_PeriodNo",
                schema: "aca",
                table: "ClassPeriod",
                columns: new[] { "ClassPeriodSetId", "PeriodType", "PeriodNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_ClassPeriodSet_DepartmentId_EffectiveFrom",
                schema: "aca",
                table: "ClassPeriodSet",
                columns: new[] { "DepartmentId", "EffectiveFrom" },
                unique: true,
                filter: "[IsCurrent] = 1");

            migrationBuilder.CreateIndex(
                name: "UX_ClassPeriodSet_DepartmentId_VersionNo",
                schema: "aca",
                table: "ClassPeriodSet",
                columns: new[] { "DepartmentId", "VersionNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_ClassPeriodSet_SupersedesId",
                schema: "aca",
                table: "ClassPeriodSet",
                column: "SupersedesId",
                unique: true,
                filter: "[SupersedesId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ClassRoutine_PublishedBy",
                schema: "aca",
                table: "ClassRoutine",
                column: "PublishedBy");

            migrationBuilder.CreateIndex(
                name: "IX_ClassRoutine_SectionId",
                schema: "aca",
                table: "ClassRoutine",
                column: "SectionId");

            migrationBuilder.CreateIndex(
                name: "UX_ClassRoutine_AcademicTermId_SectionId",
                schema: "aca",
                table: "ClassRoutine",
                columns: new[] { "AcademicTermId", "SectionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClassSession_ClassDate_RoomId",
                schema: "aca",
                table: "ClassSession",
                columns: new[] { "ClassDate", "RoomId" });

            migrationBuilder.CreateIndex(
                name: "IX_ClassSession_FacultyId_ClassDate",
                schema: "aca",
                table: "ClassSession",
                columns: new[] { "FacultyId", "ClassDate" });

            migrationBuilder.CreateIndex(
                name: "IX_ClassSession_MakesUpForId_OfferingId",
                schema: "aca",
                table: "ClassSession",
                columns: new[] { "MakesUpForId", "OfferingId" });

            migrationBuilder.CreateIndex(
                name: "IX_ClassSession_OfferingId_ClassDate",
                schema: "aca",
                table: "ClassSession",
                columns: new[] { "OfferingId", "ClassDate" });

            migrationBuilder.CreateIndex(
                name: "IX_ClassSession_RoomId",
                schema: "aca",
                table: "ClassSession",
                column: "RoomId");

            migrationBuilder.CreateIndex(
                name: "IX_ClassSession_RoutineSlotId_OfferingId",
                schema: "aca",
                table: "ClassSession",
                columns: new[] { "RoutineSlotId", "OfferingId" });

            migrationBuilder.CreateIndex(
                name: "UX_ClassSession_MakesUpForId",
                schema: "aca",
                table: "ClassSession",
                column: "MakesUpForId",
                unique: true,
                filter: "[MakesUpForId] IS NOT NULL AND [Status] <> N'Cancelled'");

            migrationBuilder.CreateIndex(
                name: "UX_ClassSession_OfferingId_ClassDate_StartTime",
                schema: "aca",
                table: "ClassSession",
                columns: new[] { "OfferingId", "ClassDate", "StartTime" },
                unique: true,
                filter: "[RoutineSlotId] IS NULL AND [Status] <> N'Cancelled'");

            migrationBuilder.CreateIndex(
                name: "UX_ClassSession_RoutineSlotId_ClassDate",
                schema: "aca",
                table: "ClassSession",
                columns: new[] { "RoutineSlotId", "ClassDate" },
                unique: true,
                filter: "[RoutineSlotId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ClassSessionCorrection_ClassSessionId",
                schema: "aca",
                table: "ClassSessionCorrection",
                column: "ClassSessionId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseAttendance_AttendanceScaleId",
                schema: "aca",
                table: "CourseAttendance",
                column: "AttendanceScaleId");

            migrationBuilder.CreateIndex(
                name: "IX_CourseAttendance_AttendanceStandingId",
                schema: "aca",
                table: "CourseAttendance",
                column: "AttendanceStandingId");

            migrationBuilder.CreateIndex(
                name: "UX_CourseAttendance_RegistrationCourseId",
                schema: "aca",
                table: "CourseAttendance",
                column: "RegistrationCourseId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExcusedAbsence_ApprovalRecordId",
                schema: "aca",
                table: "ExcusedAbsence",
                column: "ApprovalRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_ExcusedAbsence_CertificateDocumentId",
                schema: "aca",
                table: "ExcusedAbsence",
                column: "CertificateDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_ExcusedAbsence_DecidedBy",
                schema: "aca",
                table: "ExcusedAbsence",
                column: "DecidedBy");

            migrationBuilder.CreateIndex(
                name: "IX_ExcusedAbsence_RegistrationId",
                schema: "aca",
                table: "ExcusedAbsence",
                column: "RegistrationId");

            migrationBuilder.CreateIndex(
                name: "IX_ExcusedAbsence_RevokedBy",
                schema: "aca",
                table: "ExcusedAbsence",
                column: "RevokedBy");

            migrationBuilder.CreateIndex(
                name: "IX_ExcusedAbsence_Status",
                schema: "aca",
                table: "ExcusedAbsence",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "UX_ExcusedAbsence_CorrectsId",
                schema: "aca",
                table: "ExcusedAbsence",
                column: "CorrectsId",
                unique: true,
                filter: "[CorrectsId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Registration_AcademicTermId_Status",
                schema: "aca",
                table: "Registration",
                columns: new[] { "AcademicTermId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Registration_SectionId_AcademicTermId",
                schema: "aca",
                table: "Registration",
                columns: new[] { "SectionId", "AcademicTermId" });

            migrationBuilder.CreateIndex(
                name: "IX_Registration_StudentId",
                schema: "aca",
                table: "Registration",
                column: "StudentId");

            migrationBuilder.CreateIndex(
                name: "UX_Registration_StudentId_AcademicTermId",
                schema: "aca",
                table: "Registration",
                columns: new[] { "StudentId", "AcademicTermId" },
                unique: true,
                filter: "[Status] <> N'Cancelled'");

            migrationBuilder.CreateIndex(
                name: "IX_RegistrationCourse_OfferingId_AcademicTermId",
                schema: "aca",
                table: "RegistrationCourse",
                columns: new[] { "OfferingId", "AcademicTermId" });

            migrationBuilder.CreateIndex(
                name: "IX_RegistrationCourse_RegistrationId_AcademicTermId",
                schema: "aca",
                table: "RegistrationCourse",
                columns: new[] { "RegistrationId", "AcademicTermId" });

            migrationBuilder.CreateIndex(
                name: "UX_RegistrationCourse_RegistrationId_OfferingId",
                schema: "aca",
                table: "RegistrationCourse",
                columns: new[] { "RegistrationId", "OfferingId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RoutineSlot_AcademicTermId_DayOfWeek",
                schema: "aca",
                table: "RoutineSlot",
                columns: new[] { "AcademicTermId", "DayOfWeek" });

            migrationBuilder.CreateIndex(
                name: "IX_RoutineSlot_ClassRoutineId_AcademicTermId",
                schema: "aca",
                table: "RoutineSlot",
                columns: new[] { "ClassRoutineId", "AcademicTermId" });

            migrationBuilder.CreateIndex(
                name: "IX_RoutineSlot_FacultyId_AcademicTermId",
                schema: "aca",
                table: "RoutineSlot",
                columns: new[] { "FacultyId", "AcademicTermId" });

            migrationBuilder.CreateIndex(
                name: "IX_RoutineSlot_FirstPeriodId",
                schema: "aca",
                table: "RoutineSlot",
                column: "FirstPeriodId");

            migrationBuilder.CreateIndex(
                name: "IX_RoutineSlot_LastPeriodId",
                schema: "aca",
                table: "RoutineSlot",
                column: "LastPeriodId");

            migrationBuilder.CreateIndex(
                name: "IX_RoutineSlot_OfferingId_AcademicTermId",
                schema: "aca",
                table: "RoutineSlot",
                columns: new[] { "OfferingId", "AcademicTermId" });

            migrationBuilder.CreateIndex(
                name: "IX_RoutineSlot_RoomId_AcademicTermId",
                schema: "aca",
                table: "RoutineSlot",
                columns: new[] { "RoomId", "AcademicTermId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AttendanceRecord",
                schema: "aca");

            migrationBuilder.DropTable(
                name: "AttendanceScaleBand",
                schema: "aca");

            migrationBuilder.DropTable(
                name: "ClassSessionCorrection",
                schema: "aca");

            migrationBuilder.DropTable(
                name: "CourseAttendance",
                schema: "aca");

            migrationBuilder.DropTable(
                name: "ExcusedAbsence",
                schema: "aca");

            migrationBuilder.DropTable(
                name: "ClassSession",
                schema: "aca");

            migrationBuilder.DropTable(
                name: "AttendanceScale",
                schema: "aca");

            migrationBuilder.DropTable(
                name: "AttendanceStanding",
                schema: "aca");

            migrationBuilder.DropTable(
                name: "RegistrationCourse",
                schema: "aca");

            migrationBuilder.DropTable(
                name: "RoutineSlot",
                schema: "aca");

            migrationBuilder.DropTable(
                name: "Registration",
                schema: "aca");

            migrationBuilder.DropTable(
                name: "ClassPeriod",
                schema: "aca");

            migrationBuilder.DropTable(
                name: "ClassRoutine",
                schema: "aca");

            migrationBuilder.DropTable(
                name: "ClassPeriodSet",
                schema: "aca");

            migrationBuilder.DropUniqueConstraint(
                name: "UX_Offering_Id_AcademicTermId",
                schema: "aca",
                table: "Offering");

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 11405);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 11406);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 11411);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 11412);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 11413);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 11513);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 11605);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 11613);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 11705);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 11803);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 11805);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 11806);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 11813);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 11905);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 11906);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 12005);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 12006);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 12103);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 12205);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 12305);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 12306);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 12311);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 12312);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 12313);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 12405);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 12411);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 12506);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 12605);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 12705);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 114);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 115);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 116);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 117);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 118);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 119);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 120);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 121);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 122);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 123);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 124);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 125);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 126);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 127);
        }
    }
}
