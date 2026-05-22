using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EDAI.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemoveNavRouteCleared : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Delete response logs first (FK is DeleteBehavior.Restrict).
            migrationBuilder.Sql(
                "DELETE FROM ResponseLogs WHERE EventConfigurationId IN " +
                "(SELECT Id FROM EventConfigurations WHERE PipelineId = '7f3a1b2c-d4e5-4f60-8abc-def012340016')");

            migrationBuilder.Sql(
                "DELETE FROM EventConfigurations WHERE PipelineId = '7f3a1b2c-d4e5-4f60-8abc-def012340016'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Data deletion cannot be reversed.
        }
    }
}
