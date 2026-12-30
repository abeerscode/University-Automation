using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace UA.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class FIN1_FeesFinance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ImportBatch_ImportType",
                schema: "sec",
                table: "ImportBatch");

            migrationBuilder.EnsureSchema(
                name: "fin");

            migrationBuilder.AddColumn<int>(
                name: "LateFineDueId",
                schema: "aca",
                table: "Registration",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SemesterFeeDueId",
                schema: "aca",
                table: "Registration",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FineDueId",
                schema: "aca",
                table: "AttendanceStanding",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "FeeType",
                schema: "fin",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "100000, 1"),
                    Code = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ChargeUnit = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    DueDays = table.Column<short>(type: "smallint", nullable: true),
                    LapsesUnpaid = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeeType", x => x.Id);
                    table.CheckConstraint("CK_FeeType_ChargeUnit", "[ChargeUnit] IN (N'PerSemester', N'PerCourse', N'PerApplication', N'PerRequest', N'PerEvent')");
                    table.ForeignKey(
                        name: "FK_FeeType_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_FeeType_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "GatewaySettlementLine",
                schema: "fin",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ImportBatchId = table.Column<int>(type: "int", nullable: false),
                    Gateway = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TransactionId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SettledOn = table.Column<DateOnly>(type: "date", nullable: false),
                    LineReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GatewaySettlementLine", x => x.Id);
                    table.CheckConstraint("CK_GatewaySettlementLine_Amount", "[Amount] <> 0");
                    table.CheckConstraint("CK_GatewaySettlementLine_Gateway", "[Gateway] IN (N'Fake', N'Bkash')");
                    table.ForeignKey(
                        name: "FK_GatewaySettlementLine_ImportBatch",
                        column: x => x.ImportBatchId,
                        principalSchema: "sec",
                        principalTable: "ImportBatch",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_GatewaySettlementLine_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_GatewaySettlementLine_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "LedgerAccount",
                schema: "fin",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StudentId = table.Column<string>(type: "char(8)", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LedgerAccount", x => x.Id);
                    table.CheckConstraint("CK_LedgerAccount_Owner", "[StudentId] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_LedgerAccount_Student",
                        column: x => x.StudentId,
                        principalSchema: "stu",
                        principalTable: "Student",
                        principalColumn: "StudentId");
                    table.ForeignKey(
                        name: "FK_LedgerAccount_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_LedgerAccount_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "FeeRate",
                schema: "fin",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "100000, 1"),
                    FeeTypeId = table.Column<int>(type: "int", nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: true),
                    CourseType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    FromAdmissionYear = table.Column<short>(type: "smallint", nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IsProvisional = table.Column<bool>(type: "bit", nullable: false),
                    ApprovalRecordId = table.Column<int>(type: "int", nullable: true),
                    VersionNo = table.Column<int>(type: "int", nullable: false),
                    SupersedesId = table.Column<int>(type: "int", nullable: true),
                    IsCurrent = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FeeRate", x => x.Id);
                    table.CheckConstraint("CK_FeeRate_Amount", "[Amount] >= 0");
                    table.CheckConstraint("CK_FeeRate_Approval", "[IsProvisional] = 1 OR [ApprovalRecordId] IS NOT NULL");
                    table.CheckConstraint("CK_FeeRate_CourseType", "[CourseType] IN (N'Theory', N'Sessional', N'ProjectThesis', N'Internship', N'VivaVoce')");
                    table.CheckConstraint("CK_FeeRate_EffectiveFrom", "DAY([EffectiveFrom]) = 1 AND MONTH([EffectiveFrom]) IN (1, 7)");
                    table.CheckConstraint("CK_FeeRate_FromAdmissionYear", "[FromAdmissionYear] BETWEEN 2000 AND 2100");
                    table.CheckConstraint("CK_FeeRate_VersionNo", "[VersionNo] >= 1");
                    table.ForeignKey(
                        name: "FK_FeeRate_ApprovalRecord",
                        column: x => x.ApprovalRecordId,
                        principalSchema: "sec",
                        principalTable: "ApprovalRecord",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_FeeRate_Department",
                        column: x => x.DepartmentId,
                        principalSchema: "aca",
                        principalTable: "Department",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_FeeRate_FeeRate_SupersedesId",
                        column: x => x.SupersedesId,
                        principalSchema: "fin",
                        principalTable: "FeeRate",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_FeeRate_FeeType",
                        column: x => x.FeeTypeId,
                        principalSchema: "fin",
                        principalTable: "FeeType",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_FeeRate_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_FeeRate_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Due",
                schema: "fin",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LedgerAccountId = table.Column<int>(type: "int", nullable: false),
                    FeeTypeId = table.Column<int>(type: "int", nullable: false),
                    AcademicTermId = table.Column<int>(type: "int", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CancelledAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    CancellationReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ImportBatchId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Due", x => x.Id);
                    table.UniqueConstraint("UX_Due_Id_LedgerAccountId", x => new { x.Id, x.LedgerAccountId });
                    table.CheckConstraint("CK_Due_Amount", "[Amount] > 0");
                    table.CheckConstraint("CK_Due_Cancelled", "([Status] = N'Cancelled' AND [CancelledAt] IS NOT NULL AND [CancellationReason] IS NOT NULL) OR ([Status] <> N'Cancelled' AND [CancelledAt] IS NULL AND [CancellationReason] IS NULL)");
                    table.CheckConstraint("CK_Due_Status", "[Status] IN (N'Open', N'Settled', N'Cancelled')");
                    table.ForeignKey(
                        name: "FK_Due_AcademicTerm",
                        column: x => x.AcademicTermId,
                        principalSchema: "aca",
                        principalTable: "AcademicTerm",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Due_FeeType",
                        column: x => x.FeeTypeId,
                        principalSchema: "fin",
                        principalTable: "FeeType",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Due_ImportBatch",
                        column: x => x.ImportBatchId,
                        principalSchema: "sec",
                        principalTable: "ImportBatch",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Due_LedgerAccount",
                        column: x => x.LedgerAccountId,
                        principalSchema: "fin",
                        principalTable: "LedgerAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Due_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Due_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "GatewayPayment",
                schema: "fin",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LedgerAccountId = table.Column<int>(type: "int", nullable: false),
                    Gateway = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    OrderNo = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ServiceCharge = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 0m),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TransactionId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ReceivedAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    CompletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    NextCheckAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    FailureReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ResolvedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    ResolvedBy = table.Column<int>(type: "int", nullable: true),
                    Resolution = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GatewayPayment", x => x.Id);
                    table.UniqueConstraint("UX_GatewayPayment_Id_LedgerAccountId", x => new { x.Id, x.LedgerAccountId });
                    table.CheckConstraint("CK_GatewayPayment_Amount", "[Amount] > 0 AND [ServiceCharge] >= 0");
                    table.CheckConstraint("CK_GatewayPayment_Gateway", "[Gateway] IN (N'Fake', N'Bkash')");
                    table.CheckConstraint("CK_GatewayPayment_Match", "([Status] <> N'Successful' OR [ReceivedAmount] = [Amount]) AND ([Status] <> N'Mismatch' OR [ReceivedAmount] <> [Amount])");
                    table.CheckConstraint("CK_GatewayPayment_Resolved", "([ResolvedAt] IS NULL AND [ResolvedBy] IS NULL AND [Resolution] IS NULL) OR ([ResolvedAt] IS NOT NULL AND [ResolvedBy] IS NOT NULL AND [Resolution] IS NOT NULL)");
                    table.CheckConstraint("CK_GatewayPayment_Status", "[Status] IN (N'Pending', N'Successful', N'Failed', N'Unconfirmed', N'Mismatch')");
                    table.CheckConstraint("CK_GatewayPayment_Successful", "[Status] NOT IN (N'Successful', N'Mismatch') OR ([TransactionId] IS NOT NULL AND [ReceivedAmount] IS NOT NULL AND [CompletedAt] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_GatewayPayment_LedgerAccount",
                        column: x => x.LedgerAccountId,
                        principalSchema: "fin",
                        principalTable: "LedgerAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_GatewayPayment_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_GatewayPayment_UserAccount_ResolvedBy",
                        column: x => x.ResolvedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_GatewayPayment_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "DueLine",
                schema: "fin",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DueId = table.Column<int>(type: "int", nullable: false),
                    FeeRateId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<short>(type: "smallint", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DueLine", x => x.Id);
                    table.CheckConstraint("CK_DueLine_Quantity", "[Quantity] >= 1");
                    table.ForeignKey(
                        name: "FK_DueLine_Due",
                        column: x => x.DueId,
                        principalSchema: "fin",
                        principalTable: "Due",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_DueLine_FeeRate",
                        column: x => x.FeeRateId,
                        principalSchema: "fin",
                        principalTable: "FeeRate",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_DueLine_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_DueLine_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Waiver",
                schema: "fin",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LedgerAccountId = table.Column<int>(type: "int", nullable: false),
                    AcademicTermId = table.Column<int>(type: "int", nullable: false),
                    Share = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ApprovalRecordId = table.Column<int>(type: "int", nullable: false),
                    DueId = table.Column<int>(type: "int", nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    RevokedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    RevocationReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RevocationApprovalRecordId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Waiver", x => x.Id);
                    table.UniqueConstraint("UX_Waiver_Id_LedgerAccountId", x => new { x.Id, x.LedgerAccountId });
                    table.CheckConstraint("CK_Waiver_Amount", "[Amount] IS NULL OR [Amount] > 0");
                    table.CheckConstraint("CK_Waiver_Applied", "([DueId] IS NULL AND [Amount] IS NULL) OR ([DueId] IS NOT NULL AND [Amount] IS NOT NULL)");
                    table.CheckConstraint("CK_Waiver_Revoked", "([RevokedAt] IS NULL AND [RevocationReason] IS NULL AND [RevocationApprovalRecordId] IS NULL) OR ([RevokedAt] IS NOT NULL AND [RevocationReason] IS NOT NULL)");
                    table.CheckConstraint("CK_Waiver_Share", "[Share] IN (N'Full', N'Half')");
                    table.ForeignKey(
                        name: "FK_Waiver_AcademicTerm",
                        column: x => x.AcademicTermId,
                        principalSchema: "aca",
                        principalTable: "AcademicTerm",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Waiver_ApprovalRecord",
                        column: x => x.ApprovalRecordId,
                        principalSchema: "sec",
                        principalTable: "ApprovalRecord",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Waiver_ApprovalRecord_RevocationApprovalRecordId",
                        column: x => x.RevocationApprovalRecordId,
                        principalSchema: "sec",
                        principalTable: "ApprovalRecord",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Waiver_Due",
                        columns: x => new { x.DueId, x.LedgerAccountId },
                        principalSchema: "fin",
                        principalTable: "Due",
                        principalColumns: new[] { "Id", "LedgerAccountId" });
                    table.ForeignKey(
                        name: "FK_Waiver_LedgerAccount",
                        column: x => x.LedgerAccountId,
                        principalSchema: "fin",
                        principalTable: "LedgerAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Waiver_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Waiver_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "GatewayCallback",
                schema: "fin",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Gateway = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ReceivedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    SourceAddress = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    IsVerified = table.Column<bool>(type: "bit", nullable: false),
                    OrderNo = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    TransactionId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    GatewayPaymentId = table.Column<int>(type: "int", nullable: true),
                    Outcome = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Payload = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GatewayCallback", x => x.Id);
                    table.CheckConstraint("CK_GatewayCallback_Gateway", "[Gateway] IN (N'Fake', N'Bkash')");
                    table.CheckConstraint("CK_GatewayCallback_Outcome", "[Outcome] IN (N'Applied', N'Repeated', N'Rejected', N'Unknown')");
                    table.CheckConstraint("CK_GatewayCallback_Verified", "[IsVerified] = 1 OR [Outcome] = N'Rejected'");
                    table.ForeignKey(
                        name: "FK_GatewayCallback_GatewayPayment",
                        column: x => x.GatewayPaymentId,
                        principalSchema: "fin",
                        principalTable: "GatewayPayment",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "GatewayPaymentDue",
                schema: "fin",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GatewayPaymentId = table.Column<int>(type: "int", nullable: false),
                    DueId = table.Column<int>(type: "int", nullable: false),
                    LedgerAccountId = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GatewayPaymentDue", x => x.Id);
                    table.CheckConstraint("CK_GatewayPaymentDue_Amount", "[Amount] > 0");
                    table.ForeignKey(
                        name: "FK_GatewayPaymentDue_Due",
                        columns: x => new { x.DueId, x.LedgerAccountId },
                        principalSchema: "fin",
                        principalTable: "Due",
                        principalColumns: new[] { "Id", "LedgerAccountId" });
                    table.ForeignKey(
                        name: "FK_GatewayPaymentDue_GatewayPayment",
                        columns: x => new { x.GatewayPaymentId, x.LedgerAccountId },
                        principalSchema: "fin",
                        principalTable: "GatewayPayment",
                        principalColumns: new[] { "Id", "LedgerAccountId" });
                    table.ForeignKey(
                        name: "FK_GatewayPaymentDue_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_GatewayPaymentDue_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Payment",
                schema: "fin",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LedgerAccountId = table.Column<int>(type: "int", nullable: false),
                    Channel = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    GatewayPaymentId = table.Column<int>(type: "int", nullable: true),
                    BankSlipNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PaidOn = table.Column<DateOnly>(type: "date", nullable: false),
                    ReversedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    ReversalReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Payment", x => x.Id);
                    table.UniqueConstraint("UX_Payment_Id_LedgerAccountId", x => new { x.Id, x.LedgerAccountId });
                    table.CheckConstraint("CK_Payment_Amount", "[Amount] > 0");
                    table.CheckConstraint("CK_Payment_Channel", "[Channel] IN (N'Online', N'BankBooth')");
                    table.CheckConstraint("CK_Payment_OnlineStays", "[Channel] = N'BankBooth' OR [ReversedAt] IS NULL");
                    table.CheckConstraint("CK_Payment_Reversed", "([ReversedAt] IS NULL AND [ReversalReason] IS NULL) OR ([ReversedAt] IS NOT NULL AND [ReversalReason] IS NOT NULL)");
                    table.CheckConstraint("CK_Payment_Source", "([Channel] = N'Online' AND [GatewayPaymentId] IS NOT NULL AND [BankSlipNumber] IS NULL) OR ([Channel] = N'BankBooth' AND [BankSlipNumber] IS NOT NULL AND [GatewayPaymentId] IS NULL)");
                    table.ForeignKey(
                        name: "FK_Payment_GatewayPayment",
                        columns: x => new { x.GatewayPaymentId, x.LedgerAccountId },
                        principalSchema: "fin",
                        principalTable: "GatewayPayment",
                        principalColumns: new[] { "Id", "LedgerAccountId" });
                    table.ForeignKey(
                        name: "FK_Payment_LedgerAccount",
                        column: x => x.LedgerAccountId,
                        principalSchema: "fin",
                        principalTable: "LedgerAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Payment_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Payment_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "PaymentAllocation",
                schema: "fin",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PaymentId = table.Column<int>(type: "int", nullable: false),
                    DueId = table.Column<int>(type: "int", nullable: false),
                    LedgerAccountId = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ReleasedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    ReleaseReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PaymentAllocation", x => x.Id);
                    table.CheckConstraint("CK_PaymentAllocation_Amount", "[Amount] > 0");
                    table.CheckConstraint("CK_PaymentAllocation_Released", "([ReleasedAt] IS NULL AND [ReleaseReason] IS NULL) OR ([ReleasedAt] IS NOT NULL AND [ReleaseReason] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_PaymentAllocation_Due",
                        columns: x => new { x.DueId, x.LedgerAccountId },
                        principalSchema: "fin",
                        principalTable: "Due",
                        principalColumns: new[] { "Id", "LedgerAccountId" });
                    table.ForeignKey(
                        name: "FK_PaymentAllocation_Payment",
                        columns: x => new { x.PaymentId, x.LedgerAccountId },
                        principalSchema: "fin",
                        principalTable: "Payment",
                        principalColumns: new[] { "Id", "LedgerAccountId" });
                    table.ForeignKey(
                        name: "FK_PaymentAllocation_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_PaymentAllocation_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Receipt",
                schema: "fin",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PaymentId = table.Column<int>(type: "int", nullable: false),
                    ReceiptNo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PayerName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PayerReference = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Receipt", x => x.Id);
                    table.CheckConstraint("CK_Receipt_ReceiptNo", "[ReceiptNo] LIKE N'R-[0-9][0-9][0-9][0-9]-[0-9][0-9][0-9][0-9][0-9][0-9]'");
                    table.ForeignKey(
                        name: "FK_Receipt_Payment",
                        column: x => x.PaymentId,
                        principalSchema: "fin",
                        principalTable: "Payment",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Receipt_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Receipt_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Refund",
                schema: "fin",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PaymentId = table.Column<int>(type: "int", nullable: false),
                    LedgerAccountId = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Method = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    AccountReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ApprovalRecordId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TransferReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RefundedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    CancellationReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Refund", x => x.Id);
                    table.UniqueConstraint("UX_Refund_Id_LedgerAccountId", x => new { x.Id, x.LedgerAccountId });
                    table.CheckConstraint("CK_Refund_Amount", "[Amount] > 0");
                    table.CheckConstraint("CK_Refund_Cancelled", "([Status] = N'Cancelled' AND [CancellationReason] IS NOT NULL) OR ([Status] <> N'Cancelled' AND [CancellationReason] IS NULL)");
                    table.CheckConstraint("CK_Refund_Method", "[Method] IN (N'BankTransfer', N'MobileBanking', N'Cheque', N'Gateway')");
                    table.CheckConstraint("CK_Refund_Refunded", "([Status] = N'Refunded' AND [TransferReference] IS NOT NULL AND [RefundedOn] IS NOT NULL) OR ([Status] <> N'Refunded' AND [TransferReference] IS NULL AND [RefundedOn] IS NULL)");
                    table.CheckConstraint("CK_Refund_Status", "[Status] IN (N'RefundPending', N'Refunded', N'Cancelled')");
                    table.ForeignKey(
                        name: "FK_Refund_ApprovalRecord",
                        column: x => x.ApprovalRecordId,
                        principalSchema: "sec",
                        principalTable: "ApprovalRecord",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Refund_Payment",
                        columns: x => new { x.PaymentId, x.LedgerAccountId },
                        principalSchema: "fin",
                        principalTable: "Payment",
                        principalColumns: new[] { "Id", "LedgerAccountId" });
                    table.ForeignKey(
                        name: "FK_Refund_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Refund_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ReceiptLine",
                schema: "fin",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReceiptId = table.Column<int>(type: "int", nullable: false),
                    LineNo = table.Column<byte>(type: "tinyint", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ReceiptLine", x => x.Id);
                    table.CheckConstraint("CK_ReceiptLine_Amount", "[Amount] > 0");
                    table.CheckConstraint("CK_ReceiptLine_LineNo", "[LineNo] >= 1");
                    table.ForeignKey(
                        name: "FK_ReceiptLine_Receipt",
                        column: x => x.ReceiptId,
                        principalSchema: "fin",
                        principalTable: "Receipt",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ReceiptLine_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ReceiptLine_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "LedgerEntry",
                schema: "fin",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LedgerAccountId = table.Column<int>(type: "int", nullable: false),
                    EntryType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    EntryDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DueId = table.Column<int>(type: "int", nullable: true),
                    PaymentId = table.Column<int>(type: "int", nullable: true),
                    WaiverId = table.Column<int>(type: "int", nullable: true),
                    RefundId = table.Column<int>(type: "int", nullable: true),
                    ReversesId = table.Column<int>(type: "int", nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LedgerEntry", x => x.Id);
                    table.UniqueConstraint("UX_LedgerEntry_Id_LedgerAccountId", x => new { x.Id, x.LedgerAccountId });
                    table.CheckConstraint("CK_LedgerEntry_EntryType", "[EntryType] IN (N'Due', N'Payment', N'Waiver', N'DueCancellation', N'PaymentReversal', N'WaiverReversal', N'Refund', N'RefundReversal')");
                    table.CheckConstraint("CK_LedgerEntry_Reverses", "([EntryType] IN (N'DueCancellation', N'PaymentReversal', N'WaiverReversal', N'Refund', N'RefundReversal') AND [ReversesId] IS NOT NULL AND [Reason] IS NOT NULL) OR ([EntryType] NOT IN (N'DueCancellation', N'PaymentReversal', N'WaiverReversal', N'Refund', N'RefundReversal') AND [ReversesId] IS NULL)");
                    table.CheckConstraint("CK_LedgerEntry_Sign", "([EntryType] IN (N'Due', N'PaymentReversal', N'WaiverReversal', N'Refund') AND [Amount] > 0) OR ([EntryType] IN (N'Payment', N'Waiver', N'DueCancellation', N'RefundReversal') AND [Amount] < 0)");
                    table.CheckConstraint("CK_LedgerEntry_Source", "([EntryType] IN (N'Due', N'DueCancellation') AND [DueId] IS NOT NULL AND [PaymentId] IS NULL AND [WaiverId] IS NULL AND [RefundId] IS NULL) OR ([EntryType] IN (N'Payment', N'PaymentReversal') AND [PaymentId] IS NOT NULL AND [DueId] IS NULL AND [WaiverId] IS NULL AND [RefundId] IS NULL) OR ([EntryType] IN (N'Waiver', N'WaiverReversal') AND [WaiverId] IS NOT NULL AND [DueId] IS NULL AND [PaymentId] IS NULL AND [RefundId] IS NULL) OR ([EntryType] IN (N'Refund', N'RefundReversal') AND [RefundId] IS NOT NULL AND [DueId] IS NULL AND [PaymentId] IS NULL AND [WaiverId] IS NULL)");
                    table.ForeignKey(
                        name: "FK_LedgerEntry_Due",
                        columns: x => new { x.DueId, x.LedgerAccountId },
                        principalSchema: "fin",
                        principalTable: "Due",
                        principalColumns: new[] { "Id", "LedgerAccountId" });
                    table.ForeignKey(
                        name: "FK_LedgerEntry_LedgerAccount",
                        column: x => x.LedgerAccountId,
                        principalSchema: "fin",
                        principalTable: "LedgerAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_LedgerEntry_LedgerEntry",
                        columns: x => new { x.ReversesId, x.LedgerAccountId },
                        principalSchema: "fin",
                        principalTable: "LedgerEntry",
                        principalColumns: new[] { "Id", "LedgerAccountId" });
                    table.ForeignKey(
                        name: "FK_LedgerEntry_Payment",
                        columns: x => new { x.PaymentId, x.LedgerAccountId },
                        principalSchema: "fin",
                        principalTable: "Payment",
                        principalColumns: new[] { "Id", "LedgerAccountId" });
                    table.ForeignKey(
                        name: "FK_LedgerEntry_Refund",
                        columns: x => new { x.RefundId, x.LedgerAccountId },
                        principalSchema: "fin",
                        principalTable: "Refund",
                        principalColumns: new[] { "Id", "LedgerAccountId" });
                    table.ForeignKey(
                        name: "FK_LedgerEntry_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_LedgerEntry_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_LedgerEntry_Waiver",
                        columns: x => new { x.WaiverId, x.LedgerAccountId },
                        principalSchema: "fin",
                        principalTable: "Waiver",
                        principalColumns: new[] { "Id", "LedgerAccountId" });
                });

            migrationBuilder.InsertData(
                schema: "fin",
                table: "FeeType",
                columns: new[] { "Id", "ChargeUnit", "Code", "CreatedAt", "CreatedBy", "DueDays", "IsActive", "LapsesUnpaid", "Name", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 1, "PerApplication", "Application", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, true, false, "Application fee", null, null },
                    { 2, "PerEvent", "Admission", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, true, false, "Admission fee", null, null },
                    { 3, "PerSemester", "Semester", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, true, false, "Semester fee", null, null },
                    { 4, "PerSemester", "Examination", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, true, false, "Examination fee", null, null },
                    { 5, "PerCourse", "Retake", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, true, false, "Retake fee", null, null },
                    { 6, "PerCourse", "Improvement", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, true, false, "Improvement fee", null, null },
                    { 7, "PerCourse", "SpecialExamination", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, (short)7, true, false, "Special examination fee", null, null },
                    { 8, "PerEvent", "NonCollegiateFine", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, (short)7, true, false, "Non-collegiate fine", null, null },
                    { 9, "PerEvent", "Readmission", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, (short)15, true, false, "Readmission fee", null, null },
                    { 10, "PerEvent", "LateFine", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, (short)7, true, false, "Late fine", null, null },
                    { 11, "PerRequest", "Rescrutiny", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, (short)7, true, true, "Re-scrutiny fee", null, null },
                    { 12, "PerRequest", "Transcript", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, (short)15, true, true, "Transcript fee", null, null },
                    { 13, "PerRequest", "Certificate", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, (short)15, true, true, "Certificate fee", null, null },
                    { 14, "PerRequest", "DuplicateCertificate", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, (short)15, true, true, "Duplicate certificate fee", null, null },
                    { 15, "PerRequest", "IdCard", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, (short)15, true, true, "ID card fee", null, null },
                    { 16, "PerEvent", "OpeningBalance", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, true, false, "Opening balance", null, null }
                });

            migrationBuilder.InsertData(
                schema: "sec",
                table: "Permission",
                columns: new[] { "Id", "Code", "CreatedAt", "CreatedBy", "IsExport", "Name", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 401, "FIN.FeeRate.View", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "See the fees", null, null },
                    { 402, "FIN.FeeRate.Manage", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Set the fees", null, null },
                    { 403, "FIN.Ledger.View", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "See the ledger of a student", null, null },
                    { 404, "FIN.Due.View", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "See dues and defaulters", null, null },
                    { 405, "FIN.Due.Export", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Export dues and defaulters", null, null },
                    { 406, "FIN.BankDeposit.Record", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Record bank deposits", null, null },
                    { 407, "FIN.Payment.Reverse", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Reverse a wrong bank entry", null, null },
                    { 408, "FIN.Gateway.Reconcile", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Import settlements and end mismatches", null, null },
                    { 409, "FIN.Refund.Manage", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Record refunds", null, null },
                    { 410, "FIN.Waiver.View", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "See waivers", null, null },
                    { 411, "FIN.Waiver.Manage", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Record waivers", null, null },
                    { 412, "FIN.Report.View", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "See finance reports", null, null },
                    { 413, "FIN.Report.Export", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Export finance reports", null, null }
                });

            migrationBuilder.InsertData(
                schema: "fin",
                table: "FeeRate",
                columns: new[] { "Id", "Amount", "ApprovalRecordId", "CourseType", "CreatedAt", "CreatedBy", "DepartmentId", "EffectiveFrom", "FeeTypeId", "FromAdmissionYear", "IsCurrent", "IsProvisional", "SupersedesId", "UpdatedAt", "UpdatedBy", "VersionNo" },
                values: new object[,]
                {
                    { 11, 1200m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), 1, (short)2000, true, true, null, null, null, 1 },
                    { 21, 6000m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 1, new DateOnly(2000, 1, 1), 2, (short)2000, true, true, null, null, null, 1 },
                    { 22, 6000m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2, new DateOnly(2000, 1, 1), 2, (short)2000, true, true, null, null, null, 1 },
                    { 23, 6000m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3, new DateOnly(2000, 1, 1), 2, (short)2000, true, true, null, null, null, 1 },
                    { 24, 6000m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4, new DateOnly(2000, 1, 1), 2, (short)2000, true, true, null, null, null, 1 },
                    { 31, 2000m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 1, new DateOnly(2000, 1, 1), 3, (short)2000, true, true, null, null, null, 1 },
                    { 32, 2000m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2, new DateOnly(2000, 1, 1), 3, (short)2000, true, true, null, null, null, 1 },
                    { 33, 2000m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3, new DateOnly(2000, 1, 1), 3, (short)2000, true, true, null, null, null, 1 },
                    { 34, 2000m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4, new DateOnly(2000, 1, 1), 3, (short)2000, true, true, null, null, null, 1 },
                    { 41, 3000m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 1, new DateOnly(2000, 1, 1), 4, (short)2000, true, true, null, null, null, 1 },
                    { 42, 3000m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2, new DateOnly(2000, 1, 1), 4, (short)2000, true, true, null, null, null, 1 },
                    { 43, 3000m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3, new DateOnly(2000, 1, 1), 4, (short)2000, true, true, null, null, null, 1 },
                    { 44, 3000m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4, new DateOnly(2000, 1, 1), 4, (short)2000, true, true, null, null, null, 1 },
                    { 51, 1000m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 1, new DateOnly(2000, 1, 1), 5, (short)2000, true, true, null, null, null, 1 },
                    { 52, 1000m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2, new DateOnly(2000, 1, 1), 5, (short)2000, true, true, null, null, null, 1 },
                    { 53, 1000m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3, new DateOnly(2000, 1, 1), 5, (short)2000, true, true, null, null, null, 1 },
                    { 54, 1000m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4, new DateOnly(2000, 1, 1), 5, (short)2000, true, true, null, null, null, 1 },
                    { 61, 1000m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 1, new DateOnly(2000, 1, 1), 6, (short)2000, true, true, null, null, null, 1 },
                    { 62, 1000m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2, new DateOnly(2000, 1, 1), 6, (short)2000, true, true, null, null, null, 1 },
                    { 63, 1000m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3, new DateOnly(2000, 1, 1), 6, (short)2000, true, true, null, null, null, 1 },
                    { 64, 1000m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4, new DateOnly(2000, 1, 1), 6, (short)2000, true, true, null, null, null, 1 },
                    { 71, 1500m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 1, new DateOnly(2000, 1, 1), 7, (short)2000, true, true, null, null, null, 1 },
                    { 72, 1500m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2, new DateOnly(2000, 1, 1), 7, (short)2000, true, true, null, null, null, 1 },
                    { 73, 1500m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3, new DateOnly(2000, 1, 1), 7, (short)2000, true, true, null, null, null, 1 },
                    { 74, 1500m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4, new DateOnly(2000, 1, 1), 7, (short)2000, true, true, null, null, null, 1 },
                    { 81, 1000m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 1, new DateOnly(2000, 1, 1), 8, (short)2000, true, true, null, null, null, 1 },
                    { 82, 1000m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2, new DateOnly(2000, 1, 1), 8, (short)2000, true, true, null, null, null, 1 },
                    { 83, 1000m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3, new DateOnly(2000, 1, 1), 8, (short)2000, true, true, null, null, null, 1 },
                    { 84, 1000m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4, new DateOnly(2000, 1, 1), 8, (short)2000, true, true, null, null, null, 1 },
                    { 91, 3000m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 1, new DateOnly(2000, 1, 1), 9, (short)2000, true, true, null, null, null, 1 },
                    { 92, 3000m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2, new DateOnly(2000, 1, 1), 9, (short)2000, true, true, null, null, null, 1 },
                    { 93, 3000m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3, new DateOnly(2000, 1, 1), 9, (short)2000, true, true, null, null, null, 1 },
                    { 94, 3000m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4, new DateOnly(2000, 1, 1), 9, (short)2000, true, true, null, null, null, 1 },
                    { 101, 500m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 1, new DateOnly(2000, 1, 1), 10, (short)2000, true, true, null, null, null, 1 },
                    { 102, 500m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2, new DateOnly(2000, 1, 1), 10, (short)2000, true, true, null, null, null, 1 },
                    { 103, 500m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3, new DateOnly(2000, 1, 1), 10, (short)2000, true, true, null, null, null, 1 },
                    { 104, 500m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4, new DateOnly(2000, 1, 1), 10, (short)2000, true, true, null, null, null, 1 },
                    { 111, 800m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 1, new DateOnly(2000, 1, 1), 11, (short)2000, true, true, null, null, null, 1 },
                    { 112, 800m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2, new DateOnly(2000, 1, 1), 11, (short)2000, true, true, null, null, null, 1 },
                    { 113, 800m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3, new DateOnly(2000, 1, 1), 11, (short)2000, true, true, null, null, null, 1 },
                    { 114, 800m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4, new DateOnly(2000, 1, 1), 11, (short)2000, true, true, null, null, null, 1 },
                    { 121, 700m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 1, new DateOnly(2000, 1, 1), 12, (short)2000, true, true, null, null, null, 1 },
                    { 122, 700m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2, new DateOnly(2000, 1, 1), 12, (short)2000, true, true, null, null, null, 1 },
                    { 123, 700m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3, new DateOnly(2000, 1, 1), 12, (short)2000, true, true, null, null, null, 1 },
                    { 124, 700m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4, new DateOnly(2000, 1, 1), 12, (short)2000, true, true, null, null, null, 1 },
                    { 131, 315m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 1, new DateOnly(2000, 1, 1), 13, (short)2000, true, true, null, null, null, 1 },
                    { 132, 315m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2, new DateOnly(2000, 1, 1), 13, (short)2000, true, true, null, null, null, 1 },
                    { 133, 315m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3, new DateOnly(2000, 1, 1), 13, (short)2000, true, true, null, null, null, 1 },
                    { 134, 315m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4, new DateOnly(2000, 1, 1), 13, (short)2000, true, true, null, null, null, 1 },
                    { 141, 415m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 1, new DateOnly(2000, 1, 1), 14, (short)2000, true, true, null, null, null, 1 },
                    { 142, 415m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2, new DateOnly(2000, 1, 1), 14, (short)2000, true, true, null, null, null, 1 },
                    { 143, 415m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3, new DateOnly(2000, 1, 1), 14, (short)2000, true, true, null, null, null, 1 },
                    { 144, 415m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4, new DateOnly(2000, 1, 1), 14, (short)2000, true, true, null, null, null, 1 },
                    { 151, 200m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 1, new DateOnly(2000, 1, 1), 15, (short)2000, true, true, null, null, null, 1 },
                    { 152, 200m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2, new DateOnly(2000, 1, 1), 15, (short)2000, true, true, null, null, null, 1 },
                    { 153, 200m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3, new DateOnly(2000, 1, 1), 15, (short)2000, true, true, null, null, null, 1 },
                    { 154, 200m, null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4, new DateOnly(2000, 1, 1), 15, (short)2000, true, true, null, null, null, 1 }
                });

            migrationBuilder.InsertData(
                schema: "sec",
                table: "RolePermission",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "IsAllowed", "PermissionId", "RoleId", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 40113, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 401, 13, null, null },
                    { 40115, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 401, 15, null, null },
                    { 40215, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 402, 15, null, null },
                    { 40315, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 403, 15, null, null },
                    { 40405, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 404, 5, null, null },
                    { 40415, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 404, 15, null, null },
                    { 40505, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 405, 5, null, null },
                    { 40515, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 405, 15, null, null },
                    { 40615, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 406, 15, null, null },
                    { 40715, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 407, 15, null, null },
                    { 40815, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 408, 15, null, null },
                    { 40915, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 409, 15, null, null },
                    { 41013, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 410, 13, null, null },
                    { 41015, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 410, 15, null, null },
                    { 41115, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 411, 15, null, null },
                    { 41215, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 412, 15, null, null },
                    { 41315, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 413, 15, null, null }
                });

            migrationBuilder.CreateIndex(
                name: "UX_Registration_LateFineDueId",
                schema: "aca",
                table: "Registration",
                column: "LateFineDueId",
                unique: true,
                filter: "[LateFineDueId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_Registration_SemesterFeeDueId",
                schema: "aca",
                table: "Registration",
                column: "SemesterFeeDueId",
                unique: true,
                filter: "[SemesterFeeDueId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Registration_LateFine",
                schema: "aca",
                table: "Registration",
                sql: "[LateFineDueId] IS NULL OR [IsLate] = 1");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ImportBatch_ImportType",
                schema: "sec",
                table: "ImportBatch",
                sql: "[ImportType] IN (N'Curriculum', N'Batch', N'Section', N'Student', N'CourseResult', N'OpeningBalance', N'AdmissionTestMark', N'InCourseMark', N'GatewaySettlement')");

            migrationBuilder.CreateIndex(
                name: "UX_AttendanceStanding_FineDueId",
                schema: "aca",
                table: "AttendanceStanding",
                column: "FineDueId",
                unique: true,
                filter: "[FineDueId] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_AttendanceStanding_Fine",
                schema: "aca",
                table: "AttendanceStanding",
                sql: "[FineDueId] IS NULL OR [Standing] = N'NonCollegiate'");

            migrationBuilder.CreateIndex(
                name: "IX_Due_AcademicTermId",
                schema: "fin",
                table: "Due",
                column: "AcademicTermId");

            migrationBuilder.CreateIndex(
                name: "IX_Due_FeeTypeId",
                schema: "fin",
                table: "Due",
                column: "FeeTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_Due_ImportBatchId",
                schema: "fin",
                table: "Due",
                column: "ImportBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_Due_LedgerAccountId_Status_DueDate",
                schema: "fin",
                table: "Due",
                columns: new[] { "LedgerAccountId", "Status", "DueDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Due_Status_DueDate",
                schema: "fin",
                table: "Due",
                columns: new[] { "Status", "DueDate" });

            migrationBuilder.CreateIndex(
                name: "UX_Due_OpeningBalance",
                schema: "fin",
                table: "Due",
                column: "LedgerAccountId",
                unique: true,
                filter: "[ImportBatchId] IS NOT NULL AND [Status] <> N'Cancelled'");

            migrationBuilder.CreateIndex(
                name: "IX_DueLine_FeeRateId",
                schema: "fin",
                table: "DueLine",
                column: "FeeRateId");

            migrationBuilder.CreateIndex(
                name: "UX_DueLine_DueId_FeeRateId",
                schema: "fin",
                table: "DueLine",
                columns: new[] { "DueId", "FeeRateId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FeeRate_ApprovalRecordId",
                schema: "fin",
                table: "FeeRate",
                column: "ApprovalRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_FeeRate_DepartmentId",
                schema: "fin",
                table: "FeeRate",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_FeeRate_FeeTypeId",
                schema: "fin",
                table: "FeeRate",
                column: "FeeTypeId");

            migrationBuilder.CreateIndex(
                name: "UX_FeeRate_Current",
                schema: "fin",
                table: "FeeRate",
                columns: new[] { "FeeTypeId", "DepartmentId", "CourseType", "FromAdmissionYear", "EffectiveFrom" },
                unique: true,
                filter: "[IsCurrent] = 1");

            migrationBuilder.CreateIndex(
                name: "UX_FeeRate_SupersedesId",
                schema: "fin",
                table: "FeeRate",
                column: "SupersedesId",
                unique: true,
                filter: "[SupersedesId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_FeeType_Code",
                schema: "fin",
                table: "FeeType",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_FeeType_Name",
                schema: "fin",
                table: "FeeType",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GatewayCallback_GatewayPaymentId",
                schema: "fin",
                table: "GatewayCallback",
                column: "GatewayPaymentId");

            migrationBuilder.CreateIndex(
                name: "IX_GatewayCallback_Outcome_ReceivedAt",
                schema: "fin",
                table: "GatewayCallback",
                columns: new[] { "Outcome", "ReceivedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_GatewayCallback_ReceivedAt",
                schema: "fin",
                table: "GatewayCallback",
                column: "ReceivedAt");

            migrationBuilder.CreateIndex(
                name: "IX_GatewayPayment_LedgerAccountId",
                schema: "fin",
                table: "GatewayPayment",
                column: "LedgerAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_GatewayPayment_NextCheckAt",
                schema: "fin",
                table: "GatewayPayment",
                column: "NextCheckAt",
                filter: "[NextCheckAt] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_GatewayPayment_ResolvedBy",
                schema: "fin",
                table: "GatewayPayment",
                column: "ResolvedBy");

            migrationBuilder.CreateIndex(
                name: "IX_GatewayPayment_Status_CreatedAt",
                schema: "fin",
                table: "GatewayPayment",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "UX_GatewayPayment_Gateway_TransactionId",
                schema: "fin",
                table: "GatewayPayment",
                columns: new[] { "Gateway", "TransactionId" },
                unique: true,
                filter: "[TransactionId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_GatewayPayment_OrderNo",
                schema: "fin",
                table: "GatewayPayment",
                column: "OrderNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GatewayPaymentDue_DueId_LedgerAccountId",
                schema: "fin",
                table: "GatewayPaymentDue",
                columns: new[] { "DueId", "LedgerAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_GatewayPaymentDue_GatewayPaymentId_LedgerAccountId",
                schema: "fin",
                table: "GatewayPaymentDue",
                columns: new[] { "GatewayPaymentId", "LedgerAccountId" });

            migrationBuilder.CreateIndex(
                name: "UX_GatewayPaymentDue_GatewayPaymentId_DueId",
                schema: "fin",
                table: "GatewayPaymentDue",
                columns: new[] { "GatewayPaymentId", "DueId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GatewaySettlementLine_ImportBatchId",
                schema: "fin",
                table: "GatewaySettlementLine",
                column: "ImportBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_GatewaySettlementLine_SettledOn",
                schema: "fin",
                table: "GatewaySettlementLine",
                column: "SettledOn");

            migrationBuilder.CreateIndex(
                name: "UX_GatewaySettlementLine_Gateway_TransactionId_LineReference",
                schema: "fin",
                table: "GatewaySettlementLine",
                columns: new[] { "Gateway", "TransactionId", "LineReference" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_LedgerAccount_StudentId",
                schema: "fin",
                table: "LedgerAccount",
                column: "StudentId",
                unique: true,
                filter: "[StudentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_LedgerEntry_EntryDate",
                schema: "fin",
                table: "LedgerEntry",
                column: "EntryDate");

            migrationBuilder.CreateIndex(
                name: "IX_LedgerEntry_LedgerAccountId_Id",
                schema: "fin",
                table: "LedgerEntry",
                columns: new[] { "LedgerAccountId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_LedgerEntry_ReversesId_LedgerAccountId",
                schema: "fin",
                table: "LedgerEntry",
                columns: new[] { "ReversesId", "LedgerAccountId" });

            migrationBuilder.CreateIndex(
                name: "UX_LedgerEntry_DueId_EntryType",
                schema: "fin",
                table: "LedgerEntry",
                columns: new[] { "DueId", "EntryType" },
                unique: true,
                filter: "[DueId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_LedgerEntry_PaymentId_EntryType",
                schema: "fin",
                table: "LedgerEntry",
                columns: new[] { "PaymentId", "EntryType" },
                unique: true,
                filter: "[PaymentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_LedgerEntry_RefundId_EntryType",
                schema: "fin",
                table: "LedgerEntry",
                columns: new[] { "RefundId", "EntryType" },
                unique: true,
                filter: "[RefundId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_LedgerEntry_ReversesId",
                schema: "fin",
                table: "LedgerEntry",
                column: "ReversesId",
                unique: true,
                filter: "[ReversesId] IS NOT NULL AND [EntryType] <> N'Refund'");

            migrationBuilder.CreateIndex(
                name: "UX_LedgerEntry_WaiverId_EntryType",
                schema: "fin",
                table: "LedgerEntry",
                columns: new[] { "WaiverId", "EntryType" },
                unique: true,
                filter: "[WaiverId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Payment_GatewayPaymentId_LedgerAccountId",
                schema: "fin",
                table: "Payment",
                columns: new[] { "GatewayPaymentId", "LedgerAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_Payment_LedgerAccountId",
                schema: "fin",
                table: "Payment",
                column: "LedgerAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_Payment_PaidOn_Channel",
                schema: "fin",
                table: "Payment",
                columns: new[] { "PaidOn", "Channel" });

            migrationBuilder.CreateIndex(
                name: "UX_Payment_BankSlipNumber",
                schema: "fin",
                table: "Payment",
                column: "BankSlipNumber",
                unique: true,
                filter: "[BankSlipNumber] IS NOT NULL AND [ReversedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_Payment_GatewayPaymentId",
                schema: "fin",
                table: "Payment",
                column: "GatewayPaymentId",
                unique: true,
                filter: "[GatewayPaymentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PaymentAllocation_DueId_LedgerAccountId",
                schema: "fin",
                table: "PaymentAllocation",
                columns: new[] { "DueId", "LedgerAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_PaymentAllocation_PaymentId_LedgerAccountId",
                schema: "fin",
                table: "PaymentAllocation",
                columns: new[] { "PaymentId", "LedgerAccountId" });

            migrationBuilder.CreateIndex(
                name: "UX_PaymentAllocation_PaymentId_DueId",
                schema: "fin",
                table: "PaymentAllocation",
                columns: new[] { "PaymentId", "DueId" },
                unique: true,
                filter: "[ReleasedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_Receipt_PaymentId",
                schema: "fin",
                table: "Receipt",
                column: "PaymentId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Receipt_ReceiptNo",
                schema: "fin",
                table: "Receipt",
                column: "ReceiptNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_ReceiptLine_ReceiptId_LineNo",
                schema: "fin",
                table: "ReceiptLine",
                columns: new[] { "ReceiptId", "LineNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Refund_ApprovalRecordId",
                schema: "fin",
                table: "Refund",
                column: "ApprovalRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_Refund_LedgerAccountId",
                schema: "fin",
                table: "Refund",
                column: "LedgerAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_Refund_PaymentId_LedgerAccountId",
                schema: "fin",
                table: "Refund",
                columns: new[] { "PaymentId", "LedgerAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_Refund_Status",
                schema: "fin",
                table: "Refund",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Waiver_AcademicTermId",
                schema: "fin",
                table: "Waiver",
                column: "AcademicTermId");

            migrationBuilder.CreateIndex(
                name: "IX_Waiver_ApprovalRecordId",
                schema: "fin",
                table: "Waiver",
                column: "ApprovalRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_Waiver_DueId_LedgerAccountId",
                schema: "fin",
                table: "Waiver",
                columns: new[] { "DueId", "LedgerAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_Waiver_RevocationApprovalRecordId",
                schema: "fin",
                table: "Waiver",
                column: "RevocationApprovalRecordId");

            migrationBuilder.CreateIndex(
                name: "UX_Waiver_DueId",
                schema: "fin",
                table: "Waiver",
                column: "DueId",
                unique: true,
                filter: "[DueId] IS NOT NULL AND [RevokedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_Waiver_LedgerAccountId_AcademicTermId",
                schema: "fin",
                table: "Waiver",
                columns: new[] { "LedgerAccountId", "AcademicTermId" },
                unique: true,
                filter: "[RevokedAt] IS NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_AttendanceStanding_Due_FineDueId",
                schema: "aca",
                table: "AttendanceStanding",
                column: "FineDueId",
                principalSchema: "fin",
                principalTable: "Due",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Registration_Due_LateFineDueId",
                schema: "aca",
                table: "Registration",
                column: "LateFineDueId",
                principalSchema: "fin",
                principalTable: "Due",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Registration_Due_SemesterFeeDueId",
                schema: "aca",
                table: "Registration",
                column: "SemesterFeeDueId",
                principalSchema: "fin",
                principalTable: "Due",
                principalColumn: "Id");

            // The ledger and the messages of the gateway are append-only (FR-FIN-09, SR-19). EF Core cannot generate triggers;
            // the FIN1 design asks for them. EXEC keeps each CREATE TRIGGER in its own batch, also in a generated script.
            foreach (var table in new[] { "LedgerEntry", "GatewayCallback" })
            {
                migrationBuilder.Sql($"""
                    EXEC(N'CREATE TRIGGER [fin].[TR_{table}_AppendOnly] ON [fin].[{table}]
                    AFTER UPDATE, DELETE
                    AS
                    BEGIN
                        SET NOCOUNT ON;
                        THROW 51000, ''Append-only: rows of fin.{table} cannot be changed or deleted.'', 1;
                    END');
                    """);
            }

            // One account for every student who exists (FIN1, fin.LedgerAccount). Later ones are made with the student.
            migrationBuilder.Sql("""
                INSERT INTO [fin].[LedgerAccount] ([StudentId], [CreatedAt])
                SELECT s.[StudentId], SYSDATETIMEOFFSET() AT TIME ZONE 'Bangladesh Standard Time'
                FROM [stu].[Student] AS s
                WHERE NOT EXISTS (SELECT 1 FROM [fin].[LedgerAccount] AS a WHERE a.[StudentId] = s.[StudentId]);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AttendanceStanding_Due_FineDueId",
                schema: "aca",
                table: "AttendanceStanding");

            migrationBuilder.DropForeignKey(
                name: "FK_Registration_Due_LateFineDueId",
                schema: "aca",
                table: "Registration");

            migrationBuilder.DropForeignKey(
                name: "FK_Registration_Due_SemesterFeeDueId",
                schema: "aca",
                table: "Registration");

            migrationBuilder.DropTable(
                name: "DueLine",
                schema: "fin");

            migrationBuilder.DropTable(
                name: "GatewayCallback",
                schema: "fin");

            migrationBuilder.DropTable(
                name: "GatewayPaymentDue",
                schema: "fin");

            migrationBuilder.DropTable(
                name: "GatewaySettlementLine",
                schema: "fin");

            migrationBuilder.DropTable(
                name: "LedgerEntry",
                schema: "fin");

            migrationBuilder.DropTable(
                name: "PaymentAllocation",
                schema: "fin");

            migrationBuilder.DropTable(
                name: "ReceiptLine",
                schema: "fin");

            migrationBuilder.DropTable(
                name: "FeeRate",
                schema: "fin");

            migrationBuilder.DropTable(
                name: "Refund",
                schema: "fin");

            migrationBuilder.DropTable(
                name: "Waiver",
                schema: "fin");

            migrationBuilder.DropTable(
                name: "Receipt",
                schema: "fin");

            migrationBuilder.DropTable(
                name: "Due",
                schema: "fin");

            migrationBuilder.DropTable(
                name: "Payment",
                schema: "fin");

            migrationBuilder.DropTable(
                name: "FeeType",
                schema: "fin");

            migrationBuilder.DropTable(
                name: "GatewayPayment",
                schema: "fin");

            migrationBuilder.DropTable(
                name: "LedgerAccount",
                schema: "fin");

            migrationBuilder.DropIndex(
                name: "UX_Registration_LateFineDueId",
                schema: "aca",
                table: "Registration");

            migrationBuilder.DropIndex(
                name: "UX_Registration_SemesterFeeDueId",
                schema: "aca",
                table: "Registration");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Registration_LateFine",
                schema: "aca",
                table: "Registration");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ImportBatch_ImportType",
                schema: "sec",
                table: "ImportBatch");

            migrationBuilder.DropIndex(
                name: "UX_AttendanceStanding_FineDueId",
                schema: "aca",
                table: "AttendanceStanding");

            migrationBuilder.DropCheckConstraint(
                name: "CK_AttendanceStanding_Fine",
                schema: "aca",
                table: "AttendanceStanding");

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 40113);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 40115);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 40215);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 40315);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 40405);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 40415);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 40505);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 40515);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 40615);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 40715);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 40815);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 40915);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 41013);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 41015);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 41115);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 41215);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 41315);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 401);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 402);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 403);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 404);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 405);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 406);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 407);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 408);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 409);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 410);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 411);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 412);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 413);

            migrationBuilder.DropColumn(
                name: "LateFineDueId",
                schema: "aca",
                table: "Registration");

            migrationBuilder.DropColumn(
                name: "SemesterFeeDueId",
                schema: "aca",
                table: "Registration");

            migrationBuilder.DropColumn(
                name: "FineDueId",
                schema: "aca",
                table: "AttendanceStanding");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ImportBatch_ImportType",
                schema: "sec",
                table: "ImportBatch",
                sql: "[ImportType] IN (N'Curriculum', N'Batch', N'Section', N'Student', N'CourseResult', N'OpeningBalance', N'AdmissionTestMark', N'InCourseMark')");
        }
    }
}
