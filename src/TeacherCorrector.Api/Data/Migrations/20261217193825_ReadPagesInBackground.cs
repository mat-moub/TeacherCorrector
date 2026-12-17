using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeacherCorrector.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class ReadPagesInBackground : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ReadAfterUtc",
                table: "SubmissionPages",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReadingAttempts",
                table: "SubmissionPages",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "ReadingStatus",
                table: "SubmissionPages",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                // Written by hand: the pages already received are read too.
                defaultValue: "Pending");

            migrationBuilder.CreateTable(
                name: "PageReadings",
                columns: table => new
                {
                    PageId = table.Column<int>(type: "int", nullable: false),
                    Lines = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PageReadings", x => x.PageId);
                    table.ForeignKey(
                        name: "FK_PageReadings_SubmissionPages_PageId",
                        column: x => x.PageId,
                        principalTable: "SubmissionPages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_SubmissionPages_ReadingStatus_ReadAfterUtc",
                table: "SubmissionPages",
                columns: new[] { "ReadingStatus", "ReadAfterUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PageReadings");

            migrationBuilder.DropIndex(
                name: "IX_SubmissionPages_ReadingStatus_ReadAfterUtc",
                table: "SubmissionPages");

            migrationBuilder.DropColumn(
                name: "ReadAfterUtc",
                table: "SubmissionPages");

            migrationBuilder.DropColumn(
                name: "ReadingAttempts",
                table: "SubmissionPages");

            migrationBuilder.DropColumn(
                name: "ReadingStatus",
                table: "SubmissionPages");
        }
    }
}
