using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EDAI.Data.Migrations
{
    /// <inheritdoc />
    public partial class EnableNotificationOverlayByDefault : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Flip any existing rows that have the default-false value so the
            // overlay is on out of the box for users who have never changed it.
            migrationBuilder.Sql(
                "UPDATE Settings SET NotificationOverlayEnabled = 1 WHERE NotificationOverlayEnabled = 0;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "UPDATE Settings SET NotificationOverlayEnabled = 0;");
        }
    }
}
