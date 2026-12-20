using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UA.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class SEC1a_ApprovalScopeAndRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ApprovalRecordRoleId",
                schema: "sec",
                table: "UserRole",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "NeedsAuthorization",
                schema: "sec",
                table: "Role",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Scope",
                schema: "sec",
                table: "ApprovalRecord",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ApprovalRecordDepartment",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ApprovalRecordId = table.Column<int>(type: "int", nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApprovalRecordDepartment", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ApprovalRecordDepartment_ApprovalRecord",
                        column: x => x.ApprovalRecordId,
                        principalSchema: "sec",
                        principalTable: "ApprovalRecord",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ApprovalRecordDepartment_Department",
                        column: x => x.DepartmentId,
                        principalSchema: "aca",
                        principalTable: "Department",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ApprovalRecordDepartment_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ApprovalRecordDepartment_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ApprovalRecordRole",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ApprovalRecordId = table.Column<int>(type: "int", nullable: false),
                    UserAccountId = table.Column<int>(type: "int", nullable: false),
                    RoleId = table.Column<int>(type: "int", nullable: false),
                    DepartmentId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApprovalRecordRole", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ApprovalRecordRole_ApprovalRecord",
                        column: x => x.ApprovalRecordId,
                        principalSchema: "sec",
                        principalTable: "ApprovalRecord",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ApprovalRecordRole_Department",
                        column: x => x.DepartmentId,
                        principalSchema: "aca",
                        principalTable: "Department",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ApprovalRecordRole_Role",
                        column: x => x.RoleId,
                        principalSchema: "sec",
                        principalTable: "Role",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ApprovalRecordRole_UserAccount",
                        column: x => x.UserAccountId,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ApprovalRecordRole_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ApprovalRecordRole_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.InsertData(
                schema: "sec",
                table: "ApprovalType",
                columns: new[] { "Id", "Code", "CreatedAt", "CreatedBy", "IsActive", "Name", "UpdatedAt", "UpdatedBy" },
                values: new object[] { 20, "ROLE", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Role assignment", null, null });

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "Role",
                keyColumn: "Id",
                keyValue: 1,
                column: "NeedsAuthorization",
                value: false);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "Role",
                keyColumn: "Id",
                keyValue: 2,
                column: "NeedsAuthorization",
                value: false);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "Role",
                keyColumn: "Id",
                keyValue: 3,
                column: "NeedsAuthorization",
                value: false);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "Role",
                keyColumn: "Id",
                keyValue: 4,
                column: "NeedsAuthorization",
                value: false);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "Role",
                keyColumn: "Id",
                keyValue: 5,
                column: "NeedsAuthorization",
                value: true);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "Role",
                keyColumn: "Id",
                keyValue: 6,
                column: "NeedsAuthorization",
                value: false);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "Role",
                keyColumn: "Id",
                keyValue: 7,
                column: "NeedsAuthorization",
                value: false);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "Role",
                keyColumn: "Id",
                keyValue: 8,
                column: "NeedsAuthorization",
                value: false);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "Role",
                keyColumn: "Id",
                keyValue: 9,
                column: "NeedsAuthorization",
                value: false);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "Role",
                keyColumn: "Id",
                keyValue: 10,
                column: "NeedsAuthorization",
                value: false);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "Role",
                keyColumn: "Id",
                keyValue: 11,
                column: "NeedsAuthorization",
                value: true);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "Role",
                keyColumn: "Id",
                keyValue: 12,
                column: "NeedsAuthorization",
                value: false);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "Role",
                keyColumn: "Id",
                keyValue: 13,
                column: "NeedsAuthorization",
                value: true);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "Role",
                keyColumn: "Id",
                keyValue: 14,
                column: "NeedsAuthorization",
                value: false);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "Role",
                keyColumn: "Id",
                keyValue: 15,
                column: "NeedsAuthorization",
                value: true);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "Role",
                keyColumn: "Id",
                keyValue: 16,
                column: "NeedsAuthorization",
                value: false);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "Role",
                keyColumn: "Id",
                keyValue: 17,
                column: "NeedsAuthorization",
                value: false);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "Role",
                keyColumn: "Id",
                keyValue: 18,
                column: "NeedsAuthorization",
                value: true);

            migrationBuilder.CreateIndex(
                name: "UX_UserRole_ApprovalRecordRoleId",
                schema: "sec",
                table: "UserRole",
                column: "ApprovalRecordRoleId",
                unique: true,
                filter: "[ApprovalRecordRoleId] IS NOT NULL AND [RevokedAt] IS NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ApprovalRecord_Scope",
                schema: "sec",
                table: "ApprovalRecord",
                sql: "[Scope] IN (N'University', N'SelectedDepartments', N'OwnDepartment')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ApprovalRecord_ScopeDepartment",
                schema: "sec",
                table: "ApprovalRecord",
                sql: "[Scope] IS NULL OR ([Scope] = N'OwnDepartment' AND [DepartmentId] IS NOT NULL) OR ([Scope] <> N'OwnDepartment' AND [DepartmentId] IS NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalRecordDepartment_DepartmentId",
                schema: "sec",
                table: "ApprovalRecordDepartment",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "UX_ApprovalRecordDepartment_ApprovalRecordId_DepartmentId",
                schema: "sec",
                table: "ApprovalRecordDepartment",
                columns: new[] { "ApprovalRecordId", "DepartmentId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalRecordRole_DepartmentId",
                schema: "sec",
                table: "ApprovalRecordRole",
                column: "DepartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalRecordRole_RoleId",
                schema: "sec",
                table: "ApprovalRecordRole",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_ApprovalRecordRole_UserAccountId",
                schema: "sec",
                table: "ApprovalRecordRole",
                column: "UserAccountId");

            migrationBuilder.CreateIndex(
                name: "UX_ApprovalRecordRole_ApprovalRecordId_UserAccountId_RoleId_DepartmentId",
                schema: "sec",
                table: "ApprovalRecordRole",
                columns: new[] { "ApprovalRecordId", "UserAccountId", "RoleId", "DepartmentId" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_UserRole_ApprovalRecordRole",
                schema: "sec",
                table: "UserRole",
                column: "ApprovalRecordRoleId",
                principalSchema: "sec",
                principalTable: "ApprovalRecordRole",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_UserRole_ApprovalRecordRole",
                schema: "sec",
                table: "UserRole");

            migrationBuilder.DropTable(
                name: "ApprovalRecordDepartment",
                schema: "sec");

            migrationBuilder.DropTable(
                name: "ApprovalRecordRole",
                schema: "sec");

            migrationBuilder.DropIndex(
                name: "UX_UserRole_ApprovalRecordRoleId",
                schema: "sec",
                table: "UserRole");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ApprovalRecord_Scope",
                schema: "sec",
                table: "ApprovalRecord");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ApprovalRecord_ScopeDepartment",
                schema: "sec",
                table: "ApprovalRecord");

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "ApprovalType",
                keyColumn: "Id",
                keyValue: 20);

            migrationBuilder.DropColumn(
                name: "ApprovalRecordRoleId",
                schema: "sec",
                table: "UserRole");

            migrationBuilder.DropColumn(
                name: "NeedsAuthorization",
                schema: "sec",
                table: "Role");

            migrationBuilder.DropColumn(
                name: "Scope",
                schema: "sec",
                table: "ApprovalRecord");
        }
    }
}
