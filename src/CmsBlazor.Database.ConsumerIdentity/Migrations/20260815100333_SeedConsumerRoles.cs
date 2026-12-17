using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CmsBlazor.Database.ConsumerIdentity.Migrations
{
    /// <inheritdoc />
    public partial class SeedConsumerRoles : Migration
    {
        private static readonly Guid NormalConsumerRoleId = new("00000000-0000-0000-0000-000000000001");
        private static readonly Guid LeadConsumerRoleId = new("00000000-0000-0000-0000-000000000002");
        private static readonly DateTime SeedDate = new(2026, 8, 15, 0, 0, 0, DateTimeKind.Utc);

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Every consumer ends up with exactly one of these two roles -- NormalConsumer by
            // default (self-registration and BackOffice-created accounts alike), LeadConsumer only
            // via a BackOffice admin's explicit promotion. Fixed Ids so re-running this migration's
            // Down/Up is symmetric; ConsumerRoles.PremiumConsumer is intentionally not seeded here --
            // it predates this feature and nothing assigns or checks it.
            migrationBuilder.InsertData(
                schema: "consumer",
                table: "AspNetRoles",
                columns: new[] { "Id", "CreatedDate", "IsDeleted", "Name", "NormalizedName" },
                values: new object[,]
                {
                    { NormalConsumerRoleId, SeedDate, false, "NormalConsumer", "NORMALCONSUMER" },
                    { LeadConsumerRoleId, SeedDate, false, "LeadConsumer", "LEADCONSUMER" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "consumer",
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValues: new object[] { NormalConsumerRoleId, LeadConsumerRoleId });
        }
    }
}
