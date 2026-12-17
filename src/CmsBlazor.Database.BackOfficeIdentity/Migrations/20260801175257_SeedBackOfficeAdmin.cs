using Microsoft.EntityFrameworkCore.Migrations;
using CoreMigration = CmsBlazor.Core.Utilities.Migration;

#nullable disable

namespace CmsBlazor.Database.BackOfficeIdentity.Migrations
{
    /// <inheritdoc />
    public partial class SeedBackOfficeAdmin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(CoreMigration.ReadEmbeddedSql("create_backoffice_admin.sql"));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(CoreMigration.ReadEmbeddedSql("drop_backoffice_admin.sql"));
        }
    }
}
