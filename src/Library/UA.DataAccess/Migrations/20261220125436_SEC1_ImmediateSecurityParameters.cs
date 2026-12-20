using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UA.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class SEC1_ImmediateSecurityParameters : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ConfigurationParameter",
                keyColumn: "Id",
                keyValue: 39,
                column: "AppliesFrom",
                value: "Immediately");

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ConfigurationParameter",
                keyColumn: "Id",
                keyValue: 40,
                column: "AppliesFrom",
                value: "Immediately");

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ConfigurationParameter",
                keyColumn: "Id",
                keyValue: 41,
                column: "AppliesFrom",
                value: "Immediately");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ConfigurationParameter",
                keyColumn: "Id",
                keyValue: 39,
                column: "AppliesFrom",
                value: "NextSemester");

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ConfigurationParameter",
                keyColumn: "Id",
                keyValue: 40,
                column: "AppliesFrom",
                value: "NextSemester");

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ConfigurationParameter",
                keyColumn: "Id",
                keyValue: 41,
                column: "AppliesFrom",
                value: "NextSemester");
        }
    }
}
