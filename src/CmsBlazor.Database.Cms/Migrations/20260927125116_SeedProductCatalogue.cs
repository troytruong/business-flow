using Microsoft.EntityFrameworkCore.Migrations;
using CoreMigration = CmsBlazor.Core.Utilities.Migration;

#nullable disable

namespace CmsBlazor.Database.Cms.Migrations
{
    /// <inheritdoc />
    public partial class SeedProductCatalogue : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(CoreMigration.ReadEmbeddedSql("create_product_catalogue.sql"));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(CoreMigration.ReadEmbeddedSql("drop_product_catalogue.sql"));
        }
    }
}
