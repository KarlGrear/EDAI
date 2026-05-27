using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EDAI.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSecondaryWindowPositions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double?>(name: "ThemeWindowLeft",          table: "Settings", type: "REAL", nullable: true);
            migrationBuilder.AddColumn<double?>(name: "ThemeWindowTop",           table: "Settings", type: "REAL", nullable: true);
            migrationBuilder.AddColumn<double>( name: "ThemeWindowWidth",         table: "Settings", type: "REAL", nullable: false, defaultValue: 900.0);
            migrationBuilder.AddColumn<double>( name: "ThemeWindowHeight",        table: "Settings", type: "REAL", nullable: false, defaultValue: 700.0);
            migrationBuilder.AddColumn<double?>(name: "SettingsWindowLeft",       table: "Settings", type: "REAL", nullable: true);
            migrationBuilder.AddColumn<double?>(name: "SettingsWindowTop",        table: "Settings", type: "REAL", nullable: true);
            migrationBuilder.AddColumn<double>( name: "SettingsWindowWidth",      table: "Settings", type: "REAL", nullable: false, defaultValue: 960.0);
            migrationBuilder.AddColumn<double>( name: "SettingsWindowHeight",     table: "Settings", type: "REAL", nullable: false, defaultValue: 840.0);
            migrationBuilder.AddColumn<double?>(name: "HistoryWindowLeft",        table: "Settings", type: "REAL", nullable: true);
            migrationBuilder.AddColumn<double?>(name: "HistoryWindowTop",         table: "Settings", type: "REAL", nullable: true);
            migrationBuilder.AddColumn<double>( name: "HistoryWindowWidth",       table: "Settings", type: "REAL", nullable: false, defaultValue: 700.0);
            migrationBuilder.AddColumn<double>( name: "HistoryWindowHeight",      table: "Settings", type: "REAL", nullable: false, defaultValue: 640.0);
            migrationBuilder.AddColumn<double?>(name: "EventConfigWindowLeft",    table: "Settings", type: "REAL", nullable: true);
            migrationBuilder.AddColumn<double?>(name: "EventConfigWindowTop",     table: "Settings", type: "REAL", nullable: true);
            migrationBuilder.AddColumn<double>( name: "EventConfigWindowWidth",   table: "Settings", type: "REAL", nullable: false, defaultValue: 860.0);
            migrationBuilder.AddColumn<double>( name: "EventConfigWindowHeight",  table: "Settings", type: "REAL", nullable: false, defaultValue: 700.0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "ThemeWindowLeft",         table: "Settings");
            migrationBuilder.DropColumn(name: "ThemeWindowTop",          table: "Settings");
            migrationBuilder.DropColumn(name: "ThemeWindowWidth",        table: "Settings");
            migrationBuilder.DropColumn(name: "ThemeWindowHeight",       table: "Settings");
            migrationBuilder.DropColumn(name: "SettingsWindowLeft",      table: "Settings");
            migrationBuilder.DropColumn(name: "SettingsWindowTop",       table: "Settings");
            migrationBuilder.DropColumn(name: "SettingsWindowWidth",     table: "Settings");
            migrationBuilder.DropColumn(name: "SettingsWindowHeight",    table: "Settings");
            migrationBuilder.DropColumn(name: "HistoryWindowLeft",       table: "Settings");
            migrationBuilder.DropColumn(name: "HistoryWindowTop",        table: "Settings");
            migrationBuilder.DropColumn(name: "HistoryWindowWidth",      table: "Settings");
            migrationBuilder.DropColumn(name: "HistoryWindowHeight",     table: "Settings");
            migrationBuilder.DropColumn(name: "EventConfigWindowLeft",   table: "Settings");
            migrationBuilder.DropColumn(name: "EventConfigWindowTop",    table: "Settings");
            migrationBuilder.DropColumn(name: "EventConfigWindowWidth",  table: "Settings");
            migrationBuilder.DropColumn(name: "EventConfigWindowHeight", table: "Settings");
        }
    }
}
