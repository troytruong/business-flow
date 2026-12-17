using Microsoft.EntityFrameworkCore.Migrations;
using CoreMigration = CmsBlazor.Core.Utilities.Migration;

#nullable disable

namespace CmsBlazor.Database.BackOfficeIdentity.Migrations
{
    /// <inheritdoc />
    public partial class AddChangedTrackingProcedure : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(CoreMigration.ReadEmbeddedSql("create_changed_tracking.sql", "backoffice"));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(CoreMigration.ReadEmbeddedSql("drop_create_changed_tracking.sql", "backoffice"));
        }
    }
}
