using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CmsBlazor.Database.Cms.Migrations
{
    /// <inheritdoc />
    public partial class FundPaidSalesAndTransactionOnlyCredits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // ── Payments say how they were paid: a snapshot of the method's type, or Fund (an admin's
            //    own Funds -- no payment method at all). Existing payments all had a method. ──
            migrationBuilder.AlterColumn<Guid>(
                name: "PaymentMethodId",
                schema: "cms",
                table: "TransactionPayments",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<string>(
                name: "PaymentType",
                schema: "cms",
                table: "TransactionPayments",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE cms."TransactionPayments" p
                SET "PaymentType" = m."PaymentType"
                FROM cms."PaymentMethods" m
                WHERE m."Id" = p."PaymentMethodId";
                """);

            migrationBuilder.AlterColumn<string>(
                name: "PaymentType",
                schema: "cms",
                table: "TransactionPayments",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(64)",
                oldMaxLength: 64,
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_TransactionPayments_Fund_HasNoMethod",
                schema: "cms",
                table: "TransactionPayments",
                sql: "(\"PaymentType\" = 'Fund') = (\"PaymentMethodId\" IS NULL)");

            // ── Every credit movement is a transaction's. Manual adjustments (ledger rows with no
            //    transaction) are reversed and deleted: each affected consumer's later BalanceAfter
            //    snapshots and current Balance are recomputed without them. Refused outright when an
            //    adjustment's credits were already spent -- without it, some balance would have gone
            //    below zero or below what's held -- since that history can't be reversed truthfully. ──
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT 1
                        FROM (
                            SELECT SUM(CASE WHEN h."TransactionType" = 'Incoming' THEN h."Amount" ELSE -h."Amount" END)
                                       OVER (PARTITION BY h."CreditId" ORDER BY h."CreatedDate", h."Id") AS "RunningBalance"
                            FROM cms."CreditHistories" h
                            WHERE h."TransactionId" IS NOT NULL
                              AND h."CreditId" IN (SELECT "CreditId" FROM cms."CreditHistories" WHERE "TransactionId" IS NULL)
                        ) r
                        WHERE r."RunningBalance" < 0)
                    OR EXISTS (
                        SELECT 1
                        FROM cms."Credits" c
                        WHERE c."Id" IN (SELECT "CreditId" FROM cms."CreditHistories" WHERE "TransactionId" IS NULL)
                          AND c."Reserved" > (
                              SELECT COALESCE(SUM(CASE WHEN h."TransactionType" = 'Incoming' THEN h."Amount" ELSE -h."Amount" END), 0)
                              FROM cms."CreditHistories" h
                              WHERE h."CreditId" = c."Id" AND h."TransactionId" IS NOT NULL))
                    THEN
                        RAISE EXCEPTION 'Some consumers have already spent credits that came from a manual adjustment, so the adjustments cannot be reversed. Resolve those consumers'' credits before applying this migration.';
                    END IF;
                END $$;

                CREATE TEMP TABLE "AdjustedCredits" ON COMMIT DROP AS
                SELECT DISTINCT "CreditId" FROM cms."CreditHistories" WHERE "TransactionId" IS NULL;

                DELETE FROM cms."CreditHistories" WHERE "TransactionId" IS NULL;

                UPDATE cms."CreditHistories" h
                SET "BalanceAfter" = r."RunningBalance"
                FROM (
                    SELECT "Id",
                           SUM(CASE WHEN "TransactionType" = 'Incoming' THEN "Amount" ELSE -"Amount" END)
                               OVER (PARTITION BY "CreditId" ORDER BY "CreatedDate", "Id") AS "RunningBalance"
                    FROM cms."CreditHistories"
                    WHERE "CreditId" IN (SELECT "CreditId" FROM "AdjustedCredits")
                ) r
                WHERE r."Id" = h."Id";

                UPDATE cms."Credits" c
                SET "Balance" = COALESCE((
                        SELECT SUM(CASE WHEN h."TransactionType" = 'Incoming' THEN h."Amount" ELSE -h."Amount" END)
                        FROM cms."CreditHistories" h
                        WHERE h."CreditId" = c."Id"), 0),
                    "ModifiedDate" = now()
                WHERE c."Id" IN (SELECT "CreditId" FROM "AdjustedCredits");
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "TransactionId",
                schema: "cms",
                table: "CreditHistories",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_CreditHistories_Transactions_TransactionId",
                schema: "cms",
                table: "CreditHistories",
                column: "TransactionId",
                principalSchema: "cms",
                principalTable: "Transactions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        // The reversed adjustments are NOT restored. And a Fund payment has no payment method, so
        // going back fails (NOT NULL on PaymentMethodId) while any exists -- deliberately, rather
        // than inventing a method for it.
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CreditHistories_Transactions_TransactionId",
                schema: "cms",
                table: "CreditHistories");

            migrationBuilder.DropCheckConstraint(
                name: "CK_TransactionPayments_Fund_HasNoMethod",
                schema: "cms",
                table: "TransactionPayments");

            migrationBuilder.DropColumn(
                name: "PaymentType",
                schema: "cms",
                table: "TransactionPayments");

            migrationBuilder.AlterColumn<Guid>(
                name: "PaymentMethodId",
                schema: "cms",
                table: "TransactionPayments",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "TransactionId",
                schema: "cms",
                table: "CreditHistories",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");
        }
    }
}
