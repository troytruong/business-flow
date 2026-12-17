# Plan: estimations as a priced product, paid for with credits

> **Superseded in part:** the `Purchases` table was later folded into `Transactions` — a purchase is a
> `Paid` transaction whose reference is the estimation and which snapshots the product's code, name
> and unit price (copies, no foreign keys to `Products`/`ProductPrices`).
> See the `product-catalogue` skill ([SKILL.md](../.claude/skills/product-catalogue/SKILL.md)) -- itself since superseded by
> [product-types-and-credit-sales-plan.md](product-types-and-credit-sales-plan.md): `ProductPrices` became per-variant, per-unit `VariantPrices`.

Status: **approved and implemented** (with all six recommendations: opening price 10 credits, a `Purchases` table, no per-role pricing, creation blocked without an active price, no zero price, both UIs).

## Why

Two rules now govern money:

- **Back-office users deposit credits to consumers** (and top up other admins) out of their `Funds`.
- **Consumers only spend credits on creating their own estimations.**

The first rule is already built: deposits are always paid by the calling admin. Consumers keep
payment methods of their own, but those never fund a deposit. The second rule needs something to spend on: **the estimation becomes a
product with a price that admins manage**, and creating one charges the consumer that price in
credits. The spent credits are **consumed** (they leave the system), as you decided.

## Already settled and built

- `Credits` rows are always `Consumer` and `Funds` rows always `BackOfficeUser` (CHECK constraints).
- A deposit's payer is always the calling admin. Consumers keep their own payment methods
  (created and listed as before), but a deposit paid with one is refused.
- Admin-to-admin top-ups stay.

## Decisions for you to confirm

| # | Decision | Recommendation |
| --- | --- | --- |
| 1 | **Opening price** of the Estimation product (seeded, admins can change it later) | You choose the number. I'll assume **10 credits** unless you say otherwise. |
| 2 | How a purchase is recorded | **A `Purchases` table**, linked as Transaction → Purchase → Estimation (below). The simpler alternative, a `ProductPriceId` column on `Transactions`, has no receipt row of its own. |
| 3 | Different prices per consumer role (Participant / Provider / Support Coordinator)? | **Not now.** One price per product. A nullable role column on `ProductPrices` can add it later without reshaping anything. |
| 4 | No active price for the product | **Creation is blocked** (400, "Estimations are not available right now"). Never silently free. |
| 5 | Price of 0 | **Not allowed** (CHECK `> 0`). Say if you want admins to be able to make estimations free. |
| 6 | UI scope | **Both UIs**: a BackOffice *Products* page (set and view prices), and the price plus the consumer's balance on the PublicSite estimate tool. Without them admins can't set a price and consumers can't see why creation failed. |

## Data model — all in `Database.Cms` (`cms_blazor`)

It sits next to `Estimations`, `Transactions` and `Credits`, so **creating an estimation, charging
for it and writing its receipt is one database transaction**.

**`Products`** — `ProductEntity`, the catalogue of things that can be bought.
- `Code` (unique, e.g. `ESTIMATION`: how code finds the product, never by name), `Name`,
  `Description`, `ProductType` (new enum, `Estimation` only for now), `IsActive`, soft-delete.

**`ProductPrices`** — `ProductPriceEntity`, the price history. A price is **never edited in place**.
- `ProductId` (FK), `CreditAmount` (18,2, CHECK `> 0`), `EffectiveFrom`, `EffectiveTo` (null =
  the current price).
- **At most one current price per product**, enforced by a partial unique index
  (`WHERE "EffectiveTo" IS NULL`). Setting a new price closes the current row and opens a new one
  in one transaction, so every purchase points at the exact price it paid.

**`Purchases`** — `PurchaseEntity`, the receipt: what a consumer bought, at which price.
- `OwnerId` + `OwnerType` (the buyer, the `Credits` convention; CHECK-pinned to `Consumer`,
  FK-less), `ProductId`, `ProductPriceId` (FKs), `UnitPrice` (snapshot), `Quantity` (1), `Amount`.
- `ReferenceEntityType` + `ReferenceEntityId`: what the purchase delivered, i.e. the Estimation.
  Polymorphic, like `Transactions`, so later products need no new column.
- `TransactionId` (FK to `Transactions`, unique): the payment.

**The chain**: the `Transaction` pays for the `Purchase` (its `ReferenceEntityType` gains a new
member, `Purchase`), and the `Purchase` delivered the `Estimation`. Each hop answers one question:
money, order, product.

### Changes to existing money tables

