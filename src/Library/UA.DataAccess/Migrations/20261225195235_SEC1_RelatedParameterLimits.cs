using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UA.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class SEC1_RelatedParameterLimits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ConfigurationParameter",
                keyColumn: "Id",
                keyValue: 1,
                column: "MinValue",
                value: 1m);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ConfigurationParameter",
                keyColumn: "Id",
                keyValue: 11,
                column: "Name",
                value: "Last registration day, counted from the start of teaching");

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ConfigurationParameter",
                keyColumn: "Id",
                keyValue: 27,
                columns: new[] { "MaxValue", "MinValue", "Unit" },
                values: new object[] { 3m, 2m, "working days" });

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ConfigurationParameter",
                keyColumn: "Id",
                keyValue: 28,
                columns: new[] { "MaxValue", "MinValue", "Unit" },
                values: new object[] { 3m, 2m, "working days" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ConfigurationParameter",
                keyColumn: "Id",
                keyValue: 1,
                column: "MinValue",
                value: null);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ConfigurationParameter",
                keyColumn: "Id",
                keyValue: 11,
                column: "Name",
                value: "Last registration day, counted from the start of the semester");

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ConfigurationParameter",
                keyColumn: "Id",
                keyValue: 27,
                columns: new[] { "MaxValue", "MinValue", "Unit" },
                values: new object[] { null, null, "days" });

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ConfigurationParameter",
                keyColumn: "Id",
                keyValue: 28,
                columns: new[] { "MaxValue", "MinValue", "Unit" },
                values: new object[] { null, null, "days" });
        }
    }
}
