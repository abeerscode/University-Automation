using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UA.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class FIN1_FeeTypeChecks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "CK_FeeType_DueDays",
                schema: "fin",
                table: "FeeType",
                sql: "[DueDays] IS NULL OR [DueDays] BETWEEN 0 AND 365");

            migrationBuilder.AddCheckConstraint(
                name: "CK_FeeType_Lapses",
                schema: "fin",
                table: "FeeType",
                sql: "[LapsesUnpaid] = 0 OR ([ChargeUnit] = N'PerRequest' AND [DueDays] IS NOT NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_FeeType_DueDays",
                schema: "fin",
                table: "FeeType");

            migrationBuilder.DropCheckConstraint(
                name: "CK_FeeType_Lapses",
                schema: "fin",
                table: "FeeType");
        }
    }
}
