using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EDAI.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddVoiceTriggers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TriggerType",
                table: "EventConfigurations",
                type: "TEXT",
                nullable: false,
                defaultValue: "JournalEvent");

            migrationBuilder.AddColumn<string>(
                name: "VoiceTriggerPatterns",
                table: "EventConfigurations",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VoiceTriggerPatternMode",
                table: "EventConfigurations",
                type: "TEXT",
                nullable: false,
                defaultValue: "Simple");

            migrationBuilder.AddColumn<int>(
                name: "ConversationHistoryMaxTurns",
                table: "Settings",
                type: "INTEGER",
                nullable: false,
                defaultValue: 20);

            migrationBuilder.AddColumn<int>(
                name: "ConversationHistoryMaxAgeHours",
                table: "Settings",
                type: "INTEGER",
                nullable: false,
                defaultValue: 2);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "TriggerType",             table: "EventConfigurations");
            migrationBuilder.DropColumn(name: "VoiceTriggerPatterns",    table: "EventConfigurations");
            migrationBuilder.DropColumn(name: "VoiceTriggerPatternMode", table: "EventConfigurations");
            migrationBuilder.DropColumn(name: "ConversationHistoryMaxTurns",    table: "Settings");
            migrationBuilder.DropColumn(name: "ConversationHistoryMaxAgeHours", table: "Settings");
        }
    }
}
