using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeacherCorrector.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAiCredits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AiCharges",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TeacherId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    WeekStart = table.Column<DateOnly>(type: "date", nullable: false),
                    MicroEuros = table.Column<long>(type: "bigint", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AiCharges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AiCharges_AspNetUsers_TeacherId",
                        column: x => x.TeacherId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CreditGrants",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TeacherId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    WeekStart = table.Column<DateOnly>(type: "date", nullable: false),
                    Credits = table.Column<int>(type: "int", nullable: false),
                    CreatedUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CreditGrants", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CreditGrants_AspNetUsers_TeacherId",
                        column: x => x.TeacherId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AiCharges_TeacherId",
                table: "AiCharges",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_AiCharges_WeekStart_TeacherId",
                table: "AiCharges",
                columns: new[] { "WeekStart", "TeacherId" });

            migrationBuilder.CreateIndex(
                name: "IX_CreditGrants_TeacherId",
                table: "CreditGrants",
                column: "TeacherId");

            migrationBuilder.CreateIndex(
                name: "IX_CreditGrants_WeekStart_TeacherId",
                table: "CreditGrants",
                columns: new[] { "WeekStart", "TeacherId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AiCharges");

            migrationBuilder.DropTable(
                name: "CreditGrants");
        }
    }
}
