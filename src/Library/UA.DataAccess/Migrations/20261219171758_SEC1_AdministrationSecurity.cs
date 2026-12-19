using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace UA.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class SEC1_AdministrationSecurity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "sec");

            migrationBuilder.EnsureSchema(
                name: "aca");

            migrationBuilder.CreateTable(
                name: "UserAccount",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    PasswordChangedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailVerifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    MobileNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    MobileVerifiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ExpiresOn = table.Column<DateOnly>(type: "date", nullable: true),
                    FailedSignInCount = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    LockedUntil = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    LastSignInAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    SecurityStamp = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserAccount", x => x.Id);
                    table.CheckConstraint("CK_UserAccount_Contact", "([EmailVerifiedAt] IS NULL OR [Email] IS NOT NULL) AND ([MobileVerifiedAt] IS NULL OR [MobileNumber] IS NOT NULL)");
                    table.CheckConstraint("CK_UserAccount_FailedSignInCount", "[FailedSignInCount] >= 0");
                    table.CheckConstraint("CK_UserAccount_Status", "[Status] IN (N'PendingVerification', N'Active', N'Deactivated')");
                    table.ForeignKey(
                        name: "FK_UserAccount_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_UserAccount_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ApprovalType",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "100000, 1"),
                    Code = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApprovalType", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ApprovalType_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ApprovalType_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ApprovingBody",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "100000, 1"),
                    Code = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsDepartmental = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApprovingBody", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ApprovingBody_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ApprovingBody_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "BackupRun",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Kind = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    FinishedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: true),
                    IsEncrypted = table.Column<bool>(type: "bit", nullable: false),
                    OffsiteCopiedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    KeepAs = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    RemovedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    ErrorMessage = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BackupRun", x => x.Id);
                    table.CheckConstraint("CK_BackupRun_Failed", "[Status] <> N'Failed' OR [ErrorMessage] IS NOT NULL");
                    table.CheckConstraint("CK_BackupRun_KeepAs", "([Kind] = N'Full' AND [KeepAs] IS NOT NULL AND [KeepAs] IN (N'Daily', N'Monthly')) OR ([Kind] = N'Log' AND [KeepAs] IS NULL)");
                    table.CheckConstraint("CK_BackupRun_Kind", "[Kind] IN (N'Full', N'Log')");
                    table.CheckConstraint("CK_BackupRun_Status", "[Status] IN (N'Running', N'Succeeded', N'Failed')");
                    table.ForeignKey(
                        name: "FK_BackupRun_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_BackupRun_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Department",
                schema: "aca",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "100000, 1"),
                    Code = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    IdCode = table.Column<string>(type: "nvarchar(2)", maxLength: 2, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Department", x => x.Id);
                    table.CheckConstraint("CK_Department_IdCode", "[IdCode] LIKE '[0-9][0-9]'");
                    table.ForeignKey(
                        name: "FK_Department_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Department_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "DocumentCategory",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "100000, 1"),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    MaxSizeKb = table.Column<int>(type: "int", nullable: false),
                    IsPersonalData = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentCategory", x => x.Id);
                    table.CheckConstraint("CK_DocumentCategory_MaxSizeKb", "[MaxSizeKb] > 0");
                    table.ForeignKey(
                        name: "FK_DocumentCategory_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_DocumentCategory_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Notice",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WithdrawnAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notice", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Notice_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Notice_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "NotificationEvent",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "100000, 1"),
                    Code = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationEvent", x => x.Id);
                    table.CheckConstraint("CK_NotificationEvent_Code", "LEFT([Code], 4) IN (N'ADM.', N'STU.', N'ACA.', N'EXM.', N'FIN.', N'FAC.', N'SEC.', N'WEB.')");
                    table.ForeignKey(
                        name: "FK_NotificationEvent_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_NotificationEvent_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Permission",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "100000, 1"),
                    Code = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    IsExport = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Permission", x => x.Id);
                    table.CheckConstraint("CK_Permission_Code", "LEFT([Code], 4) IN (N'ADM.', N'STU.', N'ACA.', N'EXM.', N'FIN.', N'FAC.', N'SEC.', N'WEB.')");
                    table.ForeignKey(
                        name: "FK_Permission_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Permission_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Role",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "100000, 1"),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ScopeType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    GrantedThrough = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    CanBeActing = table.Column<bool>(type: "bit", nullable: false),
                    RequiresMfa = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Role", x => x.Id);
                    table.CheckConstraint("CK_Role_GrantedThrough", "[GrantedThrough] IN (N'Account', N'Administrator', N'Assignment')");
                    table.CheckConstraint("CK_Role_ScopeType", "[ScopeType] IN (N'OwnData', N'Assignment', N'Department', N'Office', N'Admission', N'University', N'Technical')");
                    table.ForeignKey(
                        name: "FK_Role_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Role_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "SecurityIncident",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    Severity = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Cause = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ActionTaken = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    UserAccountId = table.Column<int>(type: "int", nullable: true),
                    SourceAddress = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    AlertedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    ResolvedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SecurityIncident", x => x.Id);
                    table.CheckConstraint("CK_SecurityIncident_Resolved", "[ResolvedAt] IS NULL OR [ActionTaken] IS NOT NULL");
                    table.CheckConstraint("CK_SecurityIncident_Severity", "[Severity] IN (N'Low', N'Medium', N'High', N'Critical')");
                    table.ForeignKey(
                        name: "FK_SecurityIncident_UserAccount",
                        column: x => x.UserAccountId,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SecurityIncident_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_SecurityIncident_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "VerificationToken",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserAccountId = table.Column<int>(type: "int", nullable: false),
                    Purpose = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Destination = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    AttemptCount = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    UsedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VerificationToken", x => x.Id);
                    table.CheckConstraint("CK_VerificationToken_AttemptCount", "[AttemptCount] BETWEEN 0 AND 5");
                    table.CheckConstraint("CK_VerificationToken_Issued", "([TokenHash] IS NULL AND [ExpiresAt] IS NULL) OR ([TokenHash] IS NOT NULL AND [ExpiresAt] IS NOT NULL)");
                    table.CheckConstraint("CK_VerificationToken_Purpose", "[Purpose] IN (N'PasswordReset', N'EmailVerification', N'MobileVerification', N'SignIn')");
                    table.ForeignKey(
                        name: "FK_VerificationToken_UserAccount",
                        column: x => x.UserAccountId,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_VerificationToken_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_VerificationToken_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "RestoreRun",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BackupRunId = table.Column<int>(type: "int", nullable: false),
                    Purpose = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    FinishedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    RestoredTo = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RestoreRun", x => x.Id);
                    table.CheckConstraint("CK_RestoreRun_Purpose", "[Purpose] IN (N'Test', N'Recovery')");
                    table.CheckConstraint("CK_RestoreRun_RestoredTo", "[Status] <> N'Succeeded' OR [RestoredTo] IS NOT NULL");
                    table.CheckConstraint("CK_RestoreRun_Status", "[Status] IN (N'Running', N'Succeeded', N'Failed')");
                    table.ForeignKey(
                        name: "FK_RestoreRun_BackupRun",
                        column: x => x.BackupRunId,
                        principalSchema: "sec",
                        principalTable: "BackupRun",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RestoreRun_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RestoreRun_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "DocumentCategoryFileType",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "100000, 1"),
                    DocumentCategoryId = table.Column<int>(type: "int", nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    IsAllowed = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentCategoryFileType", x => x.Id);
                    table.UniqueConstraint("UX_DocumentCategoryFileType_DocumentCategoryId_ContentType", x => new { x.DocumentCategoryId, x.ContentType });
                    table.ForeignKey(
                        name: "FK_DocumentCategoryFileType_DocumentCategory",
                        column: x => x.DocumentCategoryId,
                        principalSchema: "sec",
                        principalTable: "DocumentCategory",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_DocumentCategoryFileType_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_DocumentCategoryFileType_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "NoticeVersion",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NoticeId = table.Column<int>(type: "int", nullable: false),
                    VersionNo = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Body = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: true),
                    IsPublic = table.Column<bool>(type: "bit", nullable: false),
                    ExpiresOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    DecidedBy = table.Column<int>(type: "int", nullable: true),
                    DecidedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    DecisionNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    PublishedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NoticeVersion", x => x.Id);
                    table.CheckConstraint("CK_NoticeVersion_Decided", "([DecidedBy] IS NULL AND [DecidedAt] IS NULL) OR ([DecidedBy] IS NOT NULL AND [DecidedAt] IS NOT NULL)");
                    table.CheckConstraint("CK_NoticeVersion_NotOwnApproval", "[DecidedBy] IS NULL OR [DecidedBy] <> [CreatedBy]");
                    table.CheckConstraint("CK_NoticeVersion_PublicApproved", "[IsPublic] = 0 OR [Status] NOT IN (N'Published', N'Replaced') OR [DecidedBy] IS NOT NULL");
                    table.CheckConstraint("CK_NoticeVersion_Published", "[Status] NOT IN (N'Published', N'Replaced') OR [PublishedAt] IS NOT NULL");
                    table.CheckConstraint("CK_NoticeVersion_Rejected", "[Status] <> N'Rejected' OR ([DecidedBy] IS NOT NULL AND [DecisionNote] IS NOT NULL)");
                    table.CheckConstraint("CK_NoticeVersion_Status", "[Status] IN (N'Draft', N'PendingApproval', N'Published', N'Rejected', N'Replaced')");
                    table.ForeignKey(
                        name: "FK_NoticeVersion_Department",
                        column: x => x.DepartmentId,
                        principalSchema: "aca",
                        principalTable: "Department",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_NoticeVersion_Notice",
                        column: x => x.NoticeId,
                        principalSchema: "sec",
                        principalTable: "Notice",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_NoticeVersion_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_NoticeVersion_UserAccount_DecidedBy",
                        column: x => x.DecidedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_NoticeVersion_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Notification",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecipientId = table.Column<int>(type: "int", nullable: false),
                    NotificationEventId = table.Column<int>(type: "int", nullable: false),
                    EventKey = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Body = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    LinkPath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ReadAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notification", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Notification_NotificationEvent",
                        column: x => x.NotificationEventId,
                        principalSchema: "sec",
                        principalTable: "NotificationEvent",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Notification_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Notification_UserAccount_RecipientId",
                        column: x => x.RecipientId,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Notification_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "NotificationTemplate",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "100000, 1"),
                    NotificationEventId = table.Column<int>(type: "int", nullable: false),
                    Channel = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Body = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    IsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationTemplate", x => x.Id);
                    table.CheckConstraint("CK_NotificationTemplate_Channel", "[Channel] IN (N'InApp', N'Email', N'Sms')");
                    table.CheckConstraint("CK_NotificationTemplate_InAppEnabled", "[Channel] <> N'InApp' OR [IsEnabled] = 1");
                    table.CheckConstraint("CK_NotificationTemplate_Subject", "[Channel] = N'Sms' OR [Subject] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_NotificationTemplate_NotificationEvent",
                        column: x => x.NotificationEventId,
                        principalSchema: "sec",
                        principalTable: "NotificationEvent",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_NotificationTemplate_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_NotificationTemplate_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ConfigurationParameter",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "100000, 1"),
                    Code = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DataType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    MinValue = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    MaxValue = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    OwnerRoleId = table.Column<int>(type: "int", nullable: false),
                    AuthorityBodyId = table.Column<int>(type: "int", nullable: true),
                    AppliesFrom = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    IsPerDepartment = table.Column<bool>(type: "bit", nullable: false),
                    RequirementId = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConfigurationParameter", x => x.Id);
                    table.CheckConstraint("CK_ConfigurationParameter_AppliesFrom", "[AppliesFrom] IN (N'NextSemester', N'NextBatch', N'Immediately')");
                    table.CheckConstraint("CK_ConfigurationParameter_Code", "LEFT([Code], 4) IN (N'ADM.', N'STU.', N'ACA.', N'EXM.', N'FIN.', N'FAC.', N'SEC.', N'WEB.')");
                    table.CheckConstraint("CK_ConfigurationParameter_DataType", "[DataType] IN (N'Integer', N'Decimal', N'Text')");
                    table.CheckConstraint("CK_ConfigurationParameter_Range", "[MinValue] IS NULL OR [MaxValue] IS NULL OR [MinValue] <= [MaxValue]");
                    table.ForeignKey(
                        name: "FK_ConfigurationParameter_ApprovingBody_AuthorityBodyId",
                        column: x => x.AuthorityBodyId,
                        principalSchema: "sec",
                        principalTable: "ApprovingBody",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ConfigurationParameter_Role_OwnerRoleId",
                        column: x => x.OwnerRoleId,
                        principalSchema: "sec",
                        principalTable: "Role",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ConfigurationParameter_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ConfigurationParameter_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "RolePermission",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "100000, 1"),
                    RoleId = table.Column<int>(type: "int", nullable: false),
                    PermissionId = table.Column<int>(type: "int", nullable: false),
                    IsAllowed = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RolePermission", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RolePermission_Permission",
                        column: x => x.PermissionId,
                        principalSchema: "sec",
                        principalTable: "Permission",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RolePermission_Role",
                        column: x => x.RoleId,
                        principalSchema: "sec",
                        principalTable: "Role",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RolePermission_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RolePermission_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "UserRole",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserAccountId = table.Column<int>(type: "int", nullable: false),
                    RoleId = table.Column<int>(type: "int", nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: true),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: true),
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
                    table.PrimaryKey("PK_UserRole", x => x.Id);
                    table.CheckConstraint("CK_UserRole_EndDate", "[EndDate] IS NULL OR [EndDate] >= [StartDate]");
                    table.CheckConstraint("CK_UserRole_Revoked", "([RevokedAt] IS NULL AND [RevocationReason] IS NULL) OR ([RevokedAt] IS NOT NULL AND [RevocationReason] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_UserRole_Department",
                        column: x => x.DepartmentId,
                        principalSchema: "aca",
                        principalTable: "Department",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_UserRole_Role",
                        column: x => x.RoleId,
                        principalSchema: "sec",
                        principalTable: "Role",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_UserRole_UserAccount",
                        column: x => x.UserAccountId,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_UserRole_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_UserRole_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "UploadedDocument",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    DocumentCategoryId = table.Column<int>(type: "int", nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    StorageKey = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    Sha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    PurgedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UploadedDocument", x => x.Id);
                    table.CheckConstraint("CK_UploadedDocument_SizeBytes", "[SizeBytes] > 0");
                    table.ForeignKey(
                        name: "FK_UploadedDocument_DocumentCategoryFileType",
                        columns: x => new { x.DocumentCategoryId, x.ContentType },
                        principalSchema: "sec",
                        principalTable: "DocumentCategoryFileType",
                        principalColumns: new[] { "DocumentCategoryId", "ContentType" });
                    table.ForeignKey(
                        name: "FK_UploadedDocument_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_UploadedDocument_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "NotificationDelivery",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    NotificationId = table.Column<int>(type: "int", nullable: false),
                    Channel = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Destination = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Body = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    VerificationTokenId = table.Column<int>(type: "int", nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    AttemptCount = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    NextAttemptAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    SentAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    ProviderMessageId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    LastError = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificationDelivery", x => x.Id);
                    table.CheckConstraint("CK_NotificationDelivery_AttemptCount", "[AttemptCount] BETWEEN 0 AND 4");
                    table.CheckConstraint("CK_NotificationDelivery_Channel", "[Channel] IN (N'Email', N'Sms')");
                    table.CheckConstraint("CK_NotificationDelivery_Sent", "[Status] <> N'Sent' OR [SentAt] IS NOT NULL");
                    table.CheckConstraint("CK_NotificationDelivery_Status", "[Status] IN (N'Queued', N'Sending', N'Sent', N'Failed')");
                    table.ForeignKey(
                        name: "FK_NotificationDelivery_Notification",
                        column: x => x.NotificationId,
                        principalSchema: "sec",
                        principalTable: "Notification",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_NotificationDelivery_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_NotificationDelivery_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_NotificationDelivery_VerificationToken",
                        column: x => x.VerificationTokenId,
                        principalSchema: "sec",
                        principalTable: "VerificationToken",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ApprovalRecord",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ReferenceNo = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    ApprovalTypeId = table.Column<int>(type: "int", nullable: false),
                    ApprovingBodyId = table.Column<int>(type: "int", nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: true),
                    ApproverName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    DecisionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ScannedDocumentId = table.Column<int>(type: "int", nullable: true),
                    SupersedesId = table.Column<int>(type: "int", nullable: true),
                    CorrectionReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsCurrent = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApprovalRecord", x => x.Id);
                    table.CheckConstraint("CK_ApprovalRecord_Correction", "([SupersedesId] IS NULL AND [CorrectionReason] IS NULL) OR ([SupersedesId] IS NOT NULL AND [CorrectionReason] IS NOT NULL)");
                    table.CheckConstraint("CK_ApprovalRecord_ReferenceNo", "[ReferenceNo] LIKE '%_-%_-[0-9][0-9][0-9][0-9]-[0-9][0-9][0-9][0-9]'");
                    table.ForeignKey(
                        name: "FK_ApprovalRecord_ApprovalRecord_SupersedesId",
                        column: x => x.SupersedesId,
                        principalSchema: "sec",
                        principalTable: "ApprovalRecord",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ApprovalRecord_ApprovalType",
                        column: x => x.ApprovalTypeId,
                        principalSchema: "sec",
                        principalTable: "ApprovalType",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ApprovalRecord_ApprovingBody",
                        column: x => x.ApprovingBodyId,
                        principalSchema: "sec",
                        principalTable: "ApprovingBody",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ApprovalRecord_Department",
                        column: x => x.DepartmentId,
                        principalSchema: "aca",
                        principalTable: "Department",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ApprovalRecord_UploadedDocument_ScannedDocumentId",
                        column: x => x.ScannedDocumentId,
                        principalSchema: "sec",
                        principalTable: "UploadedDocument",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ApprovalRecord_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ApprovalRecord_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ImportBatch",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ImportType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    SourceDocumentId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    TotalRows = table.Column<int>(type: "int", nullable: true),
                    ImportedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportBatch", x => x.Id);
                    table.CheckConstraint("CK_ImportBatch_Imported", "[Status] <> N'Imported' OR [ImportedAt] IS NOT NULL");
                    table.CheckConstraint("CK_ImportBatch_ImportType", "[ImportType] IN (N'Curriculum', N'Batch', N'Section', N'Student', N'CourseResult', N'OpeningBalance', N'AdmissionTestMark', N'InCourseMark')");
                    table.CheckConstraint("CK_ImportBatch_Status", "[Status] IN (N'Uploaded', N'Validated', N'Rejected', N'Imported', N'Failed')");
                    table.CheckConstraint("CK_ImportBatch_TotalRows", "[TotalRows] >= 0");
                    table.ForeignKey(
                        name: "FK_ImportBatch_UploadedDocument_SourceDocumentId",
                        column: x => x.SourceDocumentId,
                        principalSchema: "sec",
                        principalTable: "UploadedDocument",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ImportBatch_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ImportBatch_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ActingAppointment",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserAccountId = table.Column<int>(type: "int", nullable: false),
                    RoleId = table.Column<int>(type: "int", nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: true),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ApprovalRecordId = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_ActingAppointment", x => x.Id);
                    table.CheckConstraint("CK_ActingAppointment_EndDate", "[EndDate] >= [StartDate]");
                    table.CheckConstraint("CK_ActingAppointment_Revoked", "([RevokedAt] IS NULL AND [RevocationReason] IS NULL) OR ([RevokedAt] IS NOT NULL AND [RevocationReason] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_ActingAppointment_ApprovalRecord",
                        column: x => x.ApprovalRecordId,
                        principalSchema: "sec",
                        principalTable: "ApprovalRecord",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ActingAppointment_Department",
                        column: x => x.DepartmentId,
                        principalSchema: "aca",
                        principalTable: "Department",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ActingAppointment_Role",
                        column: x => x.RoleId,
                        principalSchema: "sec",
                        principalTable: "Role",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ActingAppointment_UserAccount",
                        column: x => x.UserAccountId,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ActingAppointment_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ActingAppointment_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ConfigurationParameterValue",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "100000, 1"),
                    ConfigurationParameterId = table.Column<int>(type: "int", nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: true),
                    VersionNo = table.Column<int>(type: "int", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    SupersedesId = table.Column<int>(type: "int", nullable: true),
                    IsCurrent = table.Column<bool>(type: "bit", nullable: false),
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
                    table.PrimaryKey("PK_ConfigurationParameterValue", x => x.Id);
                    table.CheckConstraint("CK_ConfigurationParameterValue_VersionNo", "[VersionNo] >= 1");
                    table.ForeignKey(
                        name: "FK_ConfigurationParameterValue_ApprovalRecord",
                        column: x => x.ApprovalRecordId,
                        principalSchema: "sec",
                        principalTable: "ApprovalRecord",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ConfigurationParameterValue_ConfigurationParameter",
                        column: x => x.ConfigurationParameterId,
                        principalSchema: "sec",
                        principalTable: "ConfigurationParameter",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ConfigurationParameterValue_ConfigurationParameterValue_SupersedesId",
                        column: x => x.SupersedesId,
                        principalSchema: "sec",
                        principalTable: "ConfigurationParameterValue",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ConfigurationParameterValue_Department",
                        column: x => x.DepartmentId,
                        principalSchema: "aca",
                        principalTable: "Department",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ConfigurationParameterValue_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ConfigurationParameterValue_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ImportError",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ImportBatchId = table.Column<int>(type: "int", nullable: false),
                    RowNo = table.Column<int>(type: "int", nullable: false),
                    ColumnName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    RejectedValue = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Message = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ImportError", x => x.Id);
                    table.CheckConstraint("CK_ImportError_RowNo", "[RowNo] >= 1");
                    table.ForeignKey(
                        name: "FK_ImportError_ImportBatch",
                        column: x => x.ImportBatchId,
                        principalSchema: "sec",
                        principalTable: "ImportBatch",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AuditEntry",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    UserAccountId = table.Column<int>(type: "int", nullable: true),
                    ActingAppointmentId = table.Column<int>(type: "int", nullable: true),
                    ModuleCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Action = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    EntityName = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    EntityKey = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Summary = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SourceAddress = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditEntry", x => x.Id);
                    table.CheckConstraint("CK_AuditEntry_Action", "[Action] IN (N'Created', N'Updated', N'Viewed', N'Exported')");
                    table.CheckConstraint("CK_AuditEntry_ModuleCode", "[ModuleCode] IN (N'ADM', N'STU', N'ACA', N'EXM', N'FIN', N'FAC', N'SEC', N'WEB')");
                    table.ForeignKey(
                        name: "FK_AuditEntry_ActingAppointment",
                        column: x => x.ActingAppointmentId,
                        principalSchema: "sec",
                        principalTable: "ActingAppointment",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AuditEntry_UserAccount",
                        column: x => x.UserAccountId,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "BackgroundJob",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    JobType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ActingAppointmentId = table.Column<int>(type: "int", nullable: true),
                    Parameters = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DeduplicationKey = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ProgressPercent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: false, defaultValue: 0m),
                    StartedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    FinishedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    HeartbeatAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    AttemptCount = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    ErrorMessage = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ImportBatchId = table.Column<int>(type: "int", nullable: true),
                    ResultDocumentId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BackgroundJob", x => x.Id);
                    table.CheckConstraint("CK_BackgroundJob_Failed", "[Status] <> N'Failed' OR [ErrorMessage] IS NOT NULL");
                    table.CheckConstraint("CK_BackgroundJob_ProgressPercent", "[ProgressPercent] BETWEEN 0 AND 100");
                    table.CheckConstraint("CK_BackgroundJob_Status", "[Status] IN (N'Queued', N'Running', N'Completed', N'Failed')");
                    table.ForeignKey(
                        name: "FK_BackgroundJob_ActingAppointment",
                        column: x => x.ActingAppointmentId,
                        principalSchema: "sec",
                        principalTable: "ActingAppointment",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_BackgroundJob_ImportBatch",
                        column: x => x.ImportBatchId,
                        principalSchema: "sec",
                        principalTable: "ImportBatch",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_BackgroundJob_UploadedDocument_ResultDocumentId",
                        column: x => x.ResultDocumentId,
                        principalSchema: "sec",
                        principalTable: "UploadedDocument",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_BackgroundJob_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_BackgroundJob_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AuditEntryChange",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AuditEntryId = table.Column<int>(type: "int", nullable: false),
                    FieldName = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    OldValue = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NewValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditEntryChange", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AuditEntryChange_AuditEntry",
                        column: x => x.AuditEntryId,
                        principalSchema: "sec",
                        principalTable: "AuditEntry",
                        principalColumn: "Id");
                });

            migrationBuilder.InsertData(
                schema: "sec",
                table: "ApprovalType",
                columns: new[] { "Id", "Code", "CreatedAt", "CreatedBy", "IsActive", "Name", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 1, "ACT", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Acting appointment", null, null },
                    { 2, "PAR", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Parameter change", null, null },
                    { 3, "CUR", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Curriculum version", null, null },
                    { 4, "EQV", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Course equivalence", null, null },
                    { 5, "ADEQ", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Admission equivalence", null, null },
                    { 6, "SECT", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Section change", null, null },
                    { 7, "EXA", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Excused absence", null, null },
                    { 8, "MKUP", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Make-up test", null, null },
                    { 9, "STAT", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Student status change", null, null },
                    { 10, "RECO", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Student record change", null, null },
                    { 11, "READ", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Readmission", null, null },
                    { 12, "COMM", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Examination Committee", null, null },
                    { 13, "CORR", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Result correction", null, null },
                    { 14, "UFM", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Unfair means decision", null, null },
                    { 15, "FEE", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Fee approval", null, null },
                    { 16, "REF", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Refund", null, null },
                    { 17, "WAIV", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Free studentship", null, null },
                    { 18, "CONF", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Degree conferment", null, null },
                    { 19, "ORD", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Other order", null, null }
                });

            migrationBuilder.InsertData(
                schema: "sec",
                table: "ApprovingBody",
                columns: new[] { "Id", "Code", "CreatedAt", "CreatedBy", "IsDepartmental", "Name", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 1, "SYN", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Syndicate", null, null },
                    { 2, "AC", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Academic Council", null, null },
                    { 3, "REG", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Registrar", null, null },
                    { 4, "COE", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Controller of Examinations", null, null },
                    { 5, "ADC", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Admission Committee", null, null },
                    { 6, "UMC", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Unfair Means Committee", null, null },
                    { 7, "ACC", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Accounts Office", null, null },
                    { 8, "CHR", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Department Chairman", null, null },
                    { 9, "ACOM", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Academic Committee", null, null },
                    { 10, "EXC", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Examination Committee", null, null }
                });

            migrationBuilder.InsertData(
                schema: "aca",
                table: "Department",
                columns: new[] { "Id", "Code", "CreatedAt", "CreatedBy", "IdCode", "IsActive", "Name", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 1, "CSE", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "01", true, "Computer Science and Engineering", null, null },
                    { 2, "BBA", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "02", true, "Business Administration", null, null },
                    { 3, "CIVIL", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "03", true, "Civil Engineering", null, null },
                    { 4, "ENG", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "04", true, "English", null, null }
                });

            migrationBuilder.InsertData(
                schema: "sec",
                table: "DocumentCategory",
                columns: new[] { "Id", "Code", "CreatedAt", "CreatedBy", "IsPersonalData", "MaxSizeKb", "Name", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 1, "Photo", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 500, "Photo", null, null },
                    { 2, "Signature", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 200, "Signature", null, null },
                    { 3, "ApprovalScan", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 5120, "Scanned approval", null, null },
                    { 4, "CertificateScan", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 5120, "Certificate or grade sheet", null, null },
                    { 5, "MedicalCertificate", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 5120, "Medical certificate", null, null },
                    { 6, "ImportFile", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 20480, "Import file", null, null },
                    { 7, "GeneratedReport", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 102400, "Generated report", null, null }
                });

            migrationBuilder.InsertData(
                schema: "sec",
                table: "NotificationEvent",
                columns: new[] { "Id", "Code", "CreatedAt", "CreatedBy", "Name", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 1, "ADM.ApplicationSubmitted", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Application submitted", null, null },
                    { 2, "ADM.ApplicationPaid", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Application fee paid", null, null },
                    { 3, "ADM.ApplicationIneligible", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Application not eligible", null, null },
                    { 4, "ADM.EquivalenceApproved", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Equivalence approved", null, null },
                    { 5, "ADM.EquivalenceRefused", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Equivalence refused", null, null },
                    { 6, "ADM.AdmitCardReady", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Admission test admit card ready", null, null },
                    { 7, "ADM.TestResultPublished", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Admission test result published", null, null },
                    { 8, "ADM.Allocated", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Department allocated", null, null },
                    { 9, "ADM.Migrated", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Moved to a higher choice", null, null },
                    { 10, "ADM.SeatLost", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Seat lost", null, null },
                    { 11, "ADM.AdmissionFeeDeadlineNear", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Admission fee deadline near", null, null },
                    { 12, "ADM.AdmissionConfirmed", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Admission confirmed", null, null },
                    { 13, "STU.StudentIdCreated", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Student ID created", null, null },
                    { 14, "STU.PromotionFailed", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Promotion failed", null, null },
                    { 15, "STU.ReadmissionPlaced", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Readmission placed", null, null },
                    { 16, "STU.StatusChanged", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Student status changed", null, null },
                    { 17, "STU.ClearanceGiven", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Clearance given", null, null },
                    { 18, "STU.ClearanceRefused", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Clearance refused", null, null },
                    { 19, "STU.SevenYearLimitWarning", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Maximum duration near", null, null },
                    { 20, "ACA.RegistrationOpened", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Registration open", null, null },
                    { 21, "ACA.RegistrationConfirmed", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Registration confirmed", null, null },
                    { 22, "ACA.RegistrationBlocked", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Registration blocked", null, null },
                    { 23, "ACA.AttendanceNonCollegiate", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Attendance: non-collegiate", null, null },
                    { 24, "ACA.AttendanceDisCollegiate", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Attendance: dis-collegiate", null, null },
                    { 25, "ACA.RoutinePublished", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Class routine published", null, null },
                    { 26, "ACA.RoutineChanged", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Class routine changed", null, null },
                    { 27, "EXM.EntryFormOpened", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Exam entry form open", null, null },
                    { 28, "EXM.AdmitCardReady", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Examination admit card ready", null, null },
                    { 29, "EXM.AdmitCardBlocked", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Examination admit card blocked", null, null },
                    { 30, "EXM.RoutinePublished", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Examination routine published", null, null },
                    { 31, "EXM.RoutineChanged", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Examination routine changed", null, null },
                    { 32, "EXM.SeatPlanPublished", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Seat plan published", null, null },
                    { 33, "EXM.SeatPlanChanged", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Seat plan changed", null, null },
                    { 34, "EXM.DutyAssigned", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Examination duty assigned", null, null },
                    { 35, "EXM.MarksReturned", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Marks returned with a query", null, null },
                    { 36, "EXM.ThirdExaminerAssigned", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Third-examiner case assigned", null, null },
                    { 37, "EXM.ResultPublished", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Result published", null, null },
                    { 38, "EXM.ResultCorrected", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Result corrected", null, null },
                    { 39, "FIN.DueCreated", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "New due", null, null },
                    { 40, "FIN.DueDateNear", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Due date near", null, null },
                    { 41, "FIN.PaymentReceived", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Payment received", null, null },
                    { 42, "FIN.RefundRecorded", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Refund recorded", null, null },
                    { 43, "SEC.ActingAppointmentStarted", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Acting appointment started", null, null },
                    { 44, "SEC.ActingAppointmentEnded", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Acting appointment ended", null, null },
                    { 45, "SEC.AccountCreated", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Account created", null, null },
                    { 46, "SEC.PasswordResetRequested", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Password reset", null, null },
                    { 47, "SEC.VerificationCode", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Verification code", null, null },
                    { 48, "SEC.NoticePublished", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "New notice", null, null },
                    { 49, "SEC.SecurityAlert", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Security alert", null, null }
                });

            migrationBuilder.InsertData(
                schema: "sec",
                table: "Permission",
                columns: new[] { "Id", "Code", "CreatedAt", "CreatedBy", "IsExport", "Name", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 1, "SEC.User.View", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "See user accounts", null, null },
                    { 2, "SEC.User.Manage", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Create and change user accounts and roles", null, null },
                    { 3, "SEC.Permission.Manage", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Change the permission matrix", null, null },
                    { 4, "SEC.ActingAppointment.Manage", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Record acting appointments", null, null },
                    { 5, "SEC.Audit.View", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Read the audit log", null, null },
                    { 6, "SEC.Audit.Export", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Export the audit log", null, null },
                    { 7, "SEC.Parameter.View", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "See configuration parameters", null, null },
                    { 8, "SEC.Parameter.Manage", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Change the configuration parameters of the own role", null, null },
                    { 9, "SEC.Approval.View", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "See approval records", null, null },
                    { 10, "SEC.Approval.Record", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Record approvals", null, null },
                    { 11, "SEC.Notice.Edit", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Write and change notices", null, null },
                    { 12, "SEC.Notice.Approve", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Approve notices written by others", null, null },
                    { 13, "SEC.Dashboard.View", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "See the dashboards", null, null },
                    { 14, "SEC.Template.Manage", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Change notification templates", null, null },
                    { 15, "SEC.Import.Run", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Run data imports", null, null },
                    { 16, "SEC.Backup.View", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "See the backup status", null, null },
                    { 17, "SEC.Backup.Run", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Run backups and restores", null, null },
                    { 18, "SEC.Job.View", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "See the background jobs of every user", null, null },
                    { 19, "SEC.Incident.Manage", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Handle security incidents", null, null }
                });

            migrationBuilder.InsertData(
                schema: "sec",
                table: "Role",
                columns: new[] { "Id", "CanBeActing", "Code", "CreatedAt", "CreatedBy", "GrantedThrough", "Name", "RequiresMfa", "ScopeType", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 1, false, "Applicant", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Account", "Applicant", false, "OwnData", null, null },
                    { 2, false, "Student", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Account", "Student", false, "OwnData", null, null },
                    { 3, false, "Teacher", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Administrator", "Teacher", false, "Assignment", null, null },
                    { 4, false, "Mentor", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Assignment", "Mentor", false, "Assignment", null, null },
                    { 5, true, "DepartmentChairman", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Administrator", "Department Chairman", false, "Department", null, null },
                    { 6, false, "DepartmentCoordinator", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Administrator", "Department Coordinator", false, "Department", null, null },
                    { 7, false, "ExaminationCommitteeChairman", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Assignment", "Examination Committee Chairman", true, "Assignment", null, null },
                    { 8, false, "ExaminationCommitteeMember", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Assignment", "Examination Committee Member", false, "Assignment", null, null },
                    { 9, false, "Examiner", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Assignment", "Examiner", false, "Assignment", null, null },
                    { 10, false, "Tabulator", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Assignment", "Tabulator", false, "Assignment", null, null },
                    { 11, true, "ControllerOfExaminations", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Administrator", "Controller of Examinations", true, "University", null, null },
                    { 12, false, "ExamOfficeStaff", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Administrator", "Exam Office Staff", false, "University", null, null },
                    { 13, true, "Registrar", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Administrator", "Registrar", true, "University", null, null },
                    { 14, false, "AdmissionCommittee", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Administrator", "Admission Committee", false, "Admission", null, null },
                    { 15, true, "Accountant", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Administrator", "Accountant", true, "University", null, null },
                    { 16, false, "ClearanceOfficer", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Administrator", "Clearance Officer", false, "Office", null, null },
                    { 17, false, "WebsiteEditor", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Administrator", "Website Editor", false, "Assignment", null, null },
                    { 18, false, "SystemAdministrator", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Administrator", "System Administrator", true, "Technical", null, null }
                });

            migrationBuilder.InsertData(
                schema: "sec",
                table: "ConfigurationParameter",
                columns: new[] { "Id", "AppliesFrom", "AuthorityBodyId", "Code", "CreatedAt", "CreatedBy", "DataType", "IsPerDepartment", "MaxValue", "MinValue", "Name", "OwnerRoleId", "RequirementId", "Unit", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 1, "NextBatch", null, "ADM.SeatsPerIntake", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Integer", true, null, null, "Seats per department per intake", 14, "BR-03", "seats", null, null },
                    { 2, "NextSemester", null, "ADM.ApplicantRetentionYears", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Integer", false, null, null, "Years to keep the data of applicants not admitted", 13, "NFR-PRV-03", "years", null, null },
                    { 3, "NextBatch", null, "ACA.SectionSize", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Integer", true, null, null, "Section size", 13, "BR-03", "students", null, null },
                    { 4, "NextSemester", null, "ACA.SectionOverflowTolerance", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Integer", true, null, null, "Students allowed above the section size", 13, "BR-03", "students", null, null },
                    { 5, "NextBatch", 2, "ACA.MaximumDurationYears", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Integer", false, null, null, "Maximum duration of the program", 13, "BR-02", "years", null, null },
                    { 6, "NextBatch", 2, "ACA.SemesterCreditsMin", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Decimal", true, null, null, "Minimum credits per semester", 5, "BR-06", "credits", null, null },
                    { 7, "NextBatch", 2, "ACA.SemesterCreditsMax", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Decimal", true, null, null, "Maximum credits per semester", 5, "BR-06", "credits", null, null },
                    { 8, "NextBatch", 2, "ACA.ProgramCreditsMin", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Decimal", true, null, null, "Minimum credits of a program", 5, "BR-06", "credits", null, null },
                    { 9, "NextSemester", null, "ACA.RegistrationDays", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Integer", false, null, null, "Length of the registration period", 13, "BR-09", "working days", null, null },
                    { 10, "NextSemester", null, "ACA.LateRegistrationDays", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Integer", false, null, null, "Length of the late registration period", 13, "BR-09", "working days", null, null },
                    { 11, "NextSemester", null, "ACA.LastRegistrationDay", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Integer", false, null, null, "Last registration day, counted from the start of the semester", 13, "BR-09", "working days", null, null },
                    { 12, "NextSemester", null, "ACA.ExcusedAbsenceWeeks", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Integer", false, null, null, "Excused absence limit per semester", 13, "BR-10", "weeks", null, null },
                    { 13, "NextSemester", null, "ACA.CollegiateThreshold", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Decimal", true, null, 75m, "Collegiate attendance threshold", 5, "BR-11", "%", null, null },
                    { 14, "NextSemester", null, "ACA.DisCollegiateThreshold", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Decimal", true, null, null, "Attendance below which a student is dis-collegiate", 5, "BR-11", "%", null, null },
                    { 15, "NextSemester", null, "EXM.ClassTestsHeld", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Integer", true, null, null, "Class tests held, course of 3 or more credits", 5, "BR-13", "tests", null, null },
                    { 16, "NextSemester", null, "EXM.ClassTestsCounted", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Integer", true, null, null, "Best class tests counted, course of 3 or more credits", 5, "BR-13", "tests", null, null },
                    { 17, "NextSemester", null, "EXM.ClassTestsHeldSmallCourse", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Integer", true, null, null, "Class tests held, smaller course", 5, "BR-13", "tests", null, null },
                    { 18, "NextSemester", null, "EXM.ClassTestsCountedSmallCourse", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Integer", true, null, null, "Best class tests counted, smaller course", 5, "BR-13", "tests", null, null },
                    { 19, "NextSemester", null, "EXM.RetakeAttempts", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Integer", false, null, null, "Retake attempts per course", 13, "BR-19", "attempts", null, null },
                    { 20, "NextSemester", null, "EXM.ImprovementGradeLimit", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Text", false, null, null, "Highest grade that may be improved", 13, "BR-20", "grade", null, null },
                    { 21, "NextSemester", null, "EXM.ImprovementCreditLimit", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Decimal", false, null, null, "Improvement credits over the program", 13, "BR-20", "credits", null, null },
                    { 22, "NextSemester", null, "EXM.SpecialExamCreditLimit", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Decimal", false, null, null, "Failed credits allowed for the special examination", 11, "BR-21", "credits", null, null },
                    { 23, "NextSemester", null, "EXM.SpecialExamWindowMonths", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Integer", false, null, null, "Time to hold the special examination after the result", 11, "BR-21", "months", null, null },
                    { 24, "NextSemester", null, "EXM.ThirdExaminerTrigger", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Decimal", false, null, null, "Mark difference that calls a third examiner, of the semester-final maximum", 11, "BR-31", "%", null, null },
                    { 25, "NextSemester", null, "EXM.TabulatorsPerCommittee", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Integer", false, null, null, "Tabulators per Examination Committee", 11, "BR-32", "persons", null, null },
                    { 26, "NextSemester", null, "EXM.ResultSubmissionDays", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Integer", false, null, null, "Time to submit the result after the last examination", 11, "BR-32", "days", null, null },
                    { 27, "NextSemester", null, "EXM.MakeUpDaysMin", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Integer", false, null, null, "Fewest make-up days after the examination period", 11, "BR-34", "days", null, null },
                    { 28, "NextSemester", null, "EXM.MakeUpDaysMax", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Integer", false, null, null, "Most make-up days after the examination period", 11, "BR-34", "days", null, null },
                    { 29, "NextSemester", null, "EXM.RescrutinyWindowDays", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Integer", false, null, null, "Time to apply for re-scrutiny after publication", 11, "BR-36", "working days", null, null },
                    { 30, "NextSemester", null, "EXM.CoAttainmentTarget", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Decimal", true, null, null, "Course outcome attainment target", 5, "FR-EXM-28", "%", null, null },
                    { 31, "NextBatch", 2, "STU.PromotionYear1Gpa", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Decimal", false, null, null, "Lowest GPA for promotion after Year 1", 13, "BR-23", "GPA", null, null },
                    { 32, "NextBatch", 2, "STU.PromotionYear2Cgpa", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Decimal", false, null, null, "Lowest CGPA for promotion after Year 2", 13, "BR-23", "CGPA", null, null },
                    { 33, "NextBatch", 2, "STU.PromotionYear3Cgpa", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Decimal", false, null, null, "Lowest CGPA for promotion after Year 3", 13, "BR-23", "CGPA", null, null },
                    { 34, "NextSemester", null, "STU.ReadmissionsAllowed", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Integer", false, null, null, "Readmissions allowed in the program", 13, "BR-24", "times", null, null },
                    { 35, "NextSemester", null, "STU.MedicalCaseDeadlineDays", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Integer", false, null, null, "Time to hand in a medical certificate after the last examination", 13, "BR-24", "working days", null, null },
                    { 36, "NextBatch", 2, "STU.GraduationCgpa", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Decimal", false, null, null, "Lowest CGPA for graduation", 13, "BR-25", "CGPA", null, null },
                    { 37, "NextBatch", 2, "STU.DistinctionCgpa", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Decimal", false, null, null, "Lowest CGPA for a degree with distinction", 13, "BR-25", "CGPA", null, null },
                    { 38, "NextSemester", null, "FAC.GuestAccountExpiryDays", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Integer", false, null, null, "Life of a guest account after the last result", 18, "FR-FAC-02", "days", null, null },
                    { 39, "NextSemester", null, "SEC.SessionTimeoutMinutes", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Integer", false, null, null, "Session timeout without activity", 18, "FR-SEC-01", "minutes", null, null },
                    { 40, "NextSemester", null, "SEC.LockoutFailedAttempts", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Integer", false, null, null, "Failed sign-ins before an account locks", 18, "FR-SEC-01", "attempts", null, null },
                    { 41, "NextSemester", null, "SEC.LockoutMinutes", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Integer", false, null, null, "Length of the account lock", 18, "FR-SEC-01", "minutes", null, null }
                });

            migrationBuilder.InsertData(
                schema: "sec",
                table: "DocumentCategoryFileType",
                columns: new[] { "Id", "ContentType", "CreatedAt", "CreatedBy", "DocumentCategoryId", "IsAllowed", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 11, "image/jpeg", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 1, true, null, null },
                    { 12, "image/png", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 1, true, null, null },
                    { 21, "image/jpeg", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2, true, null, null },
                    { 22, "image/png", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 2, true, null, null },
                    { 31, "application/pdf", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3, true, null, null },
                    { 32, "image/jpeg", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3, true, null, null },
                    { 33, "image/png", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 3, true, null, null },
                    { 41, "application/pdf", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4, true, null, null },
                    { 42, "image/jpeg", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4, true, null, null },
                    { 43, "image/png", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 4, true, null, null },
                    { 51, "application/pdf", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 5, true, null, null },
                    { 52, "image/jpeg", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 5, true, null, null },
                    { 53, "image/png", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 5, true, null, null },
                    { 61, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 6, true, null, null },
                    { 62, "text/csv", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 6, true, null, null },
                    { 71, "application/pdf", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 7, true, null, null },
                    { 72, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 7, true, null, null },
                    { 73, "text/csv", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, 7, true, null, null }
                });

            migrationBuilder.InsertData(
                schema: "sec",
                table: "NotificationTemplate",
                columns: new[] { "Id", "Body", "Channel", "CreatedAt", "CreatedBy", "IsEnabled", "NotificationEventId", "Subject", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 11, "Your application {{ApplicationNo}} was submitted.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 1, "Application submitted", null, null },
                    { 12, "Dear {{RecipientName}},\n\nYour application {{ApplicationNo}} was submitted.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 1, "Application submitted", null, null },
                    { 13, "Your application {{ApplicationNo}} was submitted.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 1, null, null, null },
                    { 21, "The fee of your application {{ApplicationNo}} was received.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 2, "Application fee paid", null, null },
                    { 22, "Dear {{RecipientName}},\n\nThe fee of your application {{ApplicationNo}} was received.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 2, "Application fee paid", null, null },
                    { 23, "The fee of your application {{ApplicationNo}} was received.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 2, null, null, null },
                    { 31, "Your application {{ApplicationNo}} does not meet the admission rules. Sign in to see the reasons.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 3, "Application not eligible", null, null },
                    { 32, "Dear {{RecipientName}},\n\nYour application {{ApplicationNo}} does not meet the admission rules. Sign in to see the reasons.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 3, "Application not eligible", null, null },
                    { 33, "Your application {{ApplicationNo}} does not meet the admission rules. Sign in to see the reasons.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 3, null, null, null },
                    { 41, "The equivalence of your results was approved. You can now pay the application fee.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 4, "Equivalence approved", null, null },
                    { 42, "Dear {{RecipientName}},\n\nThe equivalence of your results was approved. You can now pay the application fee.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 4, "Equivalence approved", null, null },
                    { 43, "The equivalence of your results was approved. You can now pay the application fee.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 4, null, null, null },
                    { 51, "The equivalence of your results was refused. Reason: {{Reason}}", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 5, "Equivalence refused", null, null },
                    { 52, "Dear {{RecipientName}},\n\nThe equivalence of your results was refused. Reason: {{Reason}}", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 5, "Equivalence refused", null, null },
                    { 53, "The equivalence of your results was refused. Reason: {{Reason}}", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 5, null, null, null },
                    { 61, "Your admit card for the admission test is ready. Sign in to download it.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 6, "Admission test admit card ready", null, null },
                    { 62, "Dear {{RecipientName}},\n\nYour admit card for the admission test is ready. Sign in to download it.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 6, "Admission test admit card ready", null, null },
                    { 63, "Your admit card for the admission test is ready. Sign in to download it.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 6, null, null, null },
                    { 71, "The admission test result is published. Sign in to see it.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 7, "Admission test result published", null, null },
                    { 72, "Dear {{RecipientName}},\n\nThe admission test result is published. Sign in to see it.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 7, "Admission test result published", null, null },
                    { 73, "The admission test result is published. Sign in to see it.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 7, null, null, null },
                    { 81, "You were allocated a seat in {{Department}}. Pay the admission fee by {{Deadline}} to keep it.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 8, "Department allocated", null, null },
                    { 82, "Dear {{RecipientName}},\n\nYou were allocated a seat in {{Department}}. Pay the admission fee by {{Deadline}} to keep it.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 8, "Department allocated", null, null },
                    { 83, "You were allocated a seat in {{Department}}. Pay the admission fee by {{Deadline}} to keep it.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 8, null, null, null },
                    { 91, "You were moved to your higher choice, {{Department}}.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 9, "Moved to a higher choice", null, null },
                    { 92, "Dear {{RecipientName}},\n\nYou were moved to your higher choice, {{Department}}.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 9, "Moved to a higher choice", null, null },
                    { 93, "You were moved to your higher choice, {{Department}}.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 9, null, null, null },
                    { 101, "You lost your seat in {{Department}}. Reason: {{Reason}}", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 10, "Seat lost", null, null },
                    { 102, "Dear {{RecipientName}},\n\nYou lost your seat in {{Department}}. Reason: {{Reason}}", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 10, "Seat lost", null, null },
                    { 103, "You lost your seat in {{Department}}. Reason: {{Reason}}", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 10, null, null, null },
                    { 111, "Pay the admission fee by {{Deadline}}. After that date you lose the seat.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 11, "Admission fee deadline near", null, null },
                    { 112, "Dear {{RecipientName}},\n\nPay the admission fee by {{Deadline}}. After that date you lose the seat.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 11, "Admission fee deadline near", null, null },
                    { 113, "Pay the admission fee by {{Deadline}}. After that date you lose the seat.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 11, null, null, null },
                    { 121, "Your admission to {{Department}} is confirmed.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 12, "Admission confirmed", null, null },
                    { 122, "Dear {{RecipientName}},\n\nYour admission to {{Department}} is confirmed.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 12, "Admission confirmed", null, null },
                    { 123, "Your admission to {{Department}} is confirmed.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 12, null, null, null },
                    { 131, "Your student ID is {{StudentId}}. Use it to sign in to the student portal.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 13, "Student ID created", null, null },
                    { 132, "Dear {{RecipientName}},\n\nYour student ID is {{StudentId}}. Use it to sign in to the student portal.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 13, "Student ID created", null, null },
                    { 133, "Your student ID is {{StudentId}}. Use it to sign in to the student portal.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 13, null, null, null },
                    { 141, "{{StudentId}} did not meet the promotion rule of Year {{Year}} and is listed for readmission.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 14, "Promotion failed", null, null },
                    { 142, "Dear {{RecipientName}},\n\n{{StudentId}} did not meet the promotion rule of Year {{Year}} and is listed for readmission.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 14, "Promotion failed", null, null },
                    { 143, "{{StudentId}} did not meet the promotion rule of Year {{Year}} and is listed for readmission.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 14, null, null, null },
                    { 151, "{{StudentId}} was readmitted to {{YearSemester}} with batch {{Batch}}, section {{Section}}.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 15, "Readmission placed", null, null },
                    { 152, "Dear {{RecipientName}},\n\n{{StudentId}} was readmitted to {{YearSemester}} with batch {{Batch}}, section {{Section}}.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 15, "Readmission placed", null, null },
                    { 153, "{{StudentId}} was readmitted to {{YearSemester}} with batch {{Batch}}, section {{Section}}.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 15, null, null, null },
                    { 161, "Your student status changed to {{Status}}, effective {{Date}}.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 16, "Student status changed", null, null },
                    { 162, "Dear {{RecipientName}},\n\nYour student status changed to {{Status}}, effective {{Date}}.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 16, "Student status changed", null, null },
                    { 163, "Your student status changed to {{Status}}, effective {{Date}}.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 16, null, null, null },
                    { 171, "{{Office}} gave you clearance.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 17, "Clearance given", null, null },
                    { 172, "Dear {{RecipientName}},\n\n{{Office}} gave you clearance.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 17, "Clearance given", null, null },
                    { 173, "{{Office}} gave you clearance.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 17, null, null, null },
                    { 181, "{{Office}} refused your clearance. Reason: {{Reason}}", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 18, "Clearance refused", null, null },
                    { 182, "Dear {{RecipientName}},\n\n{{Office}} refused your clearance. Reason: {{Reason}}", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 18, "Clearance refused", null, null },
                    { 183, "{{Office}} refused your clearance. Reason: {{Reason}}", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 18, null, null, null },
                    { 191, "{{StudentId}} reaches the maximum duration of the program on {{Date}}.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 19, "Maximum duration near", null, null },
                    { 192, "Dear {{RecipientName}},\n\n{{StudentId}} reaches the maximum duration of the program on {{Date}}.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 19, "Maximum duration near", null, null },
                    { 193, "{{StudentId}} reaches the maximum duration of the program on {{Date}}.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 19, null, null, null },
                    { 201, "Semester registration is open until {{Deadline}}.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 20, "Registration open", null, null },
                    { 202, "Dear {{RecipientName}},\n\nSemester registration is open until {{Deadline}}.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 20, "Registration open", null, null },
                    { 203, "Semester registration is open until {{Deadline}}.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 20, null, null, null },
                    { 211, "Your registration for {{YearSemester}} is confirmed.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 21, "Registration confirmed", null, null },
                    { 212, "Dear {{RecipientName}},\n\nYour registration for {{YearSemester}} is confirmed.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 21, "Registration confirmed", null, null },
                    { 213, "Your registration for {{YearSemester}} is confirmed.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 21, null, null, null },
                    { 221, "Your registration is blocked by overdue dues. Pay them to continue.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 22, "Registration blocked", null, null },
                    { 222, "Dear {{RecipientName}},\n\nYour registration is blocked by overdue dues. Pay them to continue.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 22, "Registration blocked", null, null },
                    { 223, "Your registration is blocked by overdue dues. Pay them to continue.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 22, null, null, null },
                    { 231, "The attendance standing of {{StudentId}} is now non-collegiate. The fine must be paid before the examination.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 23, "Attendance: non-collegiate", null, null },
                    { 232, "Dear {{RecipientName}},\n\nThe attendance standing of {{StudentId}} is now non-collegiate. The fine must be paid before the examination.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 23, "Attendance: non-collegiate", null, null },
                    { 233, "The attendance standing of {{StudentId}} is now non-collegiate. The fine must be paid before the examination.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 23, null, null, null },
                    { 241, "The attendance standing of {{StudentId}} is now dis-collegiate. The student may not sit the examination.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 24, "Attendance: dis-collegiate", null, null },
                    { 242, "Dear {{RecipientName}},\n\nThe attendance standing of {{StudentId}} is now dis-collegiate. The student may not sit the examination.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 24, "Attendance: dis-collegiate", null, null },
                    { 243, "The attendance standing of {{StudentId}} is now dis-collegiate. The student may not sit the examination.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 24, null, null, null },
                    { 251, "The class routine of {{YearSemester}} is published.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 25, "Class routine published", null, null },
                    { 252, "Dear {{RecipientName}},\n\nThe class routine of {{YearSemester}} is published.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 25, "Class routine published", null, null },
                    { 253, "The class routine of {{YearSemester}} is published.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 25, null, null, null },
                    { 261, "The class routine of {{YearSemester}} changed. Sign in to see it.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 26, "Class routine changed", null, null },
                    { 262, "Dear {{RecipientName}},\n\nThe class routine of {{YearSemester}} changed. Sign in to see it.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 26, "Class routine changed", null, null },
                    { 263, "The class routine of {{YearSemester}} changed. Sign in to see it.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 26, null, null, null },
                    { 271, "The exam entry form is open until {{Deadline}}.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 27, "Exam entry form open", null, null },
                    { 272, "Dear {{RecipientName}},\n\nThe exam entry form is open until {{Deadline}}.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 27, "Exam entry form open", null, null },
                    { 273, "The exam entry form is open until {{Deadline}}.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 27, null, null, null },
                    { 281, "Your admit card for {{Examination}} is ready. Sign in to download it.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 28, "Examination admit card ready", null, null },
                    { 282, "Dear {{RecipientName}},\n\nYour admit card for {{Examination}} is ready. Sign in to download it.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 28, "Examination admit card ready", null, null },
                    { 283, "Your admit card for {{Examination}} is ready. Sign in to download it.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 28, null, null, null },
                    { 291, "Your admit card for {{Examination}} is blocked. Reason: {{Reason}}", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 29, "Examination admit card blocked", null, null },
                    { 292, "Dear {{RecipientName}},\n\nYour admit card for {{Examination}} is blocked. Reason: {{Reason}}", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 29, "Examination admit card blocked", null, null },
                    { 293, "Your admit card for {{Examination}} is blocked. Reason: {{Reason}}", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 29, null, null, null },
                    { 301, "The routine of {{Examination}} is published.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 30, "Examination routine published", null, null },
                    { 302, "Dear {{RecipientName}},\n\nThe routine of {{Examination}} is published.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 30, "Examination routine published", null, null },
                    { 303, "The routine of {{Examination}} is published.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 30, null, null, null },
                    { 311, "The routine of {{Examination}} changed. Sign in to see it.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 31, "Examination routine changed", null, null },
                    { 312, "Dear {{RecipientName}},\n\nThe routine of {{Examination}} changed. Sign in to see it.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 31, "Examination routine changed", null, null },
                    { 313, "The routine of {{Examination}} changed. Sign in to see it.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 31, null, null, null },
                    { 321, "The seat plan of {{Examination}} is published.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 32, "Seat plan published", null, null },
                    { 322, "Dear {{RecipientName}},\n\nThe seat plan of {{Examination}} is published.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 32, "Seat plan published", null, null },
                    { 323, "The seat plan of {{Examination}} is published.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 32, null, null, null },
                    { 331, "The seat plan of {{Examination}} changed. Sign in to see it.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 33, "Seat plan changed", null, null },
                    { 332, "Dear {{RecipientName}},\n\nThe seat plan of {{Examination}} changed. Sign in to see it.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 33, "Seat plan changed", null, null },
                    { 333, "The seat plan of {{Examination}} changed. Sign in to see it.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 33, null, null, null },
                    { 341, "You were assigned as {{Duty}} for {{Course}}.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 34, "Examination duty assigned", null, null },
                    { 342, "Dear {{RecipientName}},\n\nYou were assigned as {{Duty}} for {{Course}}.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 34, "Examination duty assigned", null, null },
                    { 343, "You were assigned as {{Duty}} for {{Course}}.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 34, null, null, null },
                    { 351, "Your entry for {{Course}} was returned with a query: {{Reason}}", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 35, "Marks returned with a query", null, null },
                    { 352, "Dear {{RecipientName}},\n\nYour entry for {{Course}} was returned with a query: {{Reason}}", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 35, "Marks returned with a query", null, null },
                    { 353, "Your entry for {{Course}} was returned with a query: {{Reason}}", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 35, null, null, null },
                    { 361, "You were assigned as third examiner for {{Course}}.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 36, "Third-examiner case assigned", null, null },
                    { 362, "Dear {{RecipientName}},\n\nYou were assigned as third examiner for {{Course}}.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 36, "Third-examiner case assigned", null, null },
                    { 363, "You were assigned as third examiner for {{Course}}.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 36, null, null, null },
                    { 371, "The result of {{Examination}} is published. Sign in to see it.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 37, "Result published", null, null },
                    { 372, "Dear {{RecipientName}},\n\nThe result of {{Examination}} is published. Sign in to see it.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 37, "Result published", null, null },
                    { 373, "The result of {{Examination}} is published. Sign in to see it.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 37, null, null, null },
                    { 381, "Your result of {{Examination}} was corrected. Sign in to see it.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 38, "Result corrected", null, null },
                    { 382, "Dear {{RecipientName}},\n\nYour result of {{Examination}} was corrected. Sign in to see it.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 38, "Result corrected", null, null },
                    { 383, "Your result of {{Examination}} was corrected. Sign in to see it.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 38, null, null, null },
                    { 391, "A new due was added: {{FeeType}}, to be paid by {{Deadline}}.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 39, "New due", null, null },
                    { 392, "Dear {{RecipientName}},\n\nA new due was added: {{FeeType}}, to be paid by {{Deadline}}.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 39, "New due", null, null },
                    { 393, "A new due was added: {{FeeType}}, to be paid by {{Deadline}}.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 39, null, null, null },
                    { 401, "Your due for {{FeeType}} must be paid by {{Deadline}}.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 40, "Due date near", null, null },
                    { 402, "Dear {{RecipientName}},\n\nYour due for {{FeeType}} must be paid by {{Deadline}}.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 40, "Due date near", null, null },
                    { 403, "Your due for {{FeeType}} must be paid by {{Deadline}}.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 40, null, null, null },
                    { 411, "Your payment for {{FeeType}} was received. The receipt number is {{ReceiptNo}}.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 41, "Payment received", null, null },
                    { 412, "Dear {{RecipientName}},\n\nYour payment for {{FeeType}} was received. The receipt number is {{ReceiptNo}}.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 41, "Payment received", null, null },
                    { 413, "Your payment for {{FeeType}} was received. The receipt number is {{ReceiptNo}}.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 41, null, null, null },
                    { 421, "A refund for {{FeeType}} was recorded.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 42, "Refund recorded", null, null },
                    { 422, "Dear {{RecipientName}},\n\nA refund for {{FeeType}} was recorded.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 42, "Refund recorded", null, null },
                    { 423, "A refund for {{FeeType}} was recorded.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 42, null, null, null },
                    { 431, "{{ActingUser}} is acting {{Role}} from {{StartDate}} to {{EndDate}}.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 43, "Acting appointment started", null, null },
                    { 432, "Dear {{RecipientName}},\n\n{{ActingUser}} is acting {{Role}} from {{StartDate}} to {{EndDate}}.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 43, "Acting appointment started", null, null },
                    { 433, "{{ActingUser}} is acting {{Role}} from {{StartDate}} to {{EndDate}}.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 43, null, null, null },
                    { 441, "The appointment of {{ActingUser}} as acting {{Role}} has ended.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 44, "Acting appointment ended", null, null },
                    { 442, "Dear {{RecipientName}},\n\nThe appointment of {{ActingUser}} as acting {{Role}} has ended.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 44, "Acting appointment ended", null, null },
                    { 443, "The appointment of {{ActingUser}} as acting {{Role}} has ended.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 44, null, null, null },
                    { 451, "An account was created for you. Your user name is {{UserName}}.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 45, "Account created", null, null },
                    { 452, "Dear {{RecipientName}},\n\nAn account was created for you. Your user name is {{UserName}}.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 45, "Account created", null, null },
                    { 453, "An account was created for you. Your user name is {{UserName}}.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 45, null, null, null },
                    { 461, "A link to set a new password was sent to you. If you did not ask for it, tell the System Administrator.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 46, "Password reset", null, null },
                    { 462, "Dear {{RecipientName}},\n\nSet a new password with this link: {{Link}} It works for 30 minutes.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 46, "Password reset", null, null },
                    { 463, "Set a new password with this link: {{Link}} It works for 30 minutes.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 46, null, null, null },
                    { 471, "A verification code was sent to you.", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 47, "Verification code", null, null },
                    { 472, "Dear {{RecipientName}},\n\nYour code is {{Code}}. It works for 10 minutes. Do not share it.", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 47, "Verification code", null, null },
                    { 473, "Your code is {{Code}}. It works for 10 minutes. Do not share it.", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 47, null, null, null },
                    { 481, "{{NoticeTitle}}", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 48, "New notice", null, null },
                    { 482, "Dear {{RecipientName}},\n\n{{NoticeTitle}}", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 48, "New notice", null, null },
                    { 483, "{{NoticeTitle}}", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 48, null, null, null },
                    { 491, "{{Severity}} security alert at {{Time}}: {{Cause}}", "InApp", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 49, "Security alert", null, null },
                    { 492, "Dear {{RecipientName}},\n\n{{Severity}} security alert at {{Time}}: {{Cause}}", "Email", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 49, "Security alert", null, null },
                    { 493, "{{Severity}} security alert at {{Time}}: {{Cause}}", "Sms", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, 49, null, null, null }
                });

            migrationBuilder.InsertData(
                schema: "sec",
                table: "RolePermission",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "IsAllowed", "PermissionId", "RoleId", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 118, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 1, 18, null, null },
                    { 218, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 2, 18, null, null },
                    { 318, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 3, 18, null, null },
                    { 418, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 4, 18, null, null },
                    { 511, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 5, 11, null, null },
                    { 513, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 5, 13, null, null },
                    { 518, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 5, 18, null, null },
                    { 611, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 6, 11, null, null },
                    { 613, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 6, 13, null, null },
                    { 618, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 6, 18, null, null },
                    { 705, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 7, 5, null, null },
                    { 711, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 7, 11, null, null },
                    { 713, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 7, 13, null, null },
                    { 714, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 7, 14, null, null },
                    { 715, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 7, 15, null, null },
                    { 718, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 7, 18, null, null },
                    { 805, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 8, 5, null, null },
                    { 811, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 8, 11, null, null },
                    { 813, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 8, 13, null, null },
                    { 814, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 8, 14, null, null },
                    { 815, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 8, 15, null, null },
                    { 818, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 8, 18, null, null },
                    { 905, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 9, 5, null, null },
                    { 906, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 9, 6, null, null },
                    { 911, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 9, 11, null, null },
                    { 912, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 9, 12, null, null },
                    { 913, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 9, 13, null, null },
                    { 914, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 9, 14, null, null },
                    { 915, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 9, 15, null, null },
                    { 918, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 9, 18, null, null },
                    { 1005, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 10, 5, null, null },
                    { 1006, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 10, 6, null, null },
                    { 1011, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 10, 11, null, null },
                    { 1012, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 10, 12, null, null },
                    { 1013, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 10, 13, null, null },
                    { 1014, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 10, 14, null, null },
                    { 1015, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 10, 15, null, null },
                    { 1018, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 10, 18, null, null },
                    { 1105, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 11, 5, null, null },
                    { 1106, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 11, 6, null, null },
                    { 1111, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 11, 11, null, null },
                    { 1113, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 11, 13, null, null },
                    { 1114, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 11, 14, null, null },
                    { 1117, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 11, 17, null, null },
                    { 1205, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 12, 5, null, null },
                    { 1211, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 12, 11, null, null },
                    { 1213, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 12, 13, null, null },
                    { 1305, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 13, 5, null, null },
                    { 1311, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 13, 11, null, null },
                    { 1313, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 13, 13, null, null },
                    { 1315, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 13, 15, null, null },
                    { 1418, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 14, 18, null, null },
                    { 1518, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 15, 18, null, null },
                    { 1618, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 16, 18, null, null },
                    { 1718, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 17, 18, null, null },
                    { 1818, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 18, 18, null, null },
                    { 1918, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 19, 18, null, null }
                });

            migrationBuilder.InsertData(
                schema: "sec",
                table: "ConfigurationParameterValue",
                columns: new[] { "Id", "ApprovalRecordId", "ConfigurationParameterId", "CreatedAt", "CreatedBy", "DepartmentId", "EffectiveFrom", "IsCurrent", "Reason", "SupersedesId", "UpdatedAt", "UpdatedBy", "Value", "VersionNo" },
                values: new object[,]
                {
                    { 1, null, 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "120", 1 },
                    { 2, null, 2, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "2", 1 },
                    { 3, null, 3, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "40", 1 },
                    { 4, null, 4, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "5", 1 },
                    { 5, null, 5, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "7", 1 },
                    { 6, null, 6, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "15", 1 },
                    { 7, null, 7, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "25", 1 },
                    { 8, null, 8, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "140", 1 },
                    { 9, null, 9, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "5", 1 },
                    { 10, null, 10, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "5", 1 },
                    { 11, null, 11, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "15", 1 },
                    { 12, null, 12, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "3", 1 },
                    { 13, null, 13, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "75", 1 },
                    { 14, null, 14, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "60", 1 },
                    { 15, null, 15, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "4", 1 },
                    { 16, null, 16, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "3", 1 },
                    { 17, null, 17, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "3", 1 },
                    { 18, null, 18, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "2", 1 },
                    { 19, null, 19, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "2", 1 },
                    { 20, null, 20, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "C+", 1 },
                    { 21, null, 21, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "20", 1 },
                    { 22, null, 22, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "15", 1 },
                    { 23, null, 23, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "3", 1 },
                    { 24, null, 24, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "20", 1 },
                    { 25, null, 25, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "2", 1 },
                    { 26, null, 26, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "30", 1 },
                    { 27, null, 27, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "2", 1 },
                    { 28, null, 28, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "3", 1 },
                    { 29, null, 29, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "15", 1 },
                    { 30, null, 30, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "60", 1 },
                    { 31, null, 31, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "2.00", 1 },
                    { 32, null, 32, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "2.25", 1 },
                    { 33, null, 33, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "2.50", 1 },
                    { 34, null, 34, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "2", 1 },
                    { 35, null, 35, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "8", 1 },
                    { 36, null, 36, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "2.50", 1 },
                    { 37, null, 37, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "3.75", 1 },
                    { 38, null, 38, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "30", 1 },
                    { 39, null, 39, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "30", 1 },
                    { 40, null, 40, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "5", 1 },
                    { 41, null, 41, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "15", 1 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_ActingAppointment_ApprovalRecordId",
                schema: "sec",
                table: "ActingAppointment",
                column: "ApprovalRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_ActingAppointment_DepartmentId",
                schema: "sec",
                table: "ActingAppointment",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_ActingAppointment_EndDate",
                schema: "sec",
                table: "ActingAppointment",
                column: "EndDate");

            migrationBuilder.CreateIndex(
                name: "IX_ActingAppointment_RoleId_DepartmentId",
                schema: "sec",
                table: "ActingAppointment",
                columns: new[] { "RoleId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_ActingAppointment_StartDate",
                schema: "sec",
                table: "ActingAppointment",
                column: "StartDate");

            migrationBuilder.CreateIndex(
                name: "IX_ActingAppointment_UserAccountId_EndDate",
                schema: "sec",
                table: "ActingAppointment",
                columns: new[] { "UserAccountId", "EndDate" });

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalRecord_ApprovalTypeId_DecisionDate",
                schema: "sec",
                table: "ApprovalRecord",
                columns: new[] { "ApprovalTypeId", "DecisionDate" });

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalRecord_ApprovingBodyId",
                schema: "sec",
                table: "ApprovalRecord",
                column: "ApprovingBodyId");

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalRecord_DecisionDate",
                schema: "sec",
                table: "ApprovalRecord",
                column: "DecisionDate");

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalRecord_DepartmentId",
                schema: "sec",
                table: "ApprovalRecord",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalRecord_ReferenceNo",
                schema: "sec",
                table: "ApprovalRecord",
                column: "ReferenceNo");

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalRecord_ScannedDocumentId",
                schema: "sec",
                table: "ApprovalRecord",
                column: "ScannedDocumentId");

            migrationBuilder.CreateIndex(
                name: "UX_ApprovalRecord_ReferenceNo",
                schema: "sec",
                table: "ApprovalRecord",
                column: "ReferenceNo",
                unique: true,
                filter: "[IsCurrent] = 1");

            migrationBuilder.CreateIndex(
                name: "UX_ApprovalRecord_SupersedesId",
                schema: "sec",
                table: "ApprovalRecord",
                column: "SupersedesId",
                unique: true,
                filter: "[SupersedesId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_ApprovalType_Code",
                schema: "sec",
                table: "ApprovalType",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_ApprovalType_Name",
                schema: "sec",
                table: "ApprovalType",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_ApprovingBody_Code",
                schema: "sec",
                table: "ApprovingBody",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_ApprovingBody_Name",
                schema: "sec",
                table: "ApprovingBody",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AuditEntry_ActingAppointmentId",
                schema: "sec",
                table: "AuditEntry",
                column: "ActingAppointmentId",
                filter: "[ActingAppointmentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AuditEntry_EntityName_EntityKey",
                schema: "sec",
                table: "AuditEntry",
                columns: new[] { "EntityName", "EntityKey" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditEntry_ModuleCode_OccurredAt",
                schema: "sec",
                table: "AuditEntry",
                columns: new[] { "ModuleCode", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_AuditEntry_OccurredAt",
                schema: "sec",
                table: "AuditEntry",
                column: "OccurredAt");

            migrationBuilder.CreateIndex(
                name: "IX_AuditEntry_UserAccountId_OccurredAt",
                schema: "sec",
                table: "AuditEntry",
                columns: new[] { "UserAccountId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "UX_AuditEntryChange_AuditEntryId_FieldName",
                schema: "sec",
                table: "AuditEntryChange",
                columns: new[] { "AuditEntryId", "FieldName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BackgroundJob_ActingAppointmentId",
                schema: "sec",
                table: "BackgroundJob",
                column: "ActingAppointmentId",
                filter: "[ActingAppointmentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_BackgroundJob_CreatedBy_CreatedAt",
                schema: "sec",
                table: "BackgroundJob",
                columns: new[] { "CreatedBy", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_BackgroundJob_ImportBatchId",
                schema: "sec",
                table: "BackgroundJob",
                column: "ImportBatchId");

            migrationBuilder.CreateIndex(
                name: "IX_BackgroundJob_JobType_CreatedAt",
                schema: "sec",
                table: "BackgroundJob",
                columns: new[] { "JobType", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_BackgroundJob_ResultDocumentId",
                schema: "sec",
                table: "BackgroundJob",
                column: "ResultDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_BackgroundJob_Status_CreatedAt",
                schema: "sec",
                table: "BackgroundJob",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "UX_BackgroundJob_DeduplicationKey",
                schema: "sec",
                table: "BackgroundJob",
                column: "DeduplicationKey",
                unique: true,
                filter: "[DeduplicationKey] IS NOT NULL AND [Status] IN (N'Queued', N'Running')");

            migrationBuilder.CreateIndex(
                name: "IX_BackupRun_Kind_StartedAt",
                schema: "sec",
                table: "BackupRun",
                columns: new[] { "Kind", "StartedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_BackupRun_Status_StartedAt",
                schema: "sec",
                table: "BackupRun",
                columns: new[] { "Status", "StartedAt" });

            migrationBuilder.CreateIndex(
                name: "UX_BackupRun_FileName",
                schema: "sec",
                table: "BackupRun",
                column: "FileName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ConfigurationParameter_AuthorityBodyId",
                schema: "sec",
                table: "ConfigurationParameter",
                column: "AuthorityBodyId");

            migrationBuilder.CreateIndex(
                name: "IX_ConfigurationParameter_OwnerRoleId",
                schema: "sec",
                table: "ConfigurationParameter",
                column: "OwnerRoleId");

            migrationBuilder.CreateIndex(
                name: "UX_ConfigurationParameter_Code",
                schema: "sec",
                table: "ConfigurationParameter",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ConfigurationParameterValue_ApprovalRecordId",
                schema: "sec",
                table: "ConfigurationParameterValue",
                column: "ApprovalRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_ConfigurationParameterValue_DepartmentId",
                schema: "sec",
                table: "ConfigurationParameterValue",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "UX_ConfigurationParameterValue_Effective",
                schema: "sec",
                table: "ConfigurationParameterValue",
                columns: new[] { "ConfigurationParameterId", "DepartmentId", "EffectiveFrom" },
                unique: true,
                filter: "[IsCurrent] = 1");

            migrationBuilder.CreateIndex(
                name: "UX_ConfigurationParameterValue_SupersedesId",
                schema: "sec",
                table: "ConfigurationParameterValue",
                column: "SupersedesId",
                unique: true,
                filter: "[SupersedesId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_ConfigurationParameterValue_Version",
                schema: "sec",
                table: "ConfigurationParameterValue",
                columns: new[] { "ConfigurationParameterId", "DepartmentId", "VersionNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Department_Code",
                schema: "aca",
                table: "Department",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Department_IdCode",
                schema: "aca",
                table: "Department",
                column: "IdCode",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Department_Name",
                schema: "aca",
                table: "Department",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_DocumentCategory_Code",
                schema: "sec",
                table: "DocumentCategory",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ImportBatch_ImportType_CreatedAt",
                schema: "sec",
                table: "ImportBatch",
                columns: new[] { "ImportType", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ImportBatch_SourceDocumentId",
                schema: "sec",
                table: "ImportBatch",
                column: "SourceDocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_ImportBatch_Status_CreatedAt",
                schema: "sec",
                table: "ImportBatch",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ImportError_ImportBatchId_RowNo",
                schema: "sec",
                table: "ImportError",
                columns: new[] { "ImportBatchId", "RowNo" });

            migrationBuilder.CreateIndex(
                name: "IX_NoticeVersion_DecidedBy",
                schema: "sec",
                table: "NoticeVersion",
                column: "DecidedBy");

            migrationBuilder.CreateIndex(
                name: "IX_NoticeVersion_DepartmentId_Status",
                schema: "sec",
                table: "NoticeVersion",
                columns: new[] { "DepartmentId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_NoticeVersion_Status_PublishedAt",
                schema: "sec",
                table: "NoticeVersion",
                columns: new[] { "Status", "PublishedAt" });

            migrationBuilder.CreateIndex(
                name: "UX_NoticeVersion_NoticeId_VersionNo",
                schema: "sec",
                table: "NoticeVersion",
                columns: new[] { "NoticeId", "VersionNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_NoticeVersion_Published",
                schema: "sec",
                table: "NoticeVersion",
                column: "NoticeId",
                unique: true,
                filter: "[Status] = N'Published'");

            migrationBuilder.CreateIndex(
                name: "IX_Notification_CreatedAt",
                schema: "sec",
                table: "Notification",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Notification_NotificationEventId",
                schema: "sec",
                table: "Notification",
                column: "NotificationEventId");

            migrationBuilder.CreateIndex(
                name: "IX_Notification_RecipientId_CreatedAt",
                schema: "sec",
                table: "Notification",
                columns: new[] { "RecipientId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_Notification_RecipientId_Unread",
                schema: "sec",
                table: "Notification",
                column: "RecipientId",
                filter: "[ReadAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_Notification_RecipientId_NotificationEventId_EventKey",
                schema: "sec",
                table: "Notification",
                columns: new[] { "RecipientId", "NotificationEventId", "EventKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NotificationDelivery_Queue",
                schema: "sec",
                table: "NotificationDelivery",
                column: "NextAttemptAt",
                filter: "[Status] = N'Queued'");

            migrationBuilder.CreateIndex(
                name: "IX_NotificationDelivery_Status_CreatedAt",
                schema: "sec",
                table: "NotificationDelivery",
                columns: new[] { "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_NotificationDelivery_VerificationTokenId",
                schema: "sec",
                table: "NotificationDelivery",
                column: "VerificationTokenId",
                filter: "[VerificationTokenId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_NotificationDelivery_NotificationId_Channel",
                schema: "sec",
                table: "NotificationDelivery",
                columns: new[] { "NotificationId", "Channel" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_NotificationEvent_Code",
                schema: "sec",
                table: "NotificationEvent",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_NotificationTemplate_NotificationEventId_Channel",
                schema: "sec",
                table: "NotificationTemplate",
                columns: new[] { "NotificationEventId", "Channel" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Permission_Code",
                schema: "sec",
                table: "Permission",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RestoreRun_BackupRunId",
                schema: "sec",
                table: "RestoreRun",
                column: "BackupRunId");

            migrationBuilder.CreateIndex(
                name: "IX_RestoreRun_Purpose_StartedAt",
                schema: "sec",
                table: "RestoreRun",
                columns: new[] { "Purpose", "StartedAt" });

            migrationBuilder.CreateIndex(
                name: "UX_Role_Code",
                schema: "sec",
                table: "Role",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_Role_Name",
                schema: "sec",
                table: "Role",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RolePermission_PermissionId",
                schema: "sec",
                table: "RolePermission",
                column: "PermissionId");

            migrationBuilder.CreateIndex(
                name: "UX_RolePermission_RoleId_PermissionId",
                schema: "sec",
                table: "RolePermission",
                columns: new[] { "RoleId", "PermissionId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SecurityIncident_OccurredAt",
                schema: "sec",
                table: "SecurityIncident",
                column: "OccurredAt");

            migrationBuilder.CreateIndex(
                name: "IX_SecurityIncident_Severity_OccurredAt",
                schema: "sec",
                table: "SecurityIncident",
                columns: new[] { "Severity", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_SecurityIncident_UserAccountId",
                schema: "sec",
                table: "SecurityIncident",
                column: "UserAccountId");

            migrationBuilder.CreateIndex(
                name: "IX_UploadedDocument_DocumentCategoryId_ContentType",
                schema: "sec",
                table: "UploadedDocument",
                columns: new[] { "DocumentCategoryId", "ContentType" });

            migrationBuilder.CreateIndex(
                name: "UX_UploadedDocument_StorageKey",
                schema: "sec",
                table: "UploadedDocument",
                column: "StorageKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserAccount_DisplayName",
                schema: "sec",
                table: "UserAccount",
                column: "DisplayName");

            migrationBuilder.CreateIndex(
                name: "IX_UserAccount_Email",
                schema: "sec",
                table: "UserAccount",
                column: "Email");

            migrationBuilder.CreateIndex(
                name: "IX_UserAccount_ExpiresOn",
                schema: "sec",
                table: "UserAccount",
                column: "ExpiresOn",
                filter: "[ExpiresOn] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_UserAccount_MobileNumber",
                schema: "sec",
                table: "UserAccount",
                column: "MobileNumber");

            migrationBuilder.CreateIndex(
                name: "IX_UserAccount_Status",
                schema: "sec",
                table: "UserAccount",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "UX_UserAccount_UserName",
                schema: "sec",
                table: "UserAccount",
                column: "UserName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UserRole_DepartmentId",
                schema: "sec",
                table: "UserRole",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_UserRole_RoleId_DepartmentId",
                schema: "sec",
                table: "UserRole",
                columns: new[] { "RoleId", "DepartmentId" });

            migrationBuilder.CreateIndex(
                name: "IX_UserRole_UserAccountId",
                schema: "sec",
                table: "UserRole",
                column: "UserAccountId");

            migrationBuilder.CreateIndex(
                name: "UX_UserRole_UserAccountId_RoleId_DepartmentId",
                schema: "sec",
                table: "UserRole",
                columns: new[] { "UserAccountId", "RoleId", "DepartmentId" },
                unique: true,
                filter: "[EndDate] IS NULL AND [RevokedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_VerificationToken_CreatedAt",
                schema: "sec",
                table: "VerificationToken",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_VerificationToken_TokenHash",
                schema: "sec",
                table: "VerificationToken",
                column: "TokenHash",
                filter: "[TokenHash] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_VerificationToken_UserAccountId_Purpose",
                schema: "sec",
                table: "VerificationToken",
                columns: new[] { "UserAccountId", "Purpose" });

            // The audit log is append-only (FR-SEC-07). EF Core cannot generate triggers; the SEC1 design (open point 11)
            // allows this SQL. EXEC keeps each CREATE TRIGGER in its own batch, also in a generated script.
            foreach (var table in new[] { "AuditEntry", "AuditEntryChange" })
            {
                migrationBuilder.Sql($"""
                    EXEC(N'CREATE TRIGGER [sec].[TR_{table}_AppendOnly] ON [sec].[{table}]
                    AFTER UPDATE, DELETE
                    AS
                    BEGIN
                        SET NOCOUNT ON;
                        THROW 51000, ''The audit log is append-only: rows of sec.{table} cannot be changed or deleted.'', 1;
                    END');
                    """);
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AuditEntryChange",
                schema: "sec");

            migrationBuilder.DropTable(
                name: "BackgroundJob",
                schema: "sec");

            migrationBuilder.DropTable(
                name: "ConfigurationParameterValue",
                schema: "sec");

            migrationBuilder.DropTable(
                name: "ImportError",
                schema: "sec");

            migrationBuilder.DropTable(
                name: "NoticeVersion",
                schema: "sec");

            migrationBuilder.DropTable(
                name: "NotificationDelivery",
                schema: "sec");

            migrationBuilder.DropTable(
                name: "NotificationTemplate",
                schema: "sec");

            migrationBuilder.DropTable(
                name: "RestoreRun",
                schema: "sec");

            migrationBuilder.DropTable(
                name: "RolePermission",
                schema: "sec");

            migrationBuilder.DropTable(
                name: "SecurityIncident",
                schema: "sec");

            migrationBuilder.DropTable(
                name: "UserRole",
                schema: "sec");

            migrationBuilder.DropTable(
                name: "AuditEntry",
                schema: "sec");

            migrationBuilder.DropTable(
                name: "ConfigurationParameter",
                schema: "sec");

            migrationBuilder.DropTable(
                name: "ImportBatch",
                schema: "sec");

            migrationBuilder.DropTable(
                name: "Notice",
                schema: "sec");

            migrationBuilder.DropTable(
                name: "Notification",
                schema: "sec");

            migrationBuilder.DropTable(
                name: "VerificationToken",
                schema: "sec");

            migrationBuilder.DropTable(
                name: "BackupRun",
                schema: "sec");

            migrationBuilder.DropTable(
                name: "Permission",
                schema: "sec");

            migrationBuilder.DropTable(
                name: "ActingAppointment",
                schema: "sec");

            migrationBuilder.DropTable(
                name: "NotificationEvent",
                schema: "sec");

            migrationBuilder.DropTable(
                name: "ApprovalRecord",
                schema: "sec");

            migrationBuilder.DropTable(
                name: "Role",
                schema: "sec");

            migrationBuilder.DropTable(
                name: "ApprovalType",
                schema: "sec");

            migrationBuilder.DropTable(
                name: "ApprovingBody",
                schema: "sec");

            migrationBuilder.DropTable(
                name: "Department",
                schema: "aca");

            migrationBuilder.DropTable(
                name: "UploadedDocument",
                schema: "sec");

            migrationBuilder.DropTable(
                name: "DocumentCategoryFileType",
                schema: "sec");

            migrationBuilder.DropTable(
                name: "DocumentCategory",
                schema: "sec");

            migrationBuilder.DropTable(
                name: "UserAccount",
                schema: "sec");
        }
    }
}
