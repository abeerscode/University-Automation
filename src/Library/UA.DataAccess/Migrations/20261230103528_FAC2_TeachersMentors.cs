using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace UA.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class FAC2_TeachersMentors : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MentorAssignment",
                schema: "fac",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SectionId = table.Column<int>(type: "int", nullable: false),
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
                    table.PrimaryKey("PK_MentorAssignment", x => x.Id);
                    table.CheckConstraint("CK_MentorAssignment_Ended", "([EndedAt] IS NULL AND [EndReason] IS NULL) OR ([EndedAt] IS NOT NULL AND [EndReason] IS NOT NULL AND [EndedAt] >= [AssignedAt])");
                    table.ForeignKey(
                        name: "FK_MentorAssignment_Faculty",
                        column: x => x.FacultyId,
                        principalSchema: "fac",
                        principalTable: "Faculty",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MentorAssignment_Section",
                        column: x => x.SectionId,
                        principalSchema: "aca",
                        principalTable: "Section",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MentorAssignment_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_MentorAssignment_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "OfferingTeacher",
                schema: "fac",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OfferingId = table.Column<int>(type: "int", nullable: false),
                    FacultyId = table.Column<int>(type: "int", nullable: false),
                    ReplacesId = table.Column<int>(type: "int", nullable: true),
                    ApprovalRecordId = table.Column<int>(type: "int", nullable: true),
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
                    table.PrimaryKey("PK_OfferingTeacher", x => x.Id);
                    table.UniqueConstraint("AK_OfferingTeacher_Id_OfferingId", x => new { x.Id, x.OfferingId });
                    table.CheckConstraint("CK_OfferingTeacher_Ended", "([EndedAt] IS NULL AND [EndReason] IS NULL) OR ([EndedAt] IS NOT NULL AND [EndReason] IS NOT NULL AND [EndedAt] >= [AssignedAt])");
                    table.CheckConstraint("CK_OfferingTeacher_Replaces", "[ReplacesId] IS NULL OR [ReplacesId] <> [Id]");
                    table.ForeignKey(
                        name: "FK_OfferingTeacher_ApprovalRecord",
                        column: x => x.ApprovalRecordId,
                        principalSchema: "sec",
                        principalTable: "ApprovalRecord",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_OfferingTeacher_Faculty",
                        column: x => x.FacultyId,
                        principalSchema: "fac",
                        principalTable: "Faculty",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_OfferingTeacher_Offering",
                        column: x => x.OfferingId,
                        principalSchema: "aca",
                        principalTable: "Offering",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_OfferingTeacher_OfferingTeacher",
                        columns: x => new { x.ReplacesId, x.OfferingId },
                        principalSchema: "fac",
                        principalTable: "OfferingTeacher",
                        principalColumns: new[] { "Id", "OfferingId" });
                    table.ForeignKey(
                        name: "FK_OfferingTeacher_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_OfferingTeacher_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "OfferingTeacherDuty",
                schema: "fac",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OfferingTeacherId = table.Column<int>(type: "int", nullable: false),
                    OfferingId = table.Column<int>(type: "int", nullable: false),
                    ComponentType = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    PaperPart = table.Column<string>(type: "nvarchar(1)", maxLength: 1, nullable: true),
                    AssignedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    EndedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: false),
                    CreatedBy = table.Column<int>(type: "int", nullable: true),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset(0)", precision: 0, nullable: true),
                    UpdatedBy = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OfferingTeacherDuty", x => x.Id);
                    table.CheckConstraint("CK_OfferingTeacherDuty_ComponentType", "[ComponentType] IN (N'ContinuousAssessment', N'SemesterFinal', N'LabPerformance', N'FinalLabTest', N'VivaVoce', N'Report', N'Presentation')");
                    table.CheckConstraint("CK_OfferingTeacherDuty_Ended", "[EndedAt] IS NULL OR [EndedAt] >= [AssignedAt]");
                    table.CheckConstraint("CK_OfferingTeacherDuty_PaperPart", "([ComponentType] = N'SemesterFinal' AND [PaperPart] IS NOT NULL AND [PaperPart] IN (N'A', N'B')) OR ([ComponentType] <> N'SemesterFinal' AND [PaperPart] IS NULL)");
                    table.ForeignKey(
                        name: "FK_OfferingTeacherDuty_OfferingTeacher",
                        columns: x => new { x.OfferingTeacherId, x.OfferingId },
                        principalSchema: "fac",
                        principalTable: "OfferingTeacher",
                        principalColumns: new[] { "Id", "OfferingId" });
                    table.ForeignKey(
                        name: "FK_OfferingTeacherDuty_UserAccount_CreatedBy",
                        column: x => x.CreatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_OfferingTeacherDuty_UserAccount_UpdatedBy",
                        column: x => x.UpdatedBy,
                        principalSchema: "sec",
                        principalTable: "UserAccount",
                        principalColumn: "Id");
                });

            migrationBuilder.InsertData(
                schema: "sec",
                table: "Permission",
                columns: new[] { "Id", "Code", "CreatedAt", "CreatedBy", "IsExport", "Name", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 206, "FAC.OfferingTeacher.Manage", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Assign teachers to offerings", null, null },
                    { 207, "FAC.Mentor.Manage", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "Assign mentors to sections", null, null },
                    { 208, "FAC.OwnOffering.View", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "See the own offerings and class lists", null, null },
                    { 209, "FAC.OwnSection.View", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "See the section that one mentors", null, null },
                    { 210, "FAC.Load.View", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, false, "See the teaching load", null, null },
                    { 211, "FAC.Load.Export", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, "Export the teaching load", null, null }
                });

            migrationBuilder.InsertData(
                schema: "sec",
                table: "RolePermission",
                columns: new[] { "Id", "CreatedAt", "CreatedBy", "IsAllowed", "PermissionId", "RoleId", "UpdatedAt", "UpdatedBy" },
                values: new object[,]
                {
                    { 20605, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 206, 5, null, null },
                    { 20606, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 206, 6, null, null },
                    { 20705, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 207, 5, null, null },
                    { 20706, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 207, 6, null, null },
                    { 20803, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 208, 3, null, null },
                    { 20904, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 209, 4, null, null },
                    { 21005, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 210, 5, null, null },
                    { 21006, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 210, 6, null, null },
                    { 21013, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 210, 13, null, null },
                    { 21105, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 211, 5, null, null },
                    { 21113, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, true, 211, 13, null, null }
                });

            migrationBuilder.CreateIndex(
                name: "IX_MentorAssignment_FacultyId_EndedAt",
                schema: "fac",
                table: "MentorAssignment",
                columns: new[] { "FacultyId", "EndedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_MentorAssignment_SectionId_AssignedAt",
                schema: "fac",
                table: "MentorAssignment",
                columns: new[] { "SectionId", "AssignedAt" });

            migrationBuilder.CreateIndex(
                name: "UX_MentorAssignment_SectionId_Current",
                schema: "fac",
                table: "MentorAssignment",
                column: "SectionId",
                unique: true,
                filter: "[EndedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_OfferingTeacher_ApprovalRecordId",
                schema: "fac",
                table: "OfferingTeacher",
                column: "ApprovalRecordId");

            migrationBuilder.CreateIndex(
                name: "IX_OfferingTeacher_FacultyId_EndedAt",
                schema: "fac",
                table: "OfferingTeacher",
                columns: new[] { "FacultyId", "EndedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_OfferingTeacher_OfferingId",
                schema: "fac",
                table: "OfferingTeacher",
                column: "OfferingId");

            migrationBuilder.CreateIndex(
                name: "UX_OfferingTeacher_Id_OfferingId",
                schema: "fac",
                table: "OfferingTeacher",
                columns: new[] { "Id", "OfferingId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_OfferingTeacher_OfferingId_FacultyId_Current",
                schema: "fac",
                table: "OfferingTeacher",
                columns: new[] { "OfferingId", "FacultyId" },
                unique: true,
                filter: "[EndedAt] IS NULL");

            migrationBuilder.CreateIndex(
                name: "UX_OfferingTeacher_ReplacesId_OfferingId",
                schema: "fac",
                table: "OfferingTeacher",
                columns: new[] { "ReplacesId", "OfferingId" },
                unique: true,
                filter: "[ReplacesId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_OfferingTeacherDuty_OfferingTeacherId_OfferingId",
                schema: "fac",
                table: "OfferingTeacherDuty",
                columns: new[] { "OfferingTeacherId", "OfferingId" });

            migrationBuilder.CreateIndex(
                name: "UX_OfferingTeacherDuty_OfferingId_ComponentType_PaperPart_Current",
                schema: "fac",
                table: "OfferingTeacherDuty",
                columns: new[] { "OfferingId", "ComponentType", "PaperPart" },
                unique: true,
                filter: "[EndedAt] IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MentorAssignment",
                schema: "fac");

            migrationBuilder.DropTable(
                name: "OfferingTeacherDuty",
                schema: "fac");

            migrationBuilder.DropTable(
                name: "OfferingTeacher",
                schema: "fac");

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 20605);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 20606);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 20705);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 20706);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 20803);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 20904);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 21005);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 21006);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 21013);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 21105);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "RolePermission",
                keyColumn: "Id",
                keyValue: 21113);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 206);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 207);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 208);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 209);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 210);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "Permission",
                keyColumn: "Id",
                keyValue: 211);
        }
    }
}
