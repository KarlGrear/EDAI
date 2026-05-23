using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EDAI.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddNotificationOverlaySettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "NotificationOverlayEnabled",
                table: "Settings",
                type: "INTEGER",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<double>(
                name: "NotificationOpacity",
                table: "Settings",
                type: "REAL",
                nullable: false,
                defaultValue: 0.85);

            migrationBuilder.AddColumn<int>(
                name: "NotificationDisplayDuration",
                table: "Settings",
                type: "INTEGER",
                nullable: false,
                defaultValue: 8);

            migrationBuilder.AddColumn<int>(
                name: "NotificationFadeDuration",
                table: "Settings",
                type: "INTEGER",
                nullable: false,
                defaultValue: 600);

            migrationBuilder.AddColumn<int>(
                name: "NotificationMaxStack",
                table: "Settings",
                type: "INTEGER",
                nullable: false,
                defaultValue: 5);

            migrationBuilder.AddColumn<double>(
                name: "NotificationWidth",
                table: "Settings",
                type: "REAL",
                nullable: false,
                defaultValue: 380.0);

            migrationBuilder.AddColumn<double>(
                name: "NotificationOverlayLeft",
                table: "Settings",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "NotificationOverlayTop",
                table: "Settings",
                type: "REAL",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "NotificationScreen",
                table: "Settings",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "NotificationBackground",
                table: "Settings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NotificationTitleColor",
                table: "Settings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NotificationBodyColor",
                table: "Settings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NotificationBorderColor",
                table: "Settings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NotificationAccentLow",
                table: "Settings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NotificationAccentMedium",
                table: "Settings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NotificationAccentHigh",
                table: "Settings",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "NotificationAccentCritical",
                table: "Settings",
                type: "TEXT",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "NotificationOverlayEnabled",  table: "Settings");
            migrationBuilder.DropColumn(name: "NotificationOpacity",          table: "Settings");
            migrationBuilder.DropColumn(name: "NotificationDisplayDuration",  table: "Settings");
            migrationBuilder.DropColumn(name: "NotificationFadeDuration",     table: "Settings");
            migrationBuilder.DropColumn(name: "NotificationMaxStack",         table: "Settings");
            migrationBuilder.DropColumn(name: "NotificationWidth",            table: "Settings");
            migrationBuilder.DropColumn(name: "NotificationOverlayLeft",      table: "Settings");
            migrationBuilder.DropColumn(name: "NotificationOverlayTop",       table: "Settings");
            migrationBuilder.DropColumn(name: "NotificationScreen",           table: "Settings");
            migrationBuilder.DropColumn(name: "NotificationBackground",       table: "Settings");
            migrationBuilder.DropColumn(name: "NotificationTitleColor",       table: "Settings");
            migrationBuilder.DropColumn(name: "NotificationBodyColor",        table: "Settings");
            migrationBuilder.DropColumn(name: "NotificationBorderColor",      table: "Settings");
            migrationBuilder.DropColumn(name: "NotificationAccentLow",        table: "Settings");
            migrationBuilder.DropColumn(name: "NotificationAccentMedium",     table: "Settings");
            migrationBuilder.DropColumn(name: "NotificationAccentHigh",       table: "Settings");
            migrationBuilder.DropColumn(name: "NotificationAccentCritical",   table: "Settings");
        }
    }
}
