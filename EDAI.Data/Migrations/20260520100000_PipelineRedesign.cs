using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EDAI.Data.Migrations
{
    /// <inheritdoc />
    public partial class PipelineRedesign : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Drop removed columns
            migrationBuilder.DropColumn(name: "AnnounceCondition",       table: "EventConfigurations");
            migrationBuilder.DropColumn(name: "AnnounceConditionScript", table: "EventConfigurations");
            migrationBuilder.DropColumn(name: "AnnounceFields",          table: "EventConfigurations");
            migrationBuilder.DropColumn(name: "DisplayCondition",        table: "EventConfigurations");
            migrationBuilder.DropColumn(name: "DisplayConditionScript",  table: "EventConfigurations");
            migrationBuilder.DropColumn(name: "DisplayFields",           table: "EventConfigurations");
            migrationBuilder.DropColumn(name: "ExpectedResultsSchema",   table: "EventConfigurations");
            migrationBuilder.DropColumn(name: "SecondaryEvents",         table: "EventConfigurations");
            migrationBuilder.DropColumn(name: "SecondaryWaitTimeMs",     table: "EventConfigurations");
            migrationBuilder.DropColumn(name: "SendToAi",                table: "EventConfigurations");
            migrationBuilder.DropColumn(name: "TriggerCondition",        table: "EventConfigurations");
            migrationBuilder.DropColumn(name: "TriggeringEvents",        table: "EventConfigurations");

            // Add single trigger event (replaces TriggeringEvents JSON array)
            migrationBuilder.AddColumn<string>(
                name: "TriggerEvent",
                table: "EventConfigurations",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            // Add per-config TTS voice override columns
            migrationBuilder.AddColumn<string>(
                name: "TtsVoiceMode",
                table: "EventConfigurations",
                type: "TEXT",
                nullable: false,
                defaultValue: "SystemDefault");

            migrationBuilder.AddColumn<string>(
                name: "TtsVoiceOverride",
                table: "EventConfigurations",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TtsRateBase",
                table: "EventConfigurations",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TtsRateVariability",
                table: "EventConfigurations",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TtsPitchBase",
                table: "EventConfigurations",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TtsPitchVariability",
                table: "EventConfigurations",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "TriggerEvent",      table: "EventConfigurations");
            migrationBuilder.DropColumn(name: "TtsVoiceMode",      table: "EventConfigurations");
            migrationBuilder.DropColumn(name: "TtsVoiceOverride",  table: "EventConfigurations");
            migrationBuilder.DropColumn(name: "TtsRateBase",       table: "EventConfigurations");
            migrationBuilder.DropColumn(name: "TtsRateVariability", table: "EventConfigurations");
            migrationBuilder.DropColumn(name: "TtsPitchBase",      table: "EventConfigurations");
            migrationBuilder.DropColumn(name: "TtsPitchVariability", table: "EventConfigurations");

            migrationBuilder.AddColumn<string>(name: "AnnounceCondition",       table: "EventConfigurations", type: "TEXT", nullable: true);
            migrationBuilder.AddColumn<string>(name: "AnnounceConditionScript", table: "EventConfigurations", type: "TEXT", nullable: true);
            migrationBuilder.AddColumn<string>(name: "AnnounceFields",          table: "EventConfigurations", type: "TEXT", nullable: false, defaultValue: "[]");
            migrationBuilder.AddColumn<string>(name: "DisplayCondition",        table: "EventConfigurations", type: "TEXT", nullable: true);
            migrationBuilder.AddColumn<string>(name: "DisplayConditionScript",  table: "EventConfigurations", type: "TEXT", nullable: true);
            migrationBuilder.AddColumn<string>(name: "DisplayFields",           table: "EventConfigurations", type: "TEXT", nullable: false, defaultValue: "[]");
            migrationBuilder.AddColumn<string>(name: "ExpectedResultsSchema",   table: "EventConfigurations", type: "TEXT", nullable: true);
            migrationBuilder.AddColumn<string>(name: "SecondaryEvents",         table: "EventConfigurations", type: "TEXT", nullable: false, defaultValue: "[]");
            migrationBuilder.AddColumn<int>(   name: "SecondaryWaitTimeMs",     table: "EventConfigurations", type: "INTEGER", nullable: false, defaultValue: 1000);
            migrationBuilder.AddColumn<bool>(  name: "SendToAi",                table: "EventConfigurations", type: "INTEGER", nullable: false, defaultValue: true);
            migrationBuilder.AddColumn<string>(name: "TriggerCondition",        table: "EventConfigurations", type: "TEXT", nullable: true);
            migrationBuilder.AddColumn<string>(name: "TriggeringEvents",        table: "EventConfigurations", type: "TEXT", nullable: false, defaultValue: "[]");
        }
    }
}
