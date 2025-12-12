using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ManagerStudentAdmin.Migrations
{
    /// <inheritdoc />
    public partial class AddExamTypeToOnlineTest : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ExamType",
                table: "OnlineTests",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ExamType",
                table: "OnlineTests");
        }
    }
}
