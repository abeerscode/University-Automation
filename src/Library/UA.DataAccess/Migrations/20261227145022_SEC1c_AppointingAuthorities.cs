using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace UA.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class SEC1c_AppointingAuthorities : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "OfficeRoleId",
                schema: "sec",
                table: "ApprovingBody",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AppointingAuthority",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "100000, 1"),
                    AppointmentKind = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    RoleId = table.Column<int>(type: "int", nullable: false),
                    ApprovingBodyId = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    InForceFrom = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    EndedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppointingAuthority", x => x.Id);
                    table.CheckConstraint("CK_AppointingAuthority_AppointmentKind", "[AppointmentKind] IN (N'Acting', N'Permanent')");
                    table.CheckConstraint("CK_AppointingAuthority_Dates", "(([Status] IN (N'InForce', N'Ended') AND [InForceFrom] IS NOT NULL) OR ([Status] NOT IN (N'InForce', N'Ended') AND [InForceFrom] IS NULL)) AND (([Status] = N'Ended' AND [EndedAt] IS NOT NULL AND [EndedAt] >= [InForceFrom]) OR ([Status] <> N'Ended' AND [EndedAt] IS NULL))");
                    table.CheckConstraint("CK_AppointingAuthority_Status", "[Status] IN (N'Proposed', N'InForce', N'NotAdopted', N'Ended')");
                    table.ForeignKey(
                        name: "FK_AppointingAuthority_ApprovingBody",
                        column: x => x.ApprovingBodyId,
                        principalSchema: "sec",
                        principalTable: "ApprovingBody",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AppointingAuthority_Role",
                        column: x => x.RoleId,
                        principalSchema: "sec",
                        principalTable: "Role",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AppointingAuthority_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AppointingAuthority_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "AppointingAuthorityChange",
                schema: "sec",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AppointingAuthorityId = table.Column<int>(type: "int", nullable: false),
                    ChangeType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    ApprovalRecordId = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    RequestedById = table.Column<int>(type: "int", nullable: false),
                    RequestedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    DecidedById = table.Column<int>(type: "int", nullable: true),
                    DecidedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    DecisionNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppointingAuthorityChange", x => x.Id);
                    table.CheckConstraint("CK_AppointingAuthorityChange_ChangeType", "[ChangeType] IN (N'Add', N'End')");
                    table.CheckConstraint("CK_AppointingAuthorityChange_Decision", "([Status] = N'Pending' AND [DecidedById] IS NULL AND [DecidedAt] IS NULL) OR ([Status] <> N'Pending' AND [DecidedById] IS NOT NULL AND [DecidedAt] IS NOT NULL AND [DecidedAt] >= [RequestedAt])");
                    table.CheckConstraint("CK_AppointingAuthorityChange_NotOwnConfirmation", "[Status] = N'Pending' OR ([Status] IN (N'Confirmed', N'Rejected') AND [DecidedById] <> [RequestedById]) OR ([Status] = N'Withdrawn' AND [DecidedById] = [RequestedById])");
                    table.CheckConstraint("CK_AppointingAuthorityChange_RejectNote", "([Status] <> N'Rejected' OR [DecisionNote] IS NOT NULL) AND ([Status] <> N'Pending' OR [DecisionNote] IS NULL)");
                    table.CheckConstraint("CK_AppointingAuthorityChange_Status", "[Status] IN (N'Pending', N'Confirmed', N'Rejected', N'Withdrawn')");
                    table.ForeignKey(
                        name: "FK_AppointingAuthorityChange_AppointingAuthority",
                        column: x => x.AppointingAuthorityId,
                        principalSchema: "sec",
                        principalTable: "AppointingAuthority",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AppointingAuthorityChange_ApprovalRecord",
                        column: x => x.ApprovalRecordId,
                        principalSchema: "sec",
                        principalTable: "ApprovalRecord",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AppointingAuthorityChange_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AppointingAuthorityChange_UserAccount_DecidedById",
                        column: x => x.DecidedById,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AppointingAuthorityChange_UserAccount_RequestedById",
                        column: x => x.RequestedById,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_AppointingAuthorityChange_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.InsertData(
                schema: "sec",
                table: "AppointingAuthority",
                columns: new[] { "Id", "AppointmentKind", "ApprovingBodyId", "CreatedAt", "CreatedBy", "EndedAt", "InForceFrom", "RoleId", "Status", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 1, "Acting", 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), 13, "InForce", null, null },
                    { 2, "Acting", 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), 11, "InForce", null, null },
                    { 3, "Acting", 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), 15, "InForce", null, null },
                    { 4, "Acting", 3, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), 15, "InForce", null, null },
                    { 5, "Acting", 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), 5, "InForce", null, null },
                    { 6, "Acting", 3, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), 5, "InForce", null, null },
                    { 7, "Permanent", 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), 13, "InForce", null, null },
                    { 8, "Permanent", 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), 11, "InForce", null, null },
                    { 9, "Permanent", 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), 15, "InForce", null, null },
                    { 10, "Permanent", 3, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), 15, "InForce", null, null },
                    { 11, "Permanent", 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), 5, "InForce", null, null },
                    { 12, "Permanent", 3, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), 5, "InForce", null, null },
                    { 13, "Permanent", 1, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), 18, "InForce", null, null },
                    { 14, "Permanent", 3, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), 18, "InForce", null, null }
                });

            migrationBuilder.InsertData(
                schema: "sec",
                table: "ApprovalType",
                columns: new[] { "Id", "Code", "CreatedAt", "CreatedBy", "IsActive", "Name", "UpdatedAt", "UpdatedBy" },
                values: new object[] { 21, "AUTH", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Appointing authority", null, null });

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ApprovingBody",
                keyColumn: "Id",
                keyValue: 1,
                column: "OfficeRoleId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ApprovingBody",
                keyColumn: "Id",
                keyValue: 2,
                column: "OfficeRoleId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ApprovingBody",
                keyColumn: "Id",
                keyValue: 3,
                column: "OfficeRoleId",
                value: 13);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ApprovingBody",
                keyColumn: "Id",
                keyValue: 4,
                column: "OfficeRoleId",
                value: 11);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ApprovingBody",
                keyColumn: "Id",
                keyValue: 5,
                column: "OfficeRoleId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ApprovingBody",
                keyColumn: "Id",
                keyValue: 6,
                column: "OfficeRoleId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ApprovingBody",
                keyColumn: "Id",
                keyValue: 7,
                column: "OfficeRoleId",
                value: 15);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ApprovingBody",
                keyColumn: "Id",
                keyValue: 8,
                column: "OfficeRoleId",
                value: 5);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ApprovingBody",
                keyColumn: "Id",
                keyValue: 9,
                column: "OfficeRoleId",
                value: null);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ApprovingBody",
                keyColumn: "Id",
                keyValue: 10,
                column: "OfficeRoleId",
                value: null);

            migrationBuilder.InsertData(
                schema: "sec",
                table: "Permission",
                columns: new[] { "Id", "Code", "CreatedAt", "CreatedBy", "IsExport", "Name", "UpdatedAt", "UpdatedBy" },
                values: new object[] { 20, "SEC.AppointingAuthority.Manage", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Propose, confirm and withdraw changes to who may order appointments", null, null });

            migrationBuilder.InsertData(
                schema: "sec",
                table: "RolePermission",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "IsAllowed", "PermissionId", "RoleId", "UpdatedAt", "UpdatedBy" },
                values: new object[] { 2018, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 20, 18, null, null });

            migrationBuilder.CreateIndex(
                name: "IX_ApprovingBody_OfficeRoleId",
                schema: "sec",
                table: "ApprovingBody",
                column: "OfficeRoleId");

            migrationBuilder.CreateIndex(
                name: "IX_AppointingAuthority_ApprovingBodyId",
                schema: "sec",
                table: "AppointingAuthority",
                column: "ApprovingBodyId");

            migrationBuilder.CreateIndex(
                name: "IX_AppointingAuthority_RoleId",
                schema: "sec",
                table: "AppointingAuthority",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "UX_AppointingAuthority_AppointmentKind_RoleId_ApprovingBodyId",
                schema: "sec",
                table: "AppointingAuthority",
                columns: new[] { "AppointmentKind", "RoleId", "ApprovingBodyId" },
                unique: true,
                filter: "[Status] IN (N'Proposed', N'InForce')");

            migrationBuilder.CreateIndex(
                name: "IX_AppointingAuthorityChange_AppointingAuthorityId",
                schema: "sec",
                table: "AppointingAuthorityChange",
                column: "AppointingAuthorityId");

            migrationBuilder.CreateIndex(
                name: "IX_AppointingAuthorityChange_ApprovalRecordId",
                schema: "sec",
                table: "AppointingAuthorityChange",
                column: "ApprovalRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_AppointingAuthorityChange_DecidedById",
                schema: "sec",
                table: "AppointingAuthorityChange",
                column: "DecidedById");

            migrationBuilder.CreateIndex(
                name: "IX_AppointingAuthorityChange_RequestedById",
                schema: "sec",
                table: "AppointingAuthorityChange",
                column: "RequestedById");

            migrationBuilder.CreateIndex(
                name: "IX_AppointingAuthorityChange_Status_RequestedAt",
                schema: "sec",
                table: "AppointingAuthorityChange",
                columns: new[] { "Status", "RequestedAt" });

            migrationBuilder.CreateIndex(
                name: "UX_AppointingAuthorityChange_AppointingAuthorityId_Add",
                schema: "sec",
                table: "AppointingAuthorityChange",
                column: "AppointingAuthorityId",
                unique: true,
                filter: "[ChangeType] = N'Add'");

            migrationBuilder.CreateIndex(
                name: "UX_AppointingAuthorityChange_AppointingAuthorityId_End",
                schema: "sec",
                table: "AppointingAuthorityChange",
                column: "AppointingAuthorityId",
                unique: true,
                filter: "[ChangeType] = N'End' AND [Status] = N'Confirmed'");

            migrationBuilder.CreateIndex(
                name: "UX_AppointingAuthorityChange_AppointingAuthorityId_Pending",
                schema: "sec",
                table: "AppointingAuthorityChange",
                column: "AppointingAuthorityId",
                unique: true,
                filter: "[Status] = N'Pending'");

            migrationBuilder.AddForeignKey(
                name: "FK_ApprovingBody_Role_OfficeRoleId",
                schema: "sec",
                table: "ApprovingBody",
                column: "OfficeRoleId",
                principalSchema: "sec",
                principalTable: "Role",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ApprovingBody_Role_OfficeRoleId",
                schema: "sec",
                table: "ApprovingBody");

            migrationBuilder.DropTable(
                name: "AppointingAuthorityChange",
                schema: "sec");

            migrationBuilder.DropTable(
                name: "AppointingAuthority",
                schema: "sec");

            migrationBuilder.DropIndex(
                name: "IX_ApprovingBody_OfficeRoleId",
                schema: "sec",
                table: "ApprovingBody");

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "ApprovalType",
                keyColumn: "Id",
                keyValue: 21);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 2018);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 20);

            migrationBuilder.DropColumn(
                name: "OfficeRoleId",
                schema: "sec",
                table: "ApprovingBody");
        }
    }
}
