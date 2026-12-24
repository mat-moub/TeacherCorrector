using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeacherCorrector.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddOriginalLines : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "OriginalLines",
                table: "PageReadings",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OriginalLines",
                table: "PageReadings");
        }
    }
}
