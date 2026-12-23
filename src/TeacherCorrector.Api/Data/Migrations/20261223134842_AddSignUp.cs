using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeacherCorrector.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSignUp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AiCharges_AspNetUsers_TeacherId",
                table: "AiCharges");

            migrationBuilder.AddColumn<DateTime>(
                name: "SignedUpUtc",
                table: "AspNetUsers",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "TeacherId",
                table: "AiCharges",
                type: "nvarchar(450)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)");

            migrationBuilder.AddColumn<bool>(
                name: "IsFromCommonBudget",
                table: "AiCharges",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddForeignKey(
                name: "FK_AiCharges_AspNetUsers_TeacherId",
                table: "AiCharges",
                column: "TeacherId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AiCharges_AspNetUsers_TeacherId",
                table: "AiCharges");

            migrationBuilder.DropColumn(
                name: "SignedUpUtc",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "IsFromCommonBudget",
                table: "AiCharges");

            migrationBuilder.AlterColumn<string>(
                name: "TeacherId",
                table: "AiCharges",
                type: "nvarchar(450)",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_AiCharges_AspNetUsers_TeacherId",
                table: "AiCharges",
                column: "TeacherId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
