using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CmsBlazor.Database.Cms.Migrations
{
    /// <inheritdoc />
    public partial class AddNDISSupportBudgetTypeTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SupportBudgetCode",
                schema: "cms",
                table: "NDISSupportCategories",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "NDISSupportBudgetTypes",
                schema: "cms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NDISSupportBudgetTypes", x => x.Id);
                    table.UniqueConstraint("AK_NDISSupportBudgetTypes_Code", x => x.Code);
                });

            migrationBuilder.CreateTable(
                name: "NDISSupportBudgetTypeCategories",
                schema: "cms",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SupportBudgetCode = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    SupportCategoryNumber = table.Column<int>(type: "integer", nullable: false),
                    IsDeleted = table.Column<bool>(type: "boolean", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    DeletedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CreatedBy = table.Column<Guid>(type: "uuid", nullable: true),
                    ModifiedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ModifiedBy = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NDISSupportBudgetTypeCategories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_NDISSupportBudgetTypeCategories_NDISSupportBudgetTypes_Supp~",
                        column: x => x.SupportBudgetCode,
                        principalSchema: "cms",
                        principalTable: "NDISSupportBudgetTypes",
                        principalColumn: "Code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_NDISSupportCategories_SupportBudgetCode",
                schema: "cms",
                table: "NDISSupportCategories",
                column: "SupportBudgetCode");

            migrationBuilder.CreateIndex(
                name: "IX_NDISSupportBudgetTypeCategories_SupportBudgetCode_SupportCa~",
                schema: "cms",
                table: "NDISSupportBudgetTypeCategories",
                columns: new[] { "SupportBudgetCode", "SupportCategoryNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NDISSupportBudgetTypes_Code",
                schema: "cms",
                table: "NDISSupportBudgetTypes",
                column: "Code",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_NDISSupportCategories_NDISSupportBudgetTypes_SupportBudgetC~",
                schema: "cms",
                table: "NDISSupportCategories",
                column: "SupportBudgetCode",
                principalSchema: "cms",
                principalTable: "NDISSupportBudgetTypes",
                principalColumn: "Code",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_NDISSupportCategories_NDISSupportBudgetTypes_SupportBudgetC~",
                schema: "cms",
                table: "NDISSupportCategories");

            migrationBuilder.DropTable(
                name: "NDISSupportBudgetTypeCategories",
                schema: "cms");

            migrationBuilder.DropTable(
                name: "NDISSupportBudgetTypes",
                schema: "cms");

            migrationBuilder.DropIndex(
                name: "IX_NDISSupportCategories_SupportBudgetCode",
                schema: "cms",
                table: "NDISSupportCategories");

            migrationBuilder.DropColumn(
                name: "SupportBudgetCode",
                schema: "cms",
                table: "NDISSupportCategories");
        }
    }
}
