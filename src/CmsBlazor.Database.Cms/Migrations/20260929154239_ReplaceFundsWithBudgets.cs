using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CmsBlazor.Database.Cms.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceFundsWithBudgets : Migration
    {
        /// <inheritdoc />
        // Funds become BUDGETS: money in real currencies (AUD, USD -- never credits), a separate
        // balance per currency, and only ever grown by the owner's own deposit. Tables and constraints
        // are RENAMED, so no data is lost:
        // - every existing fund balance moves 1:1 into the currency the Credit product is sold in
        //   (credits have been sold at 1.00 AUD each), and its ledger with it;
        // - the seeded opening balance -- the one ledger row with no transaction -- becomes a Completed
        //   deposit by its owner, so every budget ledger row names a transaction (a real foreign key);
        // - a transaction's From party becomes optional: an owner's deposit, or a consumer buying
        //   credits with their own money, comes from outside the system;
        // - the "Fund" payment type is now "Budget".
        // Refused while a transaction involving a back-office account is still open: it was created
        // under the old rules (holding CREDITS on a fund), and settling it under the new ones (MONEY on
        // a budget) would move the wrong amount. Complete or cancel it first.
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT 1
                        FROM cms."Transactions" t
                        JOIN cms."TransactionParties" p ON p."TransactionId" = t."Id"
                        WHERE t."Status" IN ('Pending', 'Processing')
                          AND (p."FromPartyType" = 'BackOfficeUser' OR p."ToPartyType" = 'BackOfficeUser'))
                    THEN
                        RAISE EXCEPTION 'A transaction involving a back-office account is still Pending or Processing. Complete or cancel it before turning funds into budgets.';
                    END IF;

                    IF EXISTS (SELECT 1 FROM cms."FundHistories" WHERE "TransactionId" IS NULL AND "TransactionType" <> 'Incoming') THEN
                        RAISE EXCEPTION 'A fund ledger row takes money out without a transaction, so it cannot be recorded as the owner''s deposit.';
                    END IF;
                END $$;
                """);

            // ── Funds -> Budgets, renamed in place ──
            migrationBuilder.RenameTable(name: "Funds", schema: "cms", newName: "Budgets", newSchema: "cms");
            migrationBuilder.RenameTable(name: "FundHistories", schema: "cms", newName: "BudgetHistories", newSchema: "cms");
            migrationBuilder.RenameColumn(name: "FundId", schema: "cms", table: "BudgetHistories", newName: "BudgetId");
            migrationBuilder.RenameIndex(name: "IX_FundHistories_FundId", schema: "cms", table: "BudgetHistories", newName: "IX_BudgetHistories_BudgetId");
            migrationBuilder.RenameIndex(name: "IX_FundHistories_TransactionId", schema: "cms", table: "BudgetHistories", newName: "IX_BudgetHistories_TransactionId");
            migrationBuilder.Sql("""
                ALTER TABLE cms."Budgets" RENAME CONSTRAINT "PK_Funds" TO "PK_Budgets";
                ALTER TABLE cms."Budgets" RENAME CONSTRAINT "CK_Funds_Reserved_NonNegative" TO "CK_Budgets_Reserved_NonNegative";
                ALTER TABLE cms."Budgets" RENAME CONSTRAINT "CK_Funds_Balance_CoversReserved" TO "CK_Budgets_Balance_CoversReserved";
                ALTER TABLE cms."Budgets" RENAME CONSTRAINT "CK_Funds_OwnerType_BackOfficeUser" TO "CK_Budgets_OwnerType_BackOfficeUser";
                ALTER TABLE cms."BudgetHistories" RENAME CONSTRAINT "PK_FundHistories" TO "PK_BudgetHistories";
                ALTER TABLE cms."BudgetHistories" RENAME CONSTRAINT "FK_FundHistories_Funds_FundId" TO "FK_BudgetHistories_Budgets_BudgetId";
                """);

            // ── A balance per currency. Existing funds move 1:1 into the Credit product's currency. ──
            migrationBuilder.AddColumn<string>(
                name: "CurrencyCode",
                schema: "cms",
                table: "Budgets",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE cms."Budgets"
                SET "CurrencyCode" = COALESCE(
                    (SELECT c."Code"
                     FROM cms."ProductTypes" t
                     JOIN cms."Currencies" c ON c."Id" = t."CurrencyId"
                     WHERE t."Code" = 'CREDIT' AND NOT c."IsInternal"),
                    'AUD');
                """);

            migrationBuilder.AlterColumn<string>(
                name: "CurrencyCode",
                schema: "cms",
                table: "Budgets",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(16)",
                oldMaxLength: 16,
                oldNullable: true);

            migrationBuilder.DropIndex(name: "IX_Funds_OwnerId_OwnerType", schema: "cms", table: "Budgets");
            migrationBuilder.CreateIndex(
                name: "IX_Budgets_OwnerId_OwnerType_CurrencyCode",
                schema: "cms",
                table: "Budgets",
                columns: new[] { "OwnerId", "OwnerType", "CurrencyCode" },
                unique: true);

            // ── Value from outside the system has no From party. ──
            migrationBuilder.AlterColumn<string>(
                name: "FromPartyType",
                schema: "cms",
                table: "TransactionParties",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(64)",
                oldMaxLength: 64);

            migrationBuilder.AlterColumn<Guid>(
                name: "FromPartyId",
                schema: "cms",
                table: "TransactionParties",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AlterColumn<string>(
                name: "FromPartyFullName",
                schema: "cms",
                table: "TransactionParties",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(256)",
                oldMaxLength: 256);

            // ── "Fund" payments are now "Budget" payments. ──
            migrationBuilder.DropCheckConstraint(name: "CK_TransactionPayments_Fund_HasNoMethod", schema: "cms", table: "TransactionPayments");
            migrationBuilder.Sql("""UPDATE cms."TransactionPayments" SET "PaymentType" = 'Budget' WHERE "PaymentType" = 'Fund';""");
            migrationBuilder.AddCheckConstraint(
                name: "CK_TransactionPayments_Budget_HasNoMethod",
                schema: "cms",
                table: "TransactionPayments",
                sql: "(\"PaymentType\" = 'Budget') = (\"PaymentMethodId\" IS NULL)");

            // ── The seeded opening balance becomes the owner's own Completed deposit, from outside the
            //    system; its ledger row is linked to it. ──
            migrationBuilder.Sql("""
                DO $$
                DECLARE
                    r record;
                    tx uuid;
                BEGIN
                    FOR r IN
                        SELECT h."Id", h."Amount", h."CreatedDate", b."OwnerId", b."CurrencyCode"
                        FROM cms."BudgetHistories" h
                        JOIN cms."Budgets" b ON b."Id" = h."BudgetId"
                        WHERE h."TransactionId" IS NULL
                    LOOP
                        tx := gen_random_uuid();

                        INSERT INTO cms."Transactions"
                            ("Id", "Quantity", "Amount", "Status", "TransactionType", "ReferenceEntityId", "ReferenceEntityType",
                             "CurrencyCode", "CreatedDate", "CreatedBy", "ModifiedDate", "ModifiedBy")
                        VALUES
                            (tx, 1, r."Amount", 'Completed', 'Deposit', NULL, 'None',
                             r."CurrencyCode", r."CreatedDate", r."OwnerId", r."CreatedDate", r."OwnerId");

                        INSERT INTO cms."TransactionParties"
                            ("Id", "TransactionId", "FromPartyId", "FromPartyType", "FromPartyFullName",
                             "ToPartyId", "ToPartyType", "ToPartyFullName", "CreatedDate", "CreatedBy", "ModifiedDate", "ModifiedBy")
                        VALUES
                            (gen_random_uuid(), tx, NULL, NULL, NULL,
                             r."OwnerId", 'BackOfficeUser', NULL, r."CreatedDate", r."OwnerId", r."CreatedDate", r."OwnerId");

                        INSERT INTO cms."TransactionHistories"
                            ("Id", "TransactionId", "Status", "TransactionType", "CreatedDate", "CreatedBy", "ModifiedDate", "ModifiedBy")
                        VALUES
                            (gen_random_uuid(), tx, 'Completed', 'Deposit', r."CreatedDate", r."OwnerId", r."CreatedDate", r."OwnerId");

                        UPDATE cms."BudgetHistories" SET "TransactionId" = tx WHERE "Id" = r."Id";
                    END LOOP;
                END $$;
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "TransactionId",
                schema: "cms",
                table: "BudgetHistories",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_BudgetHistories_Transactions_TransactionId",
                schema: "cms",
                table: "BudgetHistories",
                column: "TransactionId",
                principalSchema: "cms",
                principalTable: "Transactions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        // Structural only: budgets go back to being funds (dropping the currency column, so every
        // currency's balance must have folded back into one first -- a second currency's row would
        // break the old unique index), and the converted opening-balance deposit stays a transaction.
        // Fails while any transaction has no From party (an owner's deposit, a consumer's own
        // purchase), which the old schema can't express.
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(name: "FK_BudgetHistories_Transactions_TransactionId", schema: "cms", table: "BudgetHistories");
            migrationBuilder.AlterColumn<Guid>(
                name: "TransactionId",
                schema: "cms",
                table: "BudgetHistories",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.DropCheckConstraint(name: "CK_TransactionPayments_Budget_HasNoMethod", schema: "cms", table: "TransactionPayments");
            migrationBuilder.Sql("""UPDATE cms."TransactionPayments" SET "PaymentType" = 'Fund' WHERE "PaymentType" = 'Budget';""");
            migrationBuilder.AddCheckConstraint(
                name: "CK_TransactionPayments_Fund_HasNoMethod",
                schema: "cms",
                table: "TransactionPayments",
                sql: "(\"PaymentType\" = 'Fund') = (\"PaymentMethodId\" IS NULL)");

            migrationBuilder.AlterColumn<string>(
                name: "FromPartyType",
                schema: "cms",
                table: "TransactionParties",
                type: "character varying(64)",
                maxLength: 64,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(64)",
                oldMaxLength: 64,
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "FromPartyId",
                schema: "cms",
                table: "TransactionParties",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "FromPartyFullName",
                schema: "cms",
                table: "TransactionParties",
                type: "character varying(256)",
                maxLength: 256,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(256)",
                oldMaxLength: 256,
                oldNullable: true);

            migrationBuilder.DropIndex(name: "IX_Budgets_OwnerId_OwnerType_CurrencyCode", schema: "cms", table: "Budgets");
            migrationBuilder.DropColumn(name: "CurrencyCode", schema: "cms", table: "Budgets");
            migrationBuilder.CreateIndex(
                name: "IX_Funds_OwnerId_OwnerType",
                schema: "cms",
                table: "Budgets",
                columns: new[] { "OwnerId", "OwnerType" },
                unique: true);

            migrationBuilder.Sql("""
                ALTER TABLE cms."BudgetHistories" RENAME CONSTRAINT "FK_BudgetHistories_Budgets_BudgetId" TO "FK_FundHistories_Funds_FundId";
                ALTER TABLE cms."BudgetHistories" RENAME CONSTRAINT "PK_BudgetHistories" TO "PK_FundHistories";
                ALTER TABLE cms."Budgets" RENAME CONSTRAINT "CK_Budgets_OwnerType_BackOfficeUser" TO "CK_Funds_OwnerType_BackOfficeUser";
                ALTER TABLE cms."Budgets" RENAME CONSTRAINT "CK_Budgets_Balance_CoversReserved" TO "CK_Funds_Balance_CoversReserved";
                ALTER TABLE cms."Budgets" RENAME CONSTRAINT "CK_Budgets_Reserved_NonNegative" TO "CK_Funds_Reserved_NonNegative";
                ALTER TABLE cms."Budgets" RENAME CONSTRAINT "PK_Budgets" TO "PK_Funds";
                """);
            migrationBuilder.RenameIndex(name: "IX_BudgetHistories_TransactionId", schema: "cms", table: "BudgetHistories", newName: "IX_FundHistories_TransactionId");
            migrationBuilder.RenameIndex(name: "IX_BudgetHistories_BudgetId", schema: "cms", table: "BudgetHistories", newName: "IX_FundHistories_FundId");
            migrationBuilder.RenameColumn(name: "BudgetId", schema: "cms", table: "BudgetHistories", newName: "FundId");
            migrationBuilder.RenameTable(name: "BudgetHistories", schema: "cms", newName: "FundHistories", newSchema: "cms");
            migrationBuilder.RenameTable(name: "Budgets", schema: "cms", newName: "Funds", newSchema: "cms");
        }
    }
}
