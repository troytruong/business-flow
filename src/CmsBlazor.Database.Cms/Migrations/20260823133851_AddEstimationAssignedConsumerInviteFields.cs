using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CmsBlazor.Database.Cms.Migrations
{
    /// <inheritdoc />
    public partial class AddEstimationAssignedConsumerInviteFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "InviteToken",
                schema: "cms",
                table: "EstimationAssignedConsumers",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "InvitedDate",
                schema: "cms",
                table: "EstimationAssignedConsumers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_EstimationAssignedConsumers_InviteToken",
                schema: "cms",
                table: "EstimationAssignedConsumers",
                column: "InviteToken",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_EstimationAssignedConsumers_InviteToken",
                schema: "cms",
                table: "EstimationAssignedConsumers");

            migrationBuilder.DropColumn(
                name: "InviteToken",
                schema: "cms",
                table: "EstimationAssignedConsumers");

            migrationBuilder.DropColumn(
                name: "InvitedDate",
                schema: "cms",
                table: "EstimationAssignedConsumers");
        }
    }
}
