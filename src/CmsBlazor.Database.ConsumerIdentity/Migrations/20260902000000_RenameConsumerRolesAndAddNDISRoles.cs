using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CmsBlazor.Database.ConsumerIdentity.Migrations
{
    /// <inheritdoc />
    public partial class RenameConsumerRolesAndAddNDISRoles : Migration
    {
        private static readonly Guid NDISParticipantRoleId = new("00000000-0000-0000-0000-000000000001");
        private static readonly Guid NDISProviderRoleId = new("00000000-0000-0000-0000-000000000003");
        private static readonly Guid NDISSupportCoordinatorRoleId = new("00000000-0000-0000-0000-000000000004");
        private static readonly DateTime SeedDate = new(2026, 9, 2, 0, 0, 0, DateTimeKind.Utc);

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Same row SeedConsumerRoles originally seeded as "NormalConsumer" -- renamed in place
            // (same Id, so every existing AspNetUserRoles membership carries over unchanged) rather
            // than seeding a new row and migrating memberships across.
            migrationBuilder.UpdateData(
                schema: "consumer",
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: NDISParticipantRoleId,
                columns: new[] { "Name", "NormalizedName" },
                values: new object[] { "NDISParticipant", "NDISPARTICIPANT" });

            migrationBuilder.InsertData(
                schema: "consumer",
                table: "AspNetRoles",
                columns: new[] { "Id", "CreatedDate", "IsDeleted", "Name", "NormalizedName" },
                values: new object[,]
                {
                    { NDISProviderRoleId, SeedDate, false, "NDISProvider", "NDISPROVIDER" },
                    { NDISSupportCoordinatorRoleId, SeedDate, false, "NDISSupportCoordinator", "NDISSUPPORTCOORDINATOR" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "consumer",
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValues: new object[] { NDISProviderRoleId, NDISSupportCoordinatorRoleId });

            migrationBuilder.UpdateData(
                schema: "consumer",
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: NDISParticipantRoleId,
                columns: new[] { "Name", "NormalizedName" },
                values: new object[] { "NormalConsumer", "NORMALCONSUMER" });
        }
    }
}
