---
name: transactions-payment-methods
description: Work on the money pipeline in cms_blazor — transactions (parties, payments, status history), the Pending→Processing→Completed/Cancelled lifecycle with holds and settlement, the ledger helpers (PartyLedgerExtensions, LedgerAccount, LedgerMovementAsync), and payment methods for admins and consumers on both APIs. Use when changing TransactionsController, PaymentMethodsController (either API), status transitions, holds/settlement, or anything that moves a budget or credit balance.
---

The pipeline that moves value between **budgets** (an admin's money — skill `budgets`) and
**consumer credits** (skill `consumer-credits`). What is being sold is the `product-catalogue` skill.
Design history: `docs/transactions-in-cms-plan.md`, `docs/transaction-parties-plan.md`.

## Why everything is in `cms_blazor`

`Transactions`, `TransactionParties`, `TransactionPayments`, `TransactionHistories`,
`PaymentMethods`, `Budgets`/`BudgetHistories`, `Credits`/`CreditHistories` and the product
catalogue all live in `cms_blazor` (schema `cms`), between `cms_backoffice` (admins) and
`cms_consumer` (consumers). A sale changes the payer's balance, the recipient's balance and the
transaction rows, and only one database can make that **one atomic
`ICmsUnitOfWork.ExecuteInTransactionAsync`**. Every money repository hangs off
`ICmsUnitOfWork<TUserIdentity>` (both BackOffice and PublicSite implementations). Use
`IConsumerUnitOfWork`/`IBackOfficeUnitOfWork` only for "does this party exist / what's their name".

## Model (`Database.Cms/Entities`, `Enums`)

- `TransactionEntity` — `TransactionType` (`Deposit`, `Withdraw`, `Transfer`, `Paid`, `Refund`,
  `Return`, `Void`, `Reward` — a campaign redemption paid out, created `Completed`, from the
  funder's budget to the consumer; see the `campaigns` skill), `Status` (`Pending`, `Processing`, `Completed`, `Cancelled`),
  `ReferenceEntityType` (`None`, `Estimation`, `Credit`) + `ReferenceEntityId` (polymorphic, **no FK**),
  `Quantity`, `Amount`, and the sold-item **snapshot** (`CurrencyCode`, product/type/variant/unit
  codes and names, `VariantAttributes` jsonb, `UnitPrice`) — see `product-catalogue`.
- `TransactionPartyEntity` — `From*` and `To*` `(PartyId, PartyType, PartyFullName)`, **both
  optional**. `PartyType` is `Consumer` or `BackOfficeUser`; **no FK** (the party is in an identity
  DB); `*PartyFullName` is a denormalized snapshot. Indexes are id-leading
  (`{FromPartyId, FromPartyType}`) because lookups filter by party id alone.
  - No From = value from **outside the system** (an owner's budget deposit, a consumer paying with
    their own money). No To = **consumed** (an estimation purchase).
- `TransactionPaymentEntity` — `PaymentType` (`CreditPoint`, `CreditCard`, `Cash`, `BankTransfer`,
  `Budget`) + `PaymentMethodId`. `Budget` ⇔ `PaymentMethodId` null (CHECK constraint). An
  estimation purchase has **no** payment row.
- `TransactionHistoryEntity` — append-only status moves.
- `PaymentMethodEntity` — `OwnerId`/`OwnerType` (admin or consumer), `PaymentType`, `Status`
  (`Active`/`Inactive`).

Only `Deposit` (credit sales, budget deposits) and `Paid` (estimation purchases) are created today.
`Void` is a *reversal of a completed transaction* (a new transaction with the parties swapped) and
`Withdraw` has no counterparty — nothing creates either yet.

## Who can pay for what (fixed)

- Credits are only ever **bought with money**: by an admin from their own **budget** when selling
  to a consumer, or by the consumer with their own payment method on the PublicSite.
- A consumer only spends credits on **creating their own estimations**.
- A budget only grows through its **owner's own deposit**; there are no admin-to-admin top-ups.
- `Budget` is never a payment method type (creating one 400s on both APIs); a consumer's method
  can't be `CreditPoint` for buying credits (credits can't buy credits).

## Lifecycle — `BusinessCommands/BackOffice/Transactions`

- **Creation holds, completion moves.** A sale is created `Pending` and moves nothing, but **holds**
  its price on the payer (`Reserved += price`, available = `Balance - Reserved` must cover it or
  400) in the same DB transaction as its rows. No From party → nothing held.
- **Transitions are an explicit map** — `Validations/TransactionStatusTransitions.IsAllowed(from, to)`:
  `Pending → Processing|Completed|Cancelled`, `Processing → Completed|Cancelled`; `Completed` and
  `Cancelled` are terminal. Never compare enum ordinals.
- `PUT /api/transactions/v1/{id}/status` (`UpdateTransactionStatusCommandHandler`):
  - **Completed** — payer's hold settles into an `Outgoing` ledger row, recipient gets `Incoming`,
    both carrying `TransactionId`. **Cancelled** releases the hold and moves nothing. The payment
    row's status follows. A history row is appended.
  - **The status change is the concurrency gate**: a conditional `ExecuteUpdate` on "still in the
    status I validated", first write inside the transaction; the loser changes nothing and gets a
    400 asking it to reload.
  - Settlement locks the two balance rows in a **fixed order** (budgets before credits, then by
    owner id), never payer-then-recipient, so opposite transfers can't deadlock.
- **Value moves on both sides for every `TransactionType`** — From pays, To receives; the type
  carries no balance semantics.

## Ledger helpers — `DataExecutionQueries/Repositories/Extensions`

- `PartyLedgerExtensions`: `TryHoldAsync`, `TryReleaseAsync`, `TrySettleHoldAsync`, `TryDebitAsync`,
  `CreditAsync` (get-or-create the balance row) — each on `IBudgetRepository` (a
  `LedgerAccount.Budget(ownerId, currencyCode)`) or `ICreditRepository` (a
  `LedgerAccount.Credits(consumerId)`), the ones that write ledger rows taking the matching history
  repository: `uow.BudgetRepository.TryDebitAsync(uow.BudgetHistoryRepository, account, …)`. Never
  the unit of work, and nothing saves — the caller does, inside its `ExecuteInTransactionAsync`.
  Passing the wrong kind of account throws. Where the party type varies, dispatch on
  `account.IsBudget` (see `UpdateTransactionStatusCommandHandler`).
- `CatalogueExtensions.LedgerMovementAsync` (on `ICurrencyRepository`) decides **each side's units** from the transaction's
  snapshotted `CurrencyCode`: a budget moves `Amount` of money in that real currency; a consumer's
  credits move `Amount` in the internal currency (estimation purchase) or `Quantity` points in a
  real one (credit sale). A transaction in credits can't move a budget. Hold, settle and release
  all use the same figures.
- **Balance columns only change through these conditional `ExecuteUpdate`s** — never a tracked
  read-modify-write. `ExecuteUpdate` bypasses `BaseUnitOfWork` audit stamping, so
  `ModifiedDate`/`ModifiedBy` are set by hand; never also load such a row tracked and save it in
  the same request; `BalanceAfter` is re-read after the update, never computed. CHECKs
  (`Reserved >= 0`, `Balance >= Reserved`) back-stop it.

## Endpoints

**BackOffice** — both controllers class-level `[CmsBackOfficeAuthorize(BackOfficeRoles.Admin)]`:

| Route | Handler | Notes |
| --- | --- | --- |
| `GET api/transactions/v1[?partyId=&status=&transactionType=&pageNumber=&pageSize=]` | `GetTransactionsQuery` | paginated (`SearchCriteriaTransactionRequest`, newest first); `partyId` matches **either** side |
| `GET api/transactions/v1/{id}` | `GetTransactionByIdQuery` | |
| `POST api/transactions/v1/deposit` | `CreateDepositCommandHandler` | an admin's **credit sale** to a consumer — see `product-catalogue`; a `BackOfficeUser` recipient is refused |
| `PUT api/transactions/v1/{id}/status` | `UpdateTransactionStatusCommandHandler` | also how an owner's budget deposit is confirmed |
| `GET api/paymentmethods/v1/mine` | `GetMyPaymentMethodsQuery` | caller's own (owner from token — the browser never learns its user id) |
| `GET api/paymentmethods/v1/consumers/{consumerId}` | `GetPaymentMethodsQuery` | a consumer's methods |
| `POST api/paymentmethods/v1` | `CreatePaymentMethodCommand` | `ownerType: "Consumer"` + id adds one for a consumer; `"BackOfficeUser"` ignores any id → the caller's |
| `DELETE api/paymentmethods/v1/{id}` | `DeletePaymentMethodCommand` | |

Every account (any role) also manages its own methods at `api/budgets/v1/mine/payment-methods`
(skill `budgets`).

**PublicSite** — `PaymentMethodsController`, class-level `[CmsPublicSiteAuthorize]`, `GET`/`POST`/
`DELETE {id}` on the caller's own methods only (`BusinessCommands/PublicSite/PaymentMethods`); no
owner appears in any route or body.

Using or deleting **somebody else's** method answers **NotFound**, never Forbidden,
so it's never confirmed to exist. Lists use `PaymentMethodQueryExtensions` (`OwnedBy` + `ToItemResultQueryable`, a
projection — EF translates the enums' `ToString()`).

## Front-end & tests

- BackOffice.WebUI: `Consumers.razor` (*Sell credits* card), `MyBudget.razor`; DTOs in
  `Models/BudgetDto.cs`, `Models/CatalogueDto.cs`; client `Services/BackOfficeApiClient.cs`.
  PublicSite.WebUI: `BuyCredits.razor` (payment methods + purchase), `Models/CreditDto.cs`.
- E2E: `BackOffice/TransactionsControllerTests.cs`, `PublicSite/PaymentMethodsControllerTests.cs`.
  bUnit: `ConsumersSellCreditsTests.cs`, `MyBudgetTests.cs`.
- Known gap: nothing expires an abandoned `Pending` transaction; its hold stays until cancelled.
