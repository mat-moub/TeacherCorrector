using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeacherCorrector.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSchools : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SchoolId",
                table: "AspNetUsers",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Schools",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    JoinCode = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    HeadId = table.Column<string>(type: "nvarchar(450)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Schools", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Schools_AspNetUsers_HeadId",
                        column: x => x.HeadId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUsers_SchoolId",
                table: "AspNetUsers",
                column: "SchoolId");

            migrationBuilder.CreateIndex(
                name: "IX_Schools_HeadId",
                table: "Schools",
                column: "HeadId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Schools_JoinCode",
                table: "Schools",
                column: "JoinCode",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_AspNetUsers_Schools_SchoolId",
                table: "AspNetUsers",
                column: "SchoolId",
                principalTable: "Schools",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            // Until now the administrator saw every class: a first school, which they head, brings the existing accounts together so that nobody
            // loses anything. Its code is drawn by the database: written here, it would open the school to whoever reads the source.
            migrationBuilder.Sql("""
                DECLARE @characters char(27) = 'BCDFGHJKMNPQRSTVWXZ23456789', @code nvarchar(9) = N'';
                WHILE LEN(@code) < 9
                    SET @code += CASE LEN(@code) WHEN 4 THEN '-' ELSE SUBSTRING(@characters, CAST(CRYPT_GEN_RANDOM(3) AS int) % 27 + 1, 1) END;

                INSERT INTO Schools (Name, JoinCode, HeadId)
                SELECT TOP 1 N'École principale', @code, u.Id
                FROM AspNetUsers u
                INNER JOIN AspNetUserRoles ur ON ur.UserId = u.Id
                INNER JOIN AspNetRoles r ON r.Id = ur.RoleId
                WHERE r.NormalizedName = N'ADMINISTRATOR'
                ORDER BY u.IsActive DESC, u.Id;

                UPDATE AspNetUsers SET SchoolId = (SELECT TOP 1 Id FROM Schools);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AspNetUsers_Schools_SchoolId",
                table: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "Schools");

            migrationBuilder.DropIndex(
                name: "IX_AspNetUsers_SchoolId",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "SchoolId",
                table: "AspNetUsers");
        }
    }
}
