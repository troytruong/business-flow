using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CmsBlazor.Database.ConsumerIdentity.Migrations
{
    /// <inheritdoc />
    public partial class RemoveLeadConsumer : Migration
    {
        private static readonly Guid NormalConsumerRoleId = new("00000000-0000-0000-0000-000000000001");
        private static readonly Guid LeadConsumerRoleId = new("00000000-0000-0000-0000-000000000002");
        private static readonly DateTime SeedDate = new(2026, 8, 15, 0, 0, 0, DateTimeKind.Utc);

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "LeadConsumerRequests",
                schema: "consumer");

            // Back-fill NormalConsumer onto anyone who only held LeadConsumer before that role row
            // is deleted below -- otherwise the cascade delete on AspNetUserRoles (RoleId FK) would
            // leave them with zero roles instead of falling back to the default.
            migrationBuilder.Sql($@"
                INSERT INTO consumer.""AspNetUserRoles"" (""UserId"", ""RoleId"")
                SELECT ur.""UserId"", '{NormalConsumerRoleId}'
                FROM consumer.""AspNetUserRoles"" ur
                WHERE ur.""RoleId"" = '{LeadConsumerRoleId}'
                  AND NOT EXISTS (
                      SELECT 1 FROM consumer.""AspNetUserRoles"" ur2
                      WHERE ur2.""UserId"" = ur.""UserId"" AND ur2.""RoleId"" = '{NormalConsumerRoleId}'
                  );
            ");

            // Cascades onto AspNetUserRoles (RoleId FK, DeleteBehavior.Cascade) so every remaining
            // LeadConsumer membership row is removed along with the role itself.
            migrationBuilder.DeleteData(
                schema: "consumer",
                table: "AspNetRoles",
                keyColumn: "Id",
                keyValue: LeadConsumerRoleId);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "consumer",
                table: "AspNetRoles",
                columns: new[] { "Id", "CreatedDate", "IsDeleted", "Name", "NormalizedName" },
                values: new object[] { LeadConsumerRoleId, SeedDate, false, "LeadConsumer", "LEADCONSUMER" });

            migrationBuilder.CreateTable(
                name: "LeadConsumerRequests",
                schema: "consumer",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ConsumerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConsumerFullName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    ConsumerEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ReviewedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReviewedByUserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ReviewNote = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ReviewedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeadConsumerRequests", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_LeadConsumerRequests_ConsumerId",
                schema: "consumer",
                table: "LeadConsumerRequests",
                column: "ConsumerId");

            migrationBuilder.CreateIndex(
                name: "IX_LeadConsumerRequests_Status",
                schema: "consumer",
                table: "LeadConsumerRequests",
                column: "Status");
        }
    }
}
