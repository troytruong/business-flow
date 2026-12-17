---
name: budgets
description: Work on back-office budgets — each admin account's money balances per real currency (Budgets + BudgetHistories in cms_blazor), adding/removing held currencies, owner-only deposits confirmed by an admin, spending a budget on credit sales, the BudgetsController "mine" endpoints open to every role, and the My Budget page. Use when changing budget storage, deposits, currency handling, or MyBudget.razor.
---

What a back-office account pays **with**: money, never credits — the account-side twin of
`consumer-credits`. Replaced the old credit-denominated "funds" (`ReplaceFundsWithBudgets` renamed
the tables in place and moved every fund 1:1 into AUD). Movement rules are in
`transactions-payment-methods`.

## Model (`Database.Cms`)

- `BudgetEntity` (`Budgets`) — one row per `(OwnerId, OwnerType, CurrencyCode)`, unique on that
  triple (index deliberately **not** filtered), **no FK** (owner is in `cms_backoffice`),
  `OwnerType` pinned to `BackOfficeUser` by a CHECK. `Balance`, `Reserved`; available =
  `Balance - Reserved`. **Real currencies only, never `CREDIT`.** `ISoftDeletable`
  (`MakeBudgetCurrenciesRemovable`), with a CHECK keeping a removed row at zero.
- `BudgetHistoryEntity` (`BudgetHistories`) — append-only `Incoming`/`Outgoing`
  (`BudgetTransactionType`) per row, `BalanceAfter` snapshot, **required `TransactionId` FK** —
  every movement is a transaction's.
- CHECKs `Reserved >= 0`, `Balance >= Reserved`.
- Repositories `BudgetRepository`/`BudgetHistoryRepository` on `ICmsUnitOfWork`.

## Rules — `BusinessCommands/BackOffice/Budgets`

- **A budget holds exactly the currencies its owner adds** (any active real currency, including
  ones created later). A new account holds none; `GET mine` → `[]` is normal; only an unknown
  account 404s.
- **Removing** a currency is allowed only while empty (no balance, nothing held, no open deposit
  into it) and **soft-deletes** the row; history stays readable, and **adding it back restores the
  same row**. `PartyLedgerExtensions` reads budget rows with `IgnoreQueryFilters()` — money arriving
  in a removed row (a deposit that raced the removal) puts the currency back.
- **Only the owner deposits** — `CreateBudgetDepositCommandHandler`: money from outside the system
  (**no From party**), paid with one of the owner's **own** methods (card, cash, bank transfer — not
  `CreditPoint`), in an active currency the budget holds, at its decimal places. Created
  **Pending**, nothing held; the money lands (`Incoming` row naming the deposit) only when an
  **admin** completes it via `PUT /api/transactions/v1/{id}/status`; cancelling moves nothing. No
  admin-to-admin top-ups.
- **Spending**: a credit sale pays its price out of the seller's balance in the currency they pick
  (must be held and the Credit variant priced in it). Nothing converts — a balance in a currency no
  Credit variant is priced in can take deposits but pays for nothing.
- Balances change only through `PartyLedgerExtensions`' conditional `ExecuteUpdate`s (see
  `transactions-payment-methods`).
- **Bootstrap admin starts funded**: `SeedBackOfficeAdminFund` (fixed id `dd7b7c75-…`, SQL in
  `Core/Sql/Admin/`) gave 1,000,000; `ReplaceFundsWithBudgets` recorded it as that owner's own
  Completed AUD deposit with a linked ledger row. It rides migrations, so E2E gets it free — **no
  copy in `tests/E2ESeedData/`**, and `E2EFixture.FundConsumerAsync` spends from it.

## Endpoints — `BudgetsController`, `api/budgets/v1`

Class-level `[CmsBackOfficeAuthorize]` with **no roles** (any back-office account):

| Route | Purpose |
| --- | --- |
| `GET currencies` | what a budget may hold — every active real currency (the currency catalogue itself is Admin-only) |
| `GET mine` | own balances |
| `POST mine/currencies`, `DELETE mine/currencies/{currencyCode}` | add (opens at zero / restores) / remove (empty only) |
| `GET mine/history[?currencyCode=]` | own ledger, removed currencies' rows included |
| `GET mine/deposits`, `POST mine/deposits` `{ currencyCode, amount, paymentMethodId }` | own deposits |
| `GET/POST mine/payment-methods`, `DELETE mine/payment-methods/{id}` | own methods (NotFound for anyone else's) |
| `GET {ownerId}`, `GET {ownerId}/history` | **action-level** `[CmsBackOfficeAuthorize(BackOfficeRoles.Admin)]` |

## Front-end & tests

- BackOffice.WebUI `Components/Pages/MyBudget.razor` (nav, every account) covers all of it;
  `Models/BudgetDto.cs`.
- E2E `BackOffice/BudgetsControllerTests.cs` (use `E2EFixture.CreateAndLoginBackOfficeUserAsync`
  for a non-admin/fresh account); bUnit `MyBudgetTests.cs`.
- Known gap: nothing expires an abandoned `Pending` deposit or sale.
