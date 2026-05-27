using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EDAI.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddConversationHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ConversationHistory",
                columns: table => new
                {
                    Id        = table.Column<int>(type: "INTEGER", nullable: false)
                                     .Annotation("Sqlite:Autoincrement", true),
                    Role      = table.Column<string>(type: "TEXT", nullable: false),
                    Content   = table.Column<string>(type: "TEXT", nullable: false),
                    Timestamp = table.Column<DateTime>(type: "TEXT", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ConversationHistory", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ConversationHistory_Timestamp",
                table: "ConversationHistory",
                column: "Timestamp");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "ConversationHistory");
        }
    }
}
