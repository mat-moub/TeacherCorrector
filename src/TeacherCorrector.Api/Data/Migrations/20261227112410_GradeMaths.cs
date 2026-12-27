using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeacherCorrector.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class GradeMaths : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Dictation",
                table: "CopyGradings",
                newName: "Details");

            migrationBuilder.AddColumn<bool>(
                name: "AreStarsOptional",
                table: "Assignments",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AreStarsOptional",
                table: "Assignments");

            migrationBuilder.RenameColumn(
                name: "Details",
                table: "CopyGradings",
                newName: "Dictation");
        }
    }
}
