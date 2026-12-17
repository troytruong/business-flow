using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CmsBlazor.Database.Cms.Migrations
{
    /// <inheritdoc />
    public partial class MakeBudgetCurrenciesRemovable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt",
                schema: "cms",
                table: "Budgets",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DeletedBy",
                schema: "cms",
                table: "Budgets",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                schema: "cms",
                table: "Budgets",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Budgets_Removed_IsEmpty",
                schema: "cms",
                table: "Budgets",
                sql: "NOT \"IsDeleted\" OR (\"Balance\" = 0 AND \"Reserved\" = 0)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Budgets_Removed_IsEmpty",
                schema: "cms",
                table: "Budgets");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                schema: "cms",
                table: "Budgets");

            migrationBuilder.DropColumn(
                name: "DeletedBy",
                schema: "cms",
                table: "Budgets");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                schema: "cms",
                table: "Budgets");
        }
    }
}
