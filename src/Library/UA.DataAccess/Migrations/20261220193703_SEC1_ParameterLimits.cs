using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UA.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class SEC1_ParameterLimits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ConfigurationParameter",
                keyColumn: "Id",
                keyValue: 3,
                column: "MinValue",
                value: 1m);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ConfigurationParameter",
                keyColumn: "Id",
                keyValue: 5,
                column: "MinValue",
                value: 1m);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ConfigurationParameter",
                keyColumn: "Id",
                keyValue: 13,
                column: "MaxValue",
                value: 100m);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ConfigurationParameter",
                keyColumn: "Id",
                keyValue: 39,
                columns: new[] { "MaxValue", "MinValue" },
                values: new object[] { 30m, 5m });

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ConfigurationParameter",
                keyColumn: "Id",
                keyValue: 40,
                columns: new[] { "MaxValue", "MinValue" },
                values: new object[] { 10m, 3m });

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ConfigurationParameter",
                keyColumn: "Id",
                keyValue: 41,
                columns: new[] { "MaxValue", "MinValue" },
                values: new object[] { 60m, 5m });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ConfigurationParameter",
                keyColumn: "Id",
                keyValue: 3,
                column: "MinValue",
                value: null);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ConfigurationParameter",
                keyColumn: "Id",
                keyValue: 5,
                column: "MinValue",
                value: null);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ConfigurationParameter",
                keyColumn: "Id",
                keyValue: 13,
                column: "MaxValue",
                value: null);

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ConfigurationParameter",
                keyColumn: "Id",
                keyValue: 39,
                columns: new[] { "MaxValue", "MinValue" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ConfigurationParameter",
                keyColumn: "Id",
                keyValue: 40,
                columns: new[] { "MaxValue", "MinValue" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                schema: "sec",
                table: "ConfigurationParameter",
                keyColumn: "Id",
                keyValue: 41,
                columns: new[] { "MaxValue", "MinValue" },
                values: new object[] { null, null });
        }
    }
}
