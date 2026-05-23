using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EDAI.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddVoiceInputSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "VoiceInputEnabled",
                table: "Settings",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "VoiceSttEngine",
                table: "Settings",
                type: "TEXT",
                nullable: false,
                defaultValue: "Whisper");

            migrationBuilder.AddColumn<int>(
                name: "VoiceHotkeyModifiers",
                table: "Settings",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "VoiceHotkeyKey",
                table: "Settings",
                type: "TEXT",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "VoiceContextPrompt",
                table: "Settings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VoiceModelOverride",
                table: "Settings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VoiceMicrophoneDevice",
                table: "Settings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "VoiceIncludeStatus",
                table: "Settings",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "VoiceIncludeNavRoute",
                table: "Settings",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "VoiceIncludeMarket",
                table: "Settings",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "VoiceIncludeOutfitting",
                table: "Settings",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "VoiceIncludeShipyard",
                table: "Settings",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "VoiceIncludeShipLocker",
                table: "Settings",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "VoiceIncludeModulesInfo",
                table: "Settings",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "VoiceSessionKeys",
                table: "Settings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VoiceTtsVoiceMode",
                table: "Settings",
                type: "TEXT",
                nullable: false,
                defaultValue: "SystemDefault");

            migrationBuilder.AddColumn<string>(
                name: "VoiceTtsVoiceOverride",
                table: "Settings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "VoiceAudioCuesEnabled",
                table: "Settings",
                type: "INTEGER",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "VoiceMaxRecordingSeconds",
                table: "Settings",
                type: "INTEGER",
                nullable: false,
                defaultValue: 30);

            migrationBuilder.AddColumn<int>(
                name: "VoiceMinRecordingMs",
                table: "Settings",
                type: "INTEGER",
                nullable: false,
                defaultValue: 300);

            migrationBuilder.AddColumn<double>(
                name: "VoiceOverlayOpacity",
                table: "Settings",
                type: "REAL",
                nullable: false,
                defaultValue: 0.85);

            migrationBuilder.AddColumn<double>(
                name: "VoiceOverlayScale",
                table: "Settings",
                type: "REAL",
                nullable: false,
                defaultValue: 1.0);

            migrationBuilder.AddColumn<double>(
                name: "VoiceOverlayLeft",
                table: "Settings",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "VoiceOverlayTop",
                table: "Settings",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VoiceOverlayListeningColor",
                table: "Settings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VoiceOverlayProcessingColor",
                table: "Settings",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "VoiceInputEnabled",         table: "Settings");
            migrationBuilder.DropColumn(name: "VoiceSttEngine",            table: "Settings");
            migrationBuilder.DropColumn(name: "VoiceHotkeyModifiers",      table: "Settings");
            migrationBuilder.DropColumn(name: "VoiceHotkeyKey",            table: "Settings");
            migrationBuilder.DropColumn(name: "VoiceContextPrompt",        table: "Settings");
            migrationBuilder.DropColumn(name: "VoiceModelOverride",        table: "Settings");
            migrationBuilder.DropColumn(name: "VoiceMicrophoneDevice",     table: "Settings");
            migrationBuilder.DropColumn(name: "VoiceIncludeStatus",        table: "Settings");
            migrationBuilder.DropColumn(name: "VoiceIncludeNavRoute",      table: "Settings");
            migrationBuilder.DropColumn(name: "VoiceIncludeMarket",        table: "Settings");
            migrationBuilder.DropColumn(name: "VoiceIncludeOutfitting",    table: "Settings");
            migrationBuilder.DropColumn(name: "VoiceIncludeShipyard",      table: "Settings");
            migrationBuilder.DropColumn(name: "VoiceIncludeShipLocker",    table: "Settings");
            migrationBuilder.DropColumn(name: "VoiceIncludeModulesInfo",   table: "Settings");
            migrationBuilder.DropColumn(name: "VoiceSessionKeys",          table: "Settings");
            migrationBuilder.DropColumn(name: "VoiceTtsVoiceMode",         table: "Settings");
            migrationBuilder.DropColumn(name: "VoiceTtsVoiceOverride",     table: "Settings");
            migrationBuilder.DropColumn(name: "VoiceAudioCuesEnabled",     table: "Settings");
            migrationBuilder.DropColumn(name: "VoiceMaxRecordingSeconds",  table: "Settings");
            migrationBuilder.DropColumn(name: "VoiceMinRecordingMs",       table: "Settings");
            migrationBuilder.DropColumn(name: "VoiceOverlayOpacity",       table: "Settings");
            migrationBuilder.DropColumn(name: "VoiceOverlayScale",         table: "Settings");
            migrationBuilder.DropColumn(name: "VoiceOverlayLeft",          table: "Settings");
            migrationBuilder.DropColumn(name: "VoiceOverlayTop",           table: "Settings");
            migrationBuilder.DropColumn(name: "VoiceOverlayListeningColor",   table: "Settings");
            migrationBuilder.DropColumn(name: "VoiceOverlayProcessingColor",  table: "Settings");
        }
    }
}
