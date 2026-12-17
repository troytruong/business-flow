using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CmsBlazor.Database.Cms.Migrations
{
    /// <summary>
    /// Every product can be paid in several currencies: the currency moves from the product TYPE (one
    /// per type) onto each variant PRICE (one price history per variant per currency). Existing prices
    /// keep the currency their type had, so nothing is repriced; the type keeps only its unit.
    /// </summary>
    public partial class PriceVariantsPerCurrency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CurrencyId",
                schema: "cms",
                table: "VariantPrices",
                type: "uuid",
                nullable: true);

            // Every existing price was an amount of its product type's currency.
            migrationBuilder.Sql("""
                UPDATE cms."VariantPrices" vp
                SET "CurrencyId" = pt."CurrencyId"
                FROM cms."ProductVariants" v
                JOIN cms."Products" p ON p."Id" = v."ProductId"
                JOIN cms."ProductTypes" pt ON pt."Id" = p."ProductTypeId"
                WHERE v."Id" = vp."VariantId";
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "CurrencyId",
                schema: "cms",
                table: "VariantPrices",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.DropIndex(
                name: "IX_VariantPrices_VariantId_Current",
                schema: "cms",
                table: "VariantPrices");

            migrationBuilder.DropIndex(
                name: "IX_VariantPrices_VariantId_EffectiveFrom",
                schema: "cms",
                table: "VariantPrices");

            migrationBuilder.CreateIndex(
                name: "IX_VariantPrices_CurrencyId",
                schema: "cms",
                table: "VariantPrices",
                column: "CurrencyId");

            migrationBuilder.CreateIndex(
                name: "IX_VariantPrices_VariantId_CurrencyId_Current",
                schema: "cms",
                table: "VariantPrices",
                columns: new[] { "VariantId", "CurrencyId" },
                unique: true,
                filter: "\"EffectiveTo\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_VariantPrices_VariantId_CurrencyId_EffectiveFrom",
                schema: "cms",
                table: "VariantPrices",
                columns: new[] { "VariantId", "CurrencyId", "EffectiveFrom" });

            migrationBuilder.AddForeignKey(
                name: "FK_VariantPrices_Currencies_CurrencyId",
                schema: "cms",
                table: "VariantPrices",
                column: "CurrencyId",
                principalSchema: "cms",
                principalTable: "Currencies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.DropForeignKey(
                name: "FK_ProductTypes_Currencies_CurrencyId",
                schema: "cms",
                table: "ProductTypes");

            migrationBuilder.DropIndex(
                name: "IX_ProductTypes_CurrencyId",
                schema: "cms",
                table: "ProductTypes");

            migrationBuilder.DropColumn(
                name: "CurrencyId",
                schema: "cms",
                table: "ProductTypes");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // A type can only go back to ONE currency if its products were never priced in more.
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT 1
                        FROM cms."VariantPrices" vp
                        JOIN cms."ProductVariants" v ON v."Id" = vp."VariantId"
                        JOIN cms."Products" p ON p."Id" = v."ProductId"
                        GROUP BY p."ProductTypeId"
                        HAVING COUNT(DISTINCT vp."CurrencyId") > 1) THEN
                        RAISE EXCEPTION 'Some product types are priced in more than one currency; they can''t go back to a single currency per type.';
                    END IF;
                END $$;
                """);

            migrationBuilder.AddColumn<Guid>(
                name: "CurrencyId",
                schema: "cms",
                table: "ProductTypes",
                type: "uuid",
                nullable: true);

            // The one currency its prices are in; a type with no prices falls back to the internal one.
            migrationBuilder.Sql("""
                UPDATE cms."ProductTypes" pt
                SET "CurrencyId" = COALESCE(
                    (SELECT vp."CurrencyId"
                     FROM cms."VariantPrices" vp
                     JOIN cms."ProductVariants" v ON v."Id" = vp."VariantId"
                     JOIN cms."Products" p ON p."Id" = v."ProductId"
                     WHERE p."ProductTypeId" = pt."Id"
                     LIMIT 1),
                    (SELECT c."Id" FROM cms."Currencies" c WHERE c."IsInternal"));
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "CurrencyId",
                schema: "cms",
                table: "ProductTypes",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductTypes_CurrencyId",
                schema: "cms",
                table: "ProductTypes",
                column: "CurrencyId");

            migrationBuilder.AddForeignKey(
                name: "FK_ProductTypes_Currencies_CurrencyId",
                schema: "cms",
                table: "ProductTypes",
                column: "CurrencyId",
                principalSchema: "cms",
                principalTable: "Currencies",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.DropForeignKey(
                name: "FK_VariantPrices_Currencies_CurrencyId",
                schema: "cms",
                table: "VariantPrices");

            migrationBuilder.DropIndex(
                name: "IX_VariantPrices_CurrencyId",
                schema: "cms",
                table: "VariantPrices");

            migrationBuilder.DropIndex(
                name: "IX_VariantPrices_VariantId_CurrencyId_Current",
                schema: "cms",
                table: "VariantPrices");

            migrationBuilder.DropIndex(
                name: "IX_VariantPrices_VariantId_CurrencyId_EffectiveFrom",
                schema: "cms",
                table: "VariantPrices");

            migrationBuilder.DropColumn(
                name: "CurrencyId",
                schema: "cms",
                table: "VariantPrices");

            migrationBuilder.CreateIndex(
                name: "IX_VariantPrices_VariantId_Current",
                schema: "cms",
                table: "VariantPrices",
                column: "VariantId",
                unique: true,
                filter: "\"EffectiveTo\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_VariantPrices_VariantId_EffectiveFrom",
                schema: "cms",
                table: "VariantPrices",
                columns: new[] { "VariantId", "EffectiveFrom" });
        }
    }
}
