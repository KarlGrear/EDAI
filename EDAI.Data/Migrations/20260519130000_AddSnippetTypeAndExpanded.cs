using Microsoft.EntityFrameworkCore.Migrations;

namespace EDAI.Data.Migrations;

public partial class AddSnippetTypeAndExpanded : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "ItemType",
            table: "CodeSnippets",
            type: "INTEGER",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.AddColumn<bool>(
            name: "IsExpanded",
            table: "CodeSnippets",
            type: "INTEGER",
            nullable: false,
            defaultValue: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "ItemType", table: "CodeSnippets");
        migrationBuilder.DropColumn(name: "IsExpanded", table: "CodeSnippets");
    }
}
