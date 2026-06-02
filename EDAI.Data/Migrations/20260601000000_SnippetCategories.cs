using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EDAI.Data.Migrations
{
    /// <inheritdoc />
    public partial class SnippetCategories : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CategoryName",
                table: "CodeSnippets",
                type: "TEXT",
                nullable: true);

            // Populate CategoryName from the separator-based grouping:
            // for each snippet find the separator whose SortOrder is the highest one
            // still below this snippet's SortOrder.
            migrationBuilder.Sql(@"
                UPDATE CodeSnippets
                SET CategoryName = (
                    SELECT sep.Name
                    FROM CodeSnippets sep
                    WHERE sep.ItemType = 1
                      AND sep.SortOrder < CodeSnippets.SortOrder
                    ORDER BY sep.SortOrder DESC
                    LIMIT 1
                )
                WHERE ItemType = 0
            ");

            // Delete the old separator rows.
            migrationBuilder.Sql("DELETE FROM CodeSnippets WHERE ItemType = 1");

            migrationBuilder.DropColumn(
                name: "IsExpanded",
                table: "CodeSnippets");

            migrationBuilder.DropColumn(
                name: "ItemType",
                table: "CodeSnippets");

            // Snippet Browser window position
            migrationBuilder.AddColumn<double>(
                name: "SnippetBrowserHeight",
                table: "Settings",
                type: "REAL",
                nullable: false,
                defaultValue: 680.0);
            migrationBuilder.AddColumn<double?>(
                name: "SnippetBrowserLeft",
                table: "Settings",
                type: "REAL",
                nullable: true);
            migrationBuilder.AddColumn<double?>(
                name: "SnippetBrowserTop",
                table: "Settings",
                type: "REAL",
                nullable: true);
            migrationBuilder.AddColumn<double>(
                name: "SnippetBrowserWidth",
                table: "Settings",
                type: "REAL",
                nullable: false,
                defaultValue: 520.0);

            // Snippet Manager window position
            migrationBuilder.AddColumn<double>(
                name: "SnippetManagerHeight",
                table: "Settings",
                type: "REAL",
                nullable: false,
                defaultValue: 700.0);
            migrationBuilder.AddColumn<double?>(
                name: "SnippetManagerLeft",
                table: "Settings",
                type: "REAL",
                nullable: true);
            migrationBuilder.AddColumn<double?>(
                name: "SnippetManagerTop",
                table: "Settings",
                type: "REAL",
                nullable: true);
            migrationBuilder.AddColumn<double>(
                name: "SnippetManagerWidth",
                table: "Settings",
                type: "REAL",
                nullable: false,
                defaultValue: 900.0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsExpanded",
                table: "CodeSnippets",
                type: "INTEGER",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "ItemType",
                table: "CodeSnippets",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.DropColumn(name: "CategoryName", table: "CodeSnippets");

            migrationBuilder.DropColumn(name: "SnippetBrowserHeight", table: "Settings");
            migrationBuilder.DropColumn(name: "SnippetBrowserLeft",   table: "Settings");
            migrationBuilder.DropColumn(name: "SnippetBrowserTop",    table: "Settings");
            migrationBuilder.DropColumn(name: "SnippetBrowserWidth",  table: "Settings");
            migrationBuilder.DropColumn(name: "SnippetManagerHeight", table: "Settings");
            migrationBuilder.DropColumn(name: "SnippetManagerLeft",   table: "Settings");
            migrationBuilder.DropColumn(name: "SnippetManagerTop",    table: "Settings");
            migrationBuilder.DropColumn(name: "SnippetManagerWidth",  table: "Settings");
        }
    }
}
