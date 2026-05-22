using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EDAI.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddEventConfigPipelineFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PipelineId",
                table: "EventConfigurations",
                type: "TEXT",
                nullable: false,
                defaultValueSql: "'00000000-0000-0000-0000-000000000000'");

            migrationBuilder.AddColumn<DateTime>(
                name: "LastModified",
                table: "EventConfigurations",
                type: "TEXT",
                nullable: false,
                defaultValueSql: "'0001-01-01 00:00:00'");

            // Backfill LastModified from UpdatedAt for all existing rows.
            migrationBuilder.Sql("UPDATE EventConfigurations SET LastModified = UpdatedAt");

            // Backfill PipelineId with a unique UUID-shaped value for every existing row.
            // randomblob() returns a fresh random value per row.
            migrationBuilder.Sql(
                "UPDATE EventConfigurations SET PipelineId = " +
                "lower(hex(randomblob(4))) || '-' || lower(hex(randomblob(2))) || '-' || " +
                "lower(hex(randomblob(2))) || '-' || lower(hex(randomblob(2))) || '-' || " +
                "lower(hex(randomblob(6)))");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PipelineId",
                table: "EventConfigurations");

            migrationBuilder.DropColumn(
                name: "LastModified",
                table: "EventConfigurations");
        }
    }
}
