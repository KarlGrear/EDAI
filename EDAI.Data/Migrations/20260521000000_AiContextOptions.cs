using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EDAI.Data.Migrations
{
    /// <inheritdoc />
    public partial class AiContextOptions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AiIncludeStatus",
                table: "EventConfigurations",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "AiIncludeNavRoute",
                table: "EventConfigurations",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "AiIncludeMarket",
                table: "EventConfigurations",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "AiIncludeOutfitting",
                table: "EventConfigurations",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "AiIncludeShipyard",
                table: "EventConfigurations",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "AiIncludeShipLocker",
                table: "EventConfigurations",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "AiIncludeModulesInfo",
                table: "EventConfigurations",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "AiSessionKeys",
                table: "EventConfigurations",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "AiIncludeStatus",       table: "EventConfigurations");
            migrationBuilder.DropColumn(name: "AiIncludeNavRoute",     table: "EventConfigurations");
            migrationBuilder.DropColumn(name: "AiIncludeMarket",       table: "EventConfigurations");
            migrationBuilder.DropColumn(name: "AiIncludeOutfitting",   table: "EventConfigurations");
            migrationBuilder.DropColumn(name: "AiIncludeShipyard",     table: "EventConfigurations");
            migrationBuilder.DropColumn(name: "AiIncludeShipLocker",   table: "EventConfigurations");
            migrationBuilder.DropColumn(name: "AiIncludeModulesInfo",  table: "EventConfigurations");
            migrationBuilder.DropColumn(name: "AiSessionKeys",         table: "EventConfigurations");
        }
    }
}
