using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CmsBlazor.Database.Cms.Migrations
{
    /// <inheritdoc />
    // Hand-written, NOT the raw `dotnet ef migrations add` scaffold -- the tool can't correlate an
    // old entity/table name with a new one when both the CLR type AND the table name change in the
    // same model diff, so it scaffolds DropTable+CreateTable for all 5 renamed tables, which would
    // silently delete every row in them. This rewrites it as RenameTable/RenameColumn/RenameIndex
    // (plus raw SQL for the two PK-constraint renames, which MigrationBuilder has no typed op for)
    // so existing data survives. Every constraint/index name below is copied verbatim from what
    // `dotnet ef migrations add` itself computed for the target state, just reached via renames
    // instead of drop+recreate.
    public partial class RenameNdisCatalogueTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EstimationSupportItemPrices_SupportItemPrices_LiveSupportIt~",
                schema: "cms",
                table: "EstimationSupportItemPrices");

            migrationBuilder.DropForeignKey(
                name: "FK_SupportItems_RegistrationGroups_RegistrationGroupId",
                schema: "cms",
                table: "SupportItems");

            migrationBuilder.DropForeignKey(
                name: "FK_SupportItems_SupportCategories_SupportCategoryId",
                schema: "cms",
                table: "SupportItems");

            migrationBuilder.DropForeignKey(
                name: "FK_SupportItemPrices_SupportItems_SupportItemId",
                schema: "cms",
                table: "SupportItemPrices");

            migrationBuilder.RenameTable(
                name: "SupportCatalogueImports",
                schema: "cms",
                newName: "NDISSupportCatalogueImports",
                newSchema: "cms");

            migrationBuilder.RenameTable(
                name: "SupportCategories",
                schema: "cms",
                newName: "NDISSupportCategories",
                newSchema: "cms");

            migrationBuilder.RenameTable(
                name: "RegistrationGroups",
                schema: "cms",
                newName: "NDISRegistrationGroups",
                newSchema: "cms");

            migrationBuilder.RenameTable(
                name: "SupportItems",
                schema: "cms",
                newName: "NDISSupportItems",
                newSchema: "cms");

            migrationBuilder.RenameTable(
                name: "SupportItemPrices",
                schema: "cms",
                newName: "NDISSupportItemPrices",
                newSchema: "cms");

            migrationBuilder.RenameColumn(
                name: "RegistrationGroupId",
                schema: "cms",
                table: "NDISSupportItems",
                newName: "NDISRegistrationGroupId");

            migrationBuilder.RenameColumn(
                name: "SupportCategoryId",
                schema: "cms",
                table: "NDISSupportItems",
                newName: "NDISSupportCategoryId");

            migrationBuilder.RenameColumn(
                name: "SupportItemId",
                schema: "cms",
                table: "NDISSupportItemPrices",
                newName: "NDISSupportItemId");

            migrationBuilder.RenameColumn(
                name: "SupportItemId",
                schema: "cms",
                table: "EstimationSupportItemPrices",
                newName: "NDISSupportItemId");

            migrationBuilder.RenameColumn(
                name: "LiveSupportItemPriceId",
                schema: "cms",
                table: "EstimationSupportItemPrices",
                newName: "LiveNDISSupportItemPriceId");

            migrationBuilder.Sql(@"ALTER TABLE ""cms"".""NDISSupportCatalogueImports"" RENAME CONSTRAINT ""PK_SupportCatalogueImports"" TO ""PK_NDISSupportCatalogueImports"";");
            migrationBuilder.Sql(@"ALTER TABLE ""cms"".""NDISSupportCategories"" RENAME CONSTRAINT ""PK_SupportCategories"" TO ""PK_NDISSupportCategories"";");
            migrationBuilder.Sql(@"ALTER TABLE ""cms"".""NDISRegistrationGroups"" RENAME CONSTRAINT ""PK_RegistrationGroups"" TO ""PK_NDISRegistrationGroups"";");
            migrationBuilder.Sql(@"ALTER TABLE ""cms"".""NDISSupportItems"" RENAME CONSTRAINT ""PK_SupportItems"" TO ""PK_NDISSupportItems"";");
            migrationBuilder.Sql(@"ALTER TABLE ""cms"".""NDISSupportItemPrices"" RENAME CONSTRAINT ""PK_SupportItemPrices"" TO ""PK_NDISSupportItemPrices"";");

            migrationBuilder.RenameIndex(
                name: "IX_SupportCatalogueImports_BlobName",
                schema: "cms",
                table: "NDISSupportCatalogueImports",
                newName: "IX_NDISSupportCatalogueImports_BlobName");

            migrationBuilder.RenameIndex(
                name: "IX_SupportCategories_SupportCategoryNumber",
                schema: "cms",
                table: "NDISSupportCategories",
                newName: "IX_NDISSupportCategories_SupportCategoryNumber");

            migrationBuilder.RenameIndex(
                name: "IX_RegistrationGroups_RegistrationGroupNumber",
                schema: "cms",
                table: "NDISRegistrationGroups",
                newName: "IX_NDISRegistrationGroups_RegistrationGroupNumber");

            migrationBuilder.RenameIndex(
                name: "IX_SupportItems_RegistrationGroupId",
                schema: "cms",
                table: "NDISSupportItems",
                newName: "IX_NDISSupportItems_NDISRegistrationGroupId");

            migrationBuilder.RenameIndex(
                name: "IX_SupportItems_SupportCategoryId",
                schema: "cms",
                table: "NDISSupportItems",
                newName: "IX_NDISSupportItems_NDISSupportCategoryId");

            migrationBuilder.RenameIndex(
                name: "IX_SupportItems_SupportItemNumber",
                schema: "cms",
                table: "NDISSupportItems",
                newName: "IX_NDISSupportItems_SupportItemNumber");

            migrationBuilder.RenameIndex(
                name: "IX_SupportItemPrices_SupportItemId_Jurisdiction",
                schema: "cms",
                table: "NDISSupportItemPrices",
                newName: "IX_NDISSupportItemPrices_NDISSupportItemId_Jurisdiction");

            migrationBuilder.RenameIndex(
                name: "IX_EstimationSupportItemPrices_LiveSupportItemPriceId",
                schema: "cms",
                table: "EstimationSupportItemPrices",
                newName: "IX_EstimationSupportItemPrices_LiveNDISSupportItemPriceId");

            migrationBuilder.AddForeignKey(
                name: "FK_NDISSupportItems_NDISRegistrationGroups_NDISRegistrationGro~",
                schema: "cms",
                table: "NDISSupportItems",
                column: "NDISRegistrationGroupId",
                principalSchema: "cms",
                principalTable: "NDISRegistrationGroups",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_NDISSupportItems_NDISSupportCategories_NDISSupportCategoryId",
                schema: "cms",
                table: "NDISSupportItems",
                column: "NDISSupportCategoryId",
                principalSchema: "cms",
                principalTable: "NDISSupportCategories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_NDISSupportItemPrices_NDISSupportItems_NDISSupportItemId",
                schema: "cms",
                table: "NDISSupportItemPrices",
                column: "NDISSupportItemId",
                principalSchema: "cms",
                principalTable: "NDISSupportItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_EstimationSupportItemPrices_NDISSupportItemPrices_LiveNDISS~",
                schema: "cms",
                table: "EstimationSupportItemPrices",
                column: "LiveNDISSupportItemPriceId",
                principalSchema: "cms",
                principalTable: "NDISSupportItemPrices",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_EstimationSupportItemPrices_NDISSupportItemPrices_LiveNDISS~",
                schema: "cms",
                table: "EstimationSupportItemPrices");

            migrationBuilder.DropForeignKey(
                name: "FK_NDISSupportItems_NDISRegistrationGroups_NDISRegistrationGro~",
                schema: "cms",
                table: "NDISSupportItems");

            migrationBuilder.DropForeignKey(
                name: "FK_NDISSupportItems_NDISSupportCategories_NDISSupportCategoryId",
                schema: "cms",
                table: "NDISSupportItems");

            migrationBuilder.DropForeignKey(
                name: "FK_NDISSupportItemPrices_NDISSupportItems_NDISSupportItemId",
                schema: "cms",
                table: "NDISSupportItemPrices");

            migrationBuilder.RenameIndex(
                name: "IX_NDISSupportCatalogueImports_BlobName",
                schema: "cms",
                table: "NDISSupportCatalogueImports",
                newName: "IX_SupportCatalogueImports_BlobName");

            migrationBuilder.RenameIndex(
                name: "IX_NDISSupportCategories_SupportCategoryNumber",
                schema: "cms",
                table: "NDISSupportCategories",
                newName: "IX_SupportCategories_SupportCategoryNumber");

            migrationBuilder.RenameIndex(
                name: "IX_NDISRegistrationGroups_RegistrationGroupNumber",
                schema: "cms",
                table: "NDISRegistrationGroups",
                newName: "IX_RegistrationGroups_RegistrationGroupNumber");

            migrationBuilder.RenameIndex(
                name: "IX_NDISSupportItems_NDISRegistrationGroupId",
                schema: "cms",
                table: "NDISSupportItems",
                newName: "IX_SupportItems_RegistrationGroupId");

            migrationBuilder.RenameIndex(
                name: "IX_NDISSupportItems_NDISSupportCategoryId",
                schema: "cms",
                table: "NDISSupportItems",
                newName: "IX_SupportItems_SupportCategoryId");

            migrationBuilder.RenameIndex(
                name: "IX_NDISSupportItems_SupportItemNumber",
                schema: "cms",
                table: "NDISSupportItems",
                newName: "IX_SupportItems_SupportItemNumber");

            migrationBuilder.RenameIndex(
                name: "IX_NDISSupportItemPrices_NDISSupportItemId_Jurisdiction",
                schema: "cms",
                table: "NDISSupportItemPrices",
                newName: "IX_SupportItemPrices_SupportItemId_Jurisdiction");

            migrationBuilder.RenameIndex(
                name: "IX_EstimationSupportItemPrices_LiveNDISSupportItemPriceId",
                schema: "cms",
                table: "EstimationSupportItemPrices",
                newName: "IX_EstimationSupportItemPrices_LiveSupportItemPriceId");

            migrationBuilder.Sql(@"ALTER TABLE ""cms"".""NDISSupportCatalogueImports"" RENAME CONSTRAINT ""PK_NDISSupportCatalogueImports"" TO ""PK_SupportCatalogueImports"";");
            migrationBuilder.Sql(@"ALTER TABLE ""cms"".""NDISSupportCategories"" RENAME CONSTRAINT ""PK_NDISSupportCategories"" TO ""PK_SupportCategories"";");
            migrationBuilder.Sql(@"ALTER TABLE ""cms"".""NDISRegistrationGroups"" RENAME CONSTRAINT ""PK_NDISRegistrationGroups"" TO ""PK_RegistrationGroups"";");
            migrationBuilder.Sql(@"ALTER TABLE ""cms"".""NDISSupportItems"" RENAME CONSTRAINT ""PK_NDISSupportItems"" TO ""PK_SupportItems"";");
            migrationBuilder.Sql(@"ALTER TABLE ""cms"".""NDISSupportItemPrices"" RENAME CONSTRAINT ""PK_NDISSupportItemPrices"" TO ""PK_SupportItemPrices"";");

            migrationBuilder.RenameColumn(
                name: "LiveNDISSupportItemPriceId",
                schema: "cms",
                table: "EstimationSupportItemPrices",
                newName: "LiveSupportItemPriceId");

            migrationBuilder.RenameColumn(
                name: "NDISSupportItemId",
                schema: "cms",
                table: "EstimationSupportItemPrices",
                newName: "SupportItemId");

            migrationBuilder.RenameColumn(
                name: "NDISSupportItemId",
                schema: "cms",
                table: "NDISSupportItemPrices",
                newName: "SupportItemId");

            migrationBuilder.RenameColumn(
                name: "NDISSupportCategoryId",
                schema: "cms",
                table: "NDISSupportItems",
                newName: "SupportCategoryId");

            migrationBuilder.RenameColumn(
                name: "NDISRegistrationGroupId",
                schema: "cms",
                table: "NDISSupportItems",
                newName: "RegistrationGroupId");

            migrationBuilder.RenameTable(
                name: "NDISSupportItemPrices",
                schema: "cms",
                newName: "SupportItemPrices",
                newSchema: "cms");

            migrationBuilder.RenameTable(
                name: "NDISSupportItems",
                schema: "cms",
                newName: "SupportItems",
                newSchema: "cms");

            migrationBuilder.RenameTable(
                name: "NDISRegistrationGroups",
                schema: "cms",
                newName: "RegistrationGroups",
                newSchema: "cms");

            migrationBuilder.RenameTable(
                name: "NDISSupportCategories",
                schema: "cms",
                newName: "SupportCategories",
                newSchema: "cms");

            migrationBuilder.RenameTable(
                name: "NDISSupportCatalogueImports",
                schema: "cms",
                newName: "SupportCatalogueImports",
                newSchema: "cms");

            migrationBuilder.AddForeignKey(
                name: "FK_SupportItemPrices_SupportItems_SupportItemId",
                schema: "cms",
                table: "SupportItemPrices",
                column: "SupportItemId",
                principalSchema: "cms",
                principalTable: "SupportItems",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_SupportItems_RegistrationGroups_RegistrationGroupId",
                schema: "cms",
                table: "SupportItems",
                column: "RegistrationGroupId",
                principalSchema: "cms",
                principalTable: "RegistrationGroups",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SupportItems_SupportCategories_SupportCategoryId",
                schema: "cms",
                table: "SupportItems",
                column: "SupportCategoryId",
                principalSchema: "cms",
                principalTable: "SupportCategories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_EstimationSupportItemPrices_SupportItemPrices_LiveSupportIt~",
                schema: "cms",
                table: "EstimationSupportItemPrices",
                column: "LiveSupportItemPriceId",
                principalSchema: "cms",
                principalTable: "SupportItemPrices",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
