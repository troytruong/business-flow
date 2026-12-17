---
name: consumer-credits
description: Work on consumer credits — the Credits current-balance table (Balance/Reserved/Available) and the CreditHistories ledger in cms_blazor, where every movement is a transaction's; the read-only admin credit endpoints on Consumers; and the PublicSite Credits controller (my balance, history, purchases, buy credits). Use when changing how credits are stored, read, displayed, earned or spent.
---

A consumer's credit balance: "current state + append-only ledger", with the ledger related to its
own current-state row. Lives in **`cms_blazor`** with the transactions that move it
(`MoveConsumerCreditsToCms` dropped the old `cms_consumer` `ConsumerCredits*` tables; their data
was not carried over). How credits are bought and spent: `product-catalogue`; how any balance moves:
`transactions-payment-methods`.

## Model (`Database.Cms`)

- `CreditEntity` (`Credits`) — CURRENT balance, exactly one row per `(OwnerId, OwnerType =
  Consumer)` (unique index, **no FK** — the consumer is in `cms_consumer`, so handlers check they
  exist via `IConsumerUnitOfWork` first). `Balance`, `Reserved` (held for the consumer's own
  pending transactions), `Available = Balance - Reserved`. Navigation `Histories`.
- `CreditHistoryEntity` (`CreditHistories`) — append-only ledger: `CreditId` (**real FK** to its
  `CreditEntity` — unlike consent history, which FKs straight to the consumer), `TransactionType`
  (`CreditTransactionType`: `Incoming`/`Outgoing`), `Amount` always positive, `BalanceAfter`
  snapshot, **required `TransactionId` FK** to `Transactions`.
- `CreditRepository`/`CreditHistoryRepository` live on **`ICmsUnitOfWork<TUserIdentity>`** (both
  sides), like every money repository.

## Rules

- **Credits only move through a transaction** — a credit sale in, an estimation purchase out.
  There is **no manual adjustment** endpoint or UI (removed; `FundPaidSalesAndTransactionOnlyCredits`
  reversed the old adjustment rows). Don't add one — to give credits, sell them.
- Balance changes go through `PartyLedgerExtensions` with `LedgerAccount.Credits(consumerId)`:
  `TryDebitAsync` (estimation purchase), `CreditAsync` (get-or-create the row on first credit),
  hold/settle/release — always conditional `ExecuteUpdate`, never tracked read-modify-write.
- Zero is a normal state: a consumer with no row gets **200 with `Balance` 0**; only an unknown
  consumer id 404s. History for a known consumer with nothing yet is `[]`.
- API still speaks consumer terms: `ConsumerCreditItemResult.ConsumerId` is mapped from `OwnerId`.

## Endpoints

**BackOffice** — on `ConsumersController` (class-level Admin), read-only,
`BusinessCommands/BackOffice/Consumers/Queries`:
- `GET api/consumers/v1/{id}/credits` — `GetConsumerCreditQueryHandler` (balance + `Available`).
- `GET api/consumers/v1/{id}/credits/history` — `GetConsumerCreditHistoryQueryHandler`, descending.

**PublicSite** — `CreditsController`, `api/credits/v1`, class-level `[CmsPublicSiteAuthorize]`,
always the current consumer (`BusinessCommands/PublicSite/Credits`):
- `GET mine` (`GetMyCreditQuery`), `GET mine/history` (`GetMyCreditHistoryQuery`),
  `GET mine/purchases` (`GetMyCreditPurchasesQuery` — their credit sales, pending included).
- `POST purchase` `{ paymentMethodId, variantId, currencyCode, points }` —
  `PurchaseCreditsCommandHandler` → `CreditSaleExtensions.TryCreateCreditSaleAsync` with the
  consumer's own method (details in `product-catalogue`).

## Front-end & tests

- BackOffice.WebUI `Consumers.razor` detail modal: current balance, *Sell credits* card,
  lazy-loaded toggle-to-expand history.
- PublicSite.WebUI `BuyCredits.razor` (balance, buy, methods, purchases), balance shown on
  `EstimateTool.razor`/`Dashboard.razor`; `Models/CreditDto.cs`.
- E2E: `BackOffice/ConsumersControllerTests.cs` (credits reads), `PublicSite/CreditsControllerTests.cs`.
  Fund consumers through `E2EFixture.FundConsumerAsync`/`RegisterAndLoginConsumerAsync(credits)`
  — a real admin credit sale in AUD, created then completed — never by writing rows.
