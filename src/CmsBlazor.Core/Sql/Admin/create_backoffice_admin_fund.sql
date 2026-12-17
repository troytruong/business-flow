-- Opens the bootstrap admin's funds (see create_backoffice_admin.sql for the admin itself).
--
-- Every deposit must be covered by the paying account's available funds, and admins are only ever
-- funded by another admin -- there is no party outside the system to top up from. So SOMEONE has to
-- start with money, or no deposit can ever be made. This is that starting point, and it is
-- deliberately generous so neither the E2E suite nor local clicking ever runs it dry.
--
-- The balance row is paired with a matching Incoming ledger row: Balance must always equal the
-- signed sum of FundHistories, including for this opening amount. TransactionId is NULL
-- because no transaction produced it.
--
-- This runs against cms_blazor, while the admin row lives in cms_backoffice, so it cannot check
-- the admin exists: it names the bootstrap admin by the fixed id create_backoffice_admin.sql gives
-- it. Where that admin doesn't exist, the result is one unreachable row. Idempotent: the fund is
-- inserted ON CONFLICT on the one-fund-per-owner unique index, and the ledger row only for a fund
-- this statement actually created.

WITH fund AS (
    INSERT INTO cms."Funds"
        ("Id", "OwnerId", "OwnerType", "Balance", "Reserved", "CreatedDate", "CreatedBy", "ModifiedDate", "ModifiedBy")
    VALUES
        ('79f0b595-25bd-4485-842c-02bcdb72246d', 'dd7b7c75-276c-43ea-94e9-2e0aafd5ed8c', 'BackOfficeUser', 1000000.00, 0, now(), NULL, now(), NULL)
    ON CONFLICT ("OwnerId", "OwnerType") DO NOTHING
    RETURNING "Id"
)
INSERT INTO cms."FundHistories"
    ("Id", "FundId", "TransactionId", "TransactionType", "Amount", "BalanceAfter", "Reason", "CreatedDate", "CreatedBy", "ModifiedDate", "ModifiedBy")
SELECT gen_random_uuid(), "Id", NULL, 'Incoming', 1000000.00, 1000000.00, 'Opening balance for the bootstrap admin.', now(), NULL, now(), NULL
FROM fund;
