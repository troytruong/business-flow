using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CmsBlazor.Database.ConsumerIdentity.Migrations
{
    /// <inheritdoc />
    public partial class AddConsumerConsentInteractionDate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Distinct from CreatedDate (when the row was written) even though today's only writer
            // (PublicSiteAuthController.Register) always sets both to the same instant -- backfill
            // rows that pre-date this migration from their own CreatedDate, the closest available
            // approximation of when that consumer actually made the choice.
            migrationBuilder.AddColumn<DateTime>(
                name: "InteractionDate",
                schema: "consumer",
                table: "ConsumerConsents",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, DateTimeKind.Utc));

            migrationBuilder.Sql(
                """
                UPDATE consumer."ConsumerConsents" SET "InteractionDate" = "CreatedDate";
                """);

            migrationBuilder.AddColumn<DateTime>(
                name: "InteractionDate",
                schema: "consumer",
                table: "ConsumerAdminContactConsentHistories",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, DateTimeKind.Utc));

            migrationBuilder.Sql(
                """
                UPDATE consumer."ConsumerAdminContactConsentHistories" SET "InteractionDate" = "CreatedDate";
                """);

            migrationBuilder.AddColumn<DateTime>(
                name: "InteractionDate",
                schema: "consumer",
                table: "ConsumerPrivacyPolicyConsentHistories",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, DateTimeKind.Utc));

            migrationBuilder.Sql(
                """
                UPDATE consumer."ConsumerPrivacyPolicyConsentHistories" SET "InteractionDate" = "CreatedDate";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "InteractionDate",
                schema: "consumer",
                table: "ConsumerConsents");

            migrationBuilder.DropColumn(
                name: "InteractionDate",
                schema: "consumer",
                table: "ConsumerAdminContactConsentHistories");

            migrationBuilder.DropColumn(
                name: "InteractionDate",
                schema: "consumer",
                table: "ConsumerPrivacyPolicyConsentHistories");
        }
    }
}
