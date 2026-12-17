using Microsoft.EntityFrameworkCore.Migrations;
using CoreMigration = CmsBlazor.Core.Utilities.Migration;

#nullable disable

namespace CmsBlazor.Database.Cms.Migrations
{
    /// <inheritdoc />
    public partial class SeedBackOfficeAdminFund : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(CoreMigration.ReadEmbeddedSql("create_backoffice_admin_fund.sql"));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(CoreMigration.ReadEmbeddedSql("drop_backoffice_admin_fund.sql"));
        }
    }
}
