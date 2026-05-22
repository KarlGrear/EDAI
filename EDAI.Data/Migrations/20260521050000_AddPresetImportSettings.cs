using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EDAI.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddPresetImportSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "PresetAutoImportEnabled",
                table: "Settings",
                type: "INTEGER",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "PresetNewConfigBehavior",
                table: "Settings",
                type: "TEXT",
                nullable: false,
                defaultValue: "Prompt");

            migrationBuilder.AddColumn<string>(
                name: "PresetUpdatedConfigBehavior",
                table: "Settings",
                type: "TEXT",
                nullable: false,
                defaultValue: "Prompt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PresetAutoImportEnabled",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "PresetNewConfigBehavior",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "PresetUpdatedConfigBehavior",
                table: "Settings");
        }
    }
}
