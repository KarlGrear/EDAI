using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EDAI.Data.Migrations
{
    /// <inheritdoc />
    public partial class RenameEventConfigWindowColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(name: "EventConfigWindowLeft",   table: "Settings", newName: "EventConfigSelectionWindowLeft");
            migrationBuilder.RenameColumn(name: "EventConfigWindowTop",    table: "Settings", newName: "EventConfigSelectionWindowTop");
            migrationBuilder.RenameColumn(name: "EventConfigWindowWidth",  table: "Settings", newName: "EventConfigSelectionWindowWidth");
            migrationBuilder.RenameColumn(name: "EventConfigWindowHeight", table: "Settings", newName: "EventConfigSelectionWindowHeight");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(name: "EventConfigSelectionWindowLeft",   table: "Settings", newName: "EventConfigWindowLeft");
            migrationBuilder.RenameColumn(name: "EventConfigSelectionWindowTop",    table: "Settings", newName: "EventConfigWindowTop");
            migrationBuilder.RenameColumn(name: "EventConfigSelectionWindowWidth",  table: "Settings", newName: "EventConfigWindowWidth");
            migrationBuilder.RenameColumn(name: "EventConfigSelectionWindowHeight", table: "Settings", newName: "EventConfigWindowHeight");
        }
    }
}
