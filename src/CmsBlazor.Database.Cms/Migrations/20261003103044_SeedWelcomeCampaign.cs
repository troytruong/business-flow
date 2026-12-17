using Microsoft.EntityFrameworkCore.Migrations;
using CoreMigration = CmsBlazor.Core.Utilities.Migration;

#nullable disable

namespace CmsBlazor.Database.Cms.Migrations
{
    /// <summary>
    /// The standing WELCOME campaign: every consumer who registers gets 200 credits once, paid from
    /// the bootstrap admin's AUD budget -- see Core/Sql/Campaigns/create_welcome_campaign.sql.
    /// </summary>
    public partial class SeedWelcomeCampaign : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(CoreMigration.ReadEmbeddedSql("create_welcome_campaign.sql"));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(CoreMigration.ReadEmbeddedSql("drop_welcome_campaign.sql"));
        }
    }
}
