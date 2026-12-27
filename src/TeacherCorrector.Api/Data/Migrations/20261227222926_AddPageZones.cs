using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeacherCorrector.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPageZones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FoundZones",
                table: "PageReadings",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Zones",
                table: "PageReadings",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FoundZones",
                table: "PageReadings");

            migrationBuilder.DropColumn(
                name: "Zones",
                table: "PageReadings");
        }
    }
}
