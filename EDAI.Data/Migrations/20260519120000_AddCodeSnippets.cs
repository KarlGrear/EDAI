using Microsoft.EntityFrameworkCore.Migrations;

namespace EDAI.Data.Migrations;

public partial class AddCodeSnippets : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "CodeSnippets",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Name = table.Column<string>(type: "TEXT", nullable: false, defaultValue: ""),
                Code = table.Column<string>(type: "TEXT", nullable: false, defaultValue: ""),
                SortOrder = table.Column<int>(type: "INTEGER", nullable: false, defaultValue: 0)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CodeSnippets", x => x.Id);
            });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "CodeSnippets");
    }
}
