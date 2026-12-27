
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IoTTelemetryLab.Migrations
{
    public partial class AddUsers : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<int>(
                        type: "INTEGER",
                        nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),

                    UserName = table.Column<string>(
                        type: "TEXT",
                        maxLength: 50,
                        nullable: false),

                    PasswordHash = table.Column<string>(
                        type: "TEXT",
                        nullable: false),

                    Role = table.Column<string>(
                        type: "TEXT",
                        maxLength: 20,
                        nullable: false),

                    Scope = table.Column<string>(
                        type: "TEXT",
                        maxLength: 200,
                        nullable: false,
                        defaultValue: "")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Users_UserName",
                table: "Users",
                column: "UserName",
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Users");
        }
    }
}
