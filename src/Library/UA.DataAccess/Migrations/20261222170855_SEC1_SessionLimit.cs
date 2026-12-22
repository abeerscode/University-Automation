using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UA.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class SEC1_SessionLimit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "sec",
                table: "ConfigurationParameter",
                columns: new[] { "Id", "AppliesFrom", "AuthorityBodyId", "Code", "CreatedAt", "CreatedBy", "DataType", "IsPerDepartment", "MaxValue", "MinValue", "Name", "OwnerRoleId", "RequirementId", "Unit", "UpdatedAt", "UpdatedBy" },
                values: new object[] { 42, "Immediately", null, "SEC.SessionLimitHours", new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, "Integer", false, 8m, 1m, "Session limit after the sign-in, also when active", 18, "FR-SEC-01", "hours", null, null });

            migrationBuilder.InsertData(
                schema: "sec",
                table: "ConfigurationParameterValue",
                columns: new[] { "Id", "ApprovalRecordId", "ConfigurationParameterId", "CreatedAt", "CreatedBy", "DepartmentId", "EffectiveFrom", "IsCurrent", "Reason", "SupersedesId", "UpdatedAt", "UpdatedBy", "Value", "VersionNo" },
                values: new object[] { 42, null, 42, new DateTimeOffset(new DateTime(2026, 12, 19, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 6, 0, 0, 0)), null, null, new DateOnly(2000, 1, 1), true, null, null, null, null, "8", 1 });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "sec",
                table: "ConfigurationParameterValue",
                keyColumn: "Id",
                keyValue: 42);

            migrationBuilder.DeleteData(
                schema: "sec",
                table: "ConfigurationParameter",
                keyColumn: "Id",
                keyValue: 42);
        }
    }
}
