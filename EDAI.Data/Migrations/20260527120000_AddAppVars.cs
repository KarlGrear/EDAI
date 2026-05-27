using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EDAI.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAppVars : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AppVars",
                columns: table => new
                {
                    Id             = table.Column<int>(type: "INTEGER", nullable: false)
                                          .Annotation("Sqlite:Autoincrement", true),
                    Key            = table.Column<string>(type: "TEXT", nullable: false),
                    ValueEncrypted = table.Column<string>(type: "TEXT", nullable: true),
                    Description    = table.Column<string>(type: "TEXT", nullable: true),
                    IsSecret       = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsSystem       = table.Column<bool>(type: "INTEGER", nullable: false),
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AppVars", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AppVars_Key",
                table: "AppVars",
                column: "Key",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "AppVars");
        }
    }
}
