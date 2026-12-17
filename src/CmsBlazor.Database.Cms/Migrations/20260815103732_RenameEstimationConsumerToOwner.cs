using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CmsBlazor.Database.Cms.Migrations
{
    /// <inheritdoc />
    public partial class RenameEstimationConsumerToOwner : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ConsumerId",
                schema: "cms",
                table: "Estimations",
                newName: "OwnerId");

            migrationBuilder.RenameColumn(
                name: "ConsumerFullName",
                schema: "cms",
                table: "Estimations",
                newName: "OwnerFullName");

            migrationBuilder.RenameColumn(
                name: "ConsumerEmail",
                schema: "cms",
                table: "Estimations",
                newName: "OwnerEmail");

            migrationBuilder.RenameIndex(
                name: "IX_Estimations_ConsumerId",
                schema: "cms",
                table: "Estimations",
                newName: "IX_Estimations_OwnerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "OwnerId",
                schema: "cms",
                table: "Estimations",
                newName: "ConsumerId");

            migrationBuilder.RenameColumn(
                name: "OwnerFullName",
                schema: "cms",
                table: "Estimations",
                newName: "ConsumerFullName");

            migrationBuilder.RenameColumn(
                name: "OwnerEmail",
                schema: "cms",
                table: "Estimations",
                newName: "ConsumerEmail");

            migrationBuilder.RenameIndex(
                name: "IX_Estimations_OwnerId",
                schema: "cms",
                table: "Estimations",
                newName: "IX_Estimations_ConsumerId");
        }
    }
}
