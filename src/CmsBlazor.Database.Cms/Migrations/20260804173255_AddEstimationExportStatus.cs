using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CmsBlazor.Database.Cms.Migrations
{
    /// <inheritdoc />
    public partial class AddEstimationExportStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CompletedAt",
                schema: "cms",
                table: "EstimationExports",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ErrorMessage",
                schema: "cms",
                table: "EstimationExports",
                type: "character varying(4000)",
                maxLength: 4000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "StartedAt",
                schema: "cms",
                table: "EstimationExports",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                schema: "cms",
                table: "EstimationExports",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CompletedAt",
                schema: "cms",
                table: "EstimationExports");

            migrationBuilder.DropColumn(
                name: "ErrorMessage",
                schema: "cms",
                table: "EstimationExports");

            migrationBuilder.DropColumn(
                name: "StartedAt",
                schema: "cms",
                table: "EstimationExports");

            migrationBuilder.DropColumn(
                name: "Status",
                schema: "cms",
                table: "EstimationExports");
        }
    }
}
