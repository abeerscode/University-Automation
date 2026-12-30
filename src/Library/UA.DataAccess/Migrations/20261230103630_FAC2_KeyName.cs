using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UA.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class FAC2_KeyName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UX_OfferingTeacher_Id_OfferingId",
                schema: "fac",
                table: "OfferingTeacher");

            // EF Core generates "drop the key and add it again", which SQL Server refuses while foreign keys use it.
            // Renaming the index of a unique constraint renames the constraint as well.
            migrationBuilder.RenameIndex(
                name: "AK_OfferingTeacher_Id_OfferingId",
                schema: "fac",
                table: "OfferingTeacher",
                newName: "UX_OfferingTeacher_Id_OfferingId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameIndex(
                name: "UX_OfferingTeacher_Id_OfferingId",
                schema: "fac",
                table: "OfferingTeacher",
                newName: "AK_OfferingTeacher_Id_OfferingId");

            migrationBuilder.CreateIndex(
                name: "UX_OfferingTeacher_Id_OfferingId",
                schema: "fac",
                table: "OfferingTeacher",
                columns: new[] { "Id", "OfferingId" },
                unique: true);
        }
    }
}
