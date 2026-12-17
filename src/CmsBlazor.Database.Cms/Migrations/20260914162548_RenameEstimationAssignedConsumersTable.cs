using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CmsBlazor.Database.Cms.Migrations
{
    /// <inheritdoc />
    public partial class RenameEstimationAssignedConsumersTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EstimationAssignedConsumers_Estimations_EstimationId",
                schema: "cms",
                table: "EstimationAssignedConsumers");

            migrationBuilder.DropPrimaryKey(
                name: "PK_EstimationAssignedConsumers",
                schema: "cms",
                table: "EstimationAssignedConsumers");

            migrationBuilder.RenameTable(
                name: "EstimationAssignedConsumers",
                schema: "cms",
                newName: "EstimationSharedConsumers",
                newSchema: "cms");

            migrationBuilder.RenameIndex(
                name: "IX_EstimationAssignedConsumers_InviteToken",
                schema: "cms",
                table: "EstimationSharedConsumers",
                newName: "IX_EstimationSharedConsumers_InviteToken");

            migrationBuilder.RenameIndex(
                name: "IX_EstimationAssignedConsumers_EstimationId_ConsumerEmail",
                schema: "cms",
                table: "EstimationSharedConsumers",
                newName: "IX_EstimationSharedConsumers_EstimationId_ConsumerEmail");

            migrationBuilder.AddPrimaryKey(
                name: "PK_EstimationSharedConsumers",
                schema: "cms",
                table: "EstimationSharedConsumers",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_EstimationSharedConsumers_Estimations_EstimationId",
                schema: "cms",
                table: "EstimationSharedConsumers",
                column: "EstimationId",
                principalSchema: "cms",
                principalTable: "Estimations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EstimationSharedConsumers_Estimations_EstimationId",
                schema: "cms",
                table: "EstimationSharedConsumers");

            migrationBuilder.DropPrimaryKey(
                name: "PK_EstimationSharedConsumers",
                schema: "cms",
                table: "EstimationSharedConsumers");

            migrationBuilder.RenameTable(
                name: "EstimationSharedConsumers",
                schema: "cms",
                newName: "EstimationAssignedConsumers",
                newSchema: "cms");

            migrationBuilder.RenameIndex(
                name: "IX_EstimationSharedConsumers_InviteToken",
                schema: "cms",
                table: "EstimationAssignedConsumers",
                newName: "IX_EstimationAssignedConsumers_InviteToken");

            migrationBuilder.RenameIndex(
                name: "IX_EstimationSharedConsumers_EstimationId_ConsumerEmail",
                schema: "cms",
                table: "EstimationAssignedConsumers",
                newName: "IX_EstimationAssignedConsumers_EstimationId_ConsumerEmail");

            migrationBuilder.AddPrimaryKey(
                name: "PK_EstimationAssignedConsumers",
                schema: "cms",
                table: "EstimationAssignedConsumers",
                column: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_EstimationAssignedConsumers_Estimations_EstimationId",
                schema: "cms",
                table: "EstimationAssignedConsumers",
                column: "EstimationId",
                principalSchema: "cms",
                principalTable: "Estimations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
