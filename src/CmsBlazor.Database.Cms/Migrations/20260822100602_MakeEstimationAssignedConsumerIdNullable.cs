using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CmsBlazor.Database.Cms.Migrations
{
    /// <inheritdoc />
    public partial class MakeEstimationAssignedConsumerIdNullable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_EstimationAssignedConsumers_EstimationId_ConsumerId",
                schema: "cms",
                table: "EstimationAssignedConsumers");

            migrationBuilder.AlterColumn<Guid>(
                name: "ConsumerId",
                schema: "cms",
                table: "EstimationAssignedConsumers",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.CreateIndex(
                name: "IX_EstimationAssignedConsumers_EstimationId_ConsumerEmail",
                schema: "cms",
                table: "EstimationAssignedConsumers",
                columns: new[] { "EstimationId", "ConsumerEmail" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_EstimationAssignedConsumers_EstimationId_ConsumerEmail",
                schema: "cms",
                table: "EstimationAssignedConsumers");

            migrationBuilder.AlterColumn<Guid>(
                name: "ConsumerId",
                schema: "cms",
                table: "EstimationAssignedConsumers",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_EstimationAssignedConsumers_EstimationId_ConsumerId",
                schema: "cms",
                table: "EstimationAssignedConsumers",
                columns: new[] { "EstimationId", "ConsumerId" },
                unique: true);
        }
    }
}
