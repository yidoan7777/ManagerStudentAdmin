using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ManagerStudentAdmin.Migrations
{
    /// <inheritdoc />
    public partial class AddGPAToStudent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "GPA",
                table: "Students",
                type: "decimal(3,2)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "GPA",
                table: "Students");
        }
    }
}
