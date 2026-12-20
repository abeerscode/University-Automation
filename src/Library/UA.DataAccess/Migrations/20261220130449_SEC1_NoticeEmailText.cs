using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UA.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class SEC1_NoticeEmailText : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                schema: "sec",
                table: "NotificationTemplate",
                keyColumn: "Id",
                keyValue: 482,
                column: "Body",
                value: "Dear {{RecipientName}},\n\n{{NoticeTitle}}\n\n{{NoticeText}}");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                schema: "sec",
                table: "NotificationTemplate",
                keyColumn: "Id",
                keyValue: 482,
                column: "Body",
                value: "Dear {{RecipientName}},\n\n{{NoticeTitle}}");
        }
    }
}