- **A purchase has no recipient** (the credits are consumed), so `TransactionPartyEntity.ToPartyId`,
  `ToPartyType` and `ToPartyFullName` become **nullable**. Deposits still always have one.
- **A purchase has no `TransactionPayment` row.** That row describes settling through a payment
  method, and a consumer pays for an estimation with credits, never with one of their payment
  methods. The credit ledger row is the payment.
- The transaction uses the existing `TransactionType.Paid` and is created directly as
  **`Completed`** (one history row), since a purchase is instant. There's no hold and nothing to
  cancel.

## Behaviour

### Creating an estimation — `StoreEstimationCommandHandler` (PublicSite)

Inside the handler's existing `ExecuteInTransactionAsync`:

1. Find the active `ESTIMATION` product and its current price. None → 400 (decision 4).
2. **Debit the consumer's available credits** with the existing conditional update
   (`PartyLedgerExtensions.TryDebitAsync`). Insufficient → 400 "You need N credits to create an
   estimation; you have M available.", and nothing is written.
3. Insert the Estimation (unchanged), the `Paid`/`Completed` transaction (from the consumer, no
   recipient), its history row, the `Purchase`, and the credit ledger's `Outgoing` row with the
   `TransactionId`.

Everything commits or rolls back together, so there's never an estimation without its payment or
the other way round. Only the **owner** pays. Being shared an estimation costs nothing.

`PartyLedgerExtensions` is currently tied to the BackOffice unit of work. It becomes generic over
the identity type so the PublicSite side (`ICmsUnitOfWork<ConsumerIdentityEntity>`) can use it.
The PublicSite repositories it needs are already registered.

### Managing products — BackOffice.WebApi, Admin only

`ProductsController`, `api/products/v1`:

| Endpoint | Purpose |
| --- | --- |
| `GET /` · `GET /{id}` | List / get, each with its current price |
| `POST /` · `PUT /{id}` | Create / update name, description, `IsActive` |
| `GET /{id}/prices` | Price history, newest first |
| `POST /{id}/prices` | Set a new price (closes the current one) |

Plus `GET /api/purchases/v1?consumerId=`, so an admin can see what a consumer bought. Every
endpoint gets E2E coverage, per the repo rule.

### What consumers see — PublicSite.WebApi, any signed-in consumer

- `GET /api/products/v1/estimation`: the current estimation price.
- `GET /api/credits/v1/mine` and `.../mine/history`: their own balance, available credits and
  ledger.

## UI

- **BackOffice.WebUI**: a new *Products* page (list, create/edit, set price, price history). The
  consumer detail modal's transaction list shows purchases, with a "consumed" recipient.
- **PublicSite.WebUI**: `EstimateTool.razor` shows "Creating this estimate costs N credits — you
  have M", disables creating when M < N, and shows the API's message when creation is refused.
  The balance and history also appear on the dashboard or profile.

## Migrations and seed

- New `Database.Cms` migration `AddProductsAndPurchases`: three new tables, and nullable `To*`
  columns on `TransactionParties`. It's separate from `AddTransactionsAndFunds` so each feature's
  schema stays readable.
- Seed migration `SeedEstimationProduct` (embedded SQL): the `ESTIMATION` product plus its opening
  price (decision 1).

## Tests

- **Breaking change to existing tests.** The 13 E2E calls that create an estimation, all in
  `EstimationControllerTests`, need a consumer with credits. The fixture will fund each consumer
  it hands out, through a real admin deposit (create, then complete), so funding follows the same
  path production does. The function tests insert estimations directly and are unaffected.
- **New facts**:
  - Creating an estimation charges the current price: balance down, `Outgoing` ledger row, a
    `Purchase` and a `Completed` transaction with no recipient.
  - Insufficient credits are refused, with nothing written.
  - No active price is refused.
  - Setting a new price closes the old one, and later purchases use the new price.
  - A shared estimation costs its recipient nothing.
  - Round trips for the product, price, purchases and consumer credit endpoints.
  - bUnit tests for the new Products page.

## Verification

1. Build is clean, and `IDE0005 --verify-no-changes` shows only the two existing warnings.
2. Review the migration: three new tables, the `To*` columns only made nullable, and the partial
   unique index on the current price.
3. Rebuild the dev stack; `migrate` exits 0; the seeded product and price are present.
4. E2E and bUnit suites pass.
5. Manual check: set a price in the BackOffice Products page, deposit credits to a consumer, create
   an estimate on the PublicSite, and confirm the balance, ledger, purchase and transaction line up.
   Then try again with too few credits.
