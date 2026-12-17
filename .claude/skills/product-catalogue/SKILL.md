---
name: product-catalogue
description: Work on the product catalogue and the two purchases it prices — currencies (one internal CREDIT), unit types, product types, attributes, products, variants and per-currency variant prices; "on sale" (FindSellableAsync); the transaction snapshot; estimation purchases paid in credits; and credit sales (admin sells from budget / consumer buys with own money). Use when changing any catalogue admin page or endpoint, pricing, what an estimation costs, or how credits are sold.
---

Everything that can be bought, and the two things that are: **estimations** (a consumer pays
credits) and **credits** (paid with money). All in `cms_blazor`, next to estimations, transactions
and balances, so a purchase and its payment are one DB transaction. The design and its decisions:
`docs/product-types-and-credit-sales-plan.md` (also `docs/estimation-product-pricing-plan.md`).
Money movement itself is the `transactions-payment-methods` skill.

## Catalogue tables (`Database.Cms/Entities`, admin-managed)

- `CurrencyEntity` (`Currencies`) — `Code` unique and **immutable**; **exactly one internal**
  currency (`CREDIT`, partial unique index on `IsInternal`), which can't be deactivated.
  `DecimalPlaces` 0–2 (prices stored to 2 dp). Nothing converts between currencies.
- `UnitTypeEntity` (`UnitTypes`) — master data, `Code` immutable (`EACH`, `POINT`).
- `ProductTypeEntity` (`ProductTypes`) — sold in **exactly one** unit (`UnitTypeId`), **locked once
  the type has products**. No currency of its own (`PriceVariantsPerCurrency` moved it to prices).
- `AttributeEntity` (`Attributes`) — master list; `ProductAttributeEntity` assigns one to a product.
- `ProductEntity` (`Products`) — `Code` (how code finds a product — via `ProductCodes`, **never
  `Name`**), `ProductTypeId` (never changes), `IsActive`, soft-delete.
- `ProductVariantEntity` (`ProductVariants`) — ≥1 per product, **exactly one default** (partial
  unique index), codes unique within the product. Variants with attribute values must differ in
  them (`CatalogueRules.DuplicatesSibling`; a variant with no values isn't compared). A new variant
  needs a value for every product attribute; `VariantAttributeValueEntity` holds them (plain text).
- `VariantPriceEntity` (`VariantPrices`) — **one price history per variant per currency**
  (`CurrencyId` real FK), amount per one of the type's unit, CHECK `> 0`, **never edited in place**:
  setting a price closes the current row in that currency only (partial unique index: one current
  price per variant per currency). A variant is on sale in exactly the currencies it has a current
  price in. The `CREDIT` product is never priced in `CREDIT` (`Validations/ProductPriceValidations.ValidatePriceAsync` refuses it).
- Composite FKs keep values inside their own product: `(ProductId, AttributeId)` →
  `ProductAttributes`, `(VariantId, ProductId)` → `ProductVariants`, via `HasAlternateKey` on the
  principals.
- Seeded (`SeedProductCatalogue`, SQL in `Core/Sql/Products/`): currencies `CREDIT`/`AUD`/`USD`,
  units `EACH`/`POINT`, types and products `ESTIMATION` (per `EACH`) and `CREDIT` (per `POINT`),
  each with a `STANDARD` default variant priced 10 CR / 1.00 AUD. Constants:
  `Database.Cms/Constants/ProductCodes.cs` (`ProductCodes`, `ProductTypeCodes`, `UnitTypeCodes`,
  `CurrencyCodes`, `VariantCodes`).

## Shared rules — `DataExecutionQueries/Repositories/Extensions/CatalogueExtensions.cs`

`OnSale` and `FindSellableAsync` hang off `IVariantPriceRepository`, `LedgerMovementAsync` off
`ICurrencyRepository`; `SellableUnit.SnapshotInto` is the record's own method.

- **"On sale" is one rule**: `FindSellableAsync(productCode, variantId, currencyCode)` — variant,
  product, type, its unit and that currency all active, plus a current price in that currency;
  `variantId` null = the default variant. Used by both APIs; don't re-derive it.
- **A transaction snapshots what it sold — copies, never FKs** (`SellableUnit.SnapshotInto`):
  `CurrencyCode`, product/type/variant/unit code + name, `VariantAttributes` (jsonb
  `{code, name, value}` list), `UnitPrice`; `Amount = UnitPrice × Quantity`. A budget deposit has
  only `CurrencyCode`.

## The two purchases

**Estimation purchase** (`PublicSite/Estimations/CommandHandlers/StoreEstimationCommandHandler`) — one
`EACH` of `ESTIMATION`'s default variant at its **CREDIT** price (a real-currency price is
ignored; no CREDIT price → 400 "not available"). Price read before the transaction; then in one
transaction: `TryDebitAsync` the consumer's **available** credits first (too few → 400 "You need N
credits…", nothing written), insert the estimation, a `Paid` transaction created directly as
`Completed` from the consumer to **no recipient** (`ReferenceEntityType.Estimation`), its history
row and the `Outgoing` credit ledger row. No payment row. Only the owner pays; being shared costs
nothing.

**Credit sale** (`ITransactionRepository.TryCreateCreditSaleAsync(budgets, …)` in
`DataExecutionQueries/Repositories/Extensions/CreditSaleExtensions`, shared; the caller saves) — a `Deposit`
**to the consumer** of a `CREDIT` variant, `Quantity` = points (whole), `Amount` = their price in
the payer's chosen currency. Created **`Pending`**; completing it (admin, `PUT
.../transactions/v1/{id}/status`) delivers `Quantity` credits whatever currency paid. Payment
(`CreditSalePayment`) depends on the entry point:

| Entry point | Payer / From | Payment | Hold |
| --- | --- | --- | --- |
| Admin sells — BackOffice `POST /api/transactions/v1/deposit` `{ toPartyType: "Consumer", toPartyId, variantId?, currencyCode, points }` | the calling admin | `CreditSalePayment.FromSellersBudget` → `PaymentType.Budget`, no method | price held on the admin's budget in that currency (must hold it; variant must be priced in it) |
| Consumer buys — PublicSite `POST /api/credits/v1/purchase` `{ paymentMethodId, variantId, currencyCode, points }` | **none** (outside the system) | `CreditSalePayment.ByConsumer` → their own method's type | nothing held; no budget involved (no payment gateway — an admin completes it once money arrives) |

## Endpoints

- **BackOffice** (all class-level `[CmsBackOfficeAuthorize(BackOfficeRoles.Admin)]`,
  `BusinessCommands/BackOffice/Products`):
  - `api/currencies/v1`, `api/unittypes/v1`, `api/producttypes/v1` (`{ unitTypeId }`),
    `api/attributes/v1` — list / get / create / update.
  - `api/products/v1` — list, get (type's unit, attributes, variants, each variant's
    `currentPrices`; empty = not on sale), create (type, attributes, a default variant with values
    and ≥1 `prices: [{ currencyId, amount }]`), update (name/description/active);
    `POST/DELETE {id}/attributes[/{attributeId}]` (removal refused while any variant has a value);
    `GET/POST/PUT {id}/variants[/{variantId}]` (a default can't be unset — make another default;
    an empty value on update clears it); `GET/POST {id}/variants/{variantId}/prices`
    (`{ currencyId, amount }`, that currency only); `DELETE .../prices/{currencyId}` (stop selling
    in that currency). **Every product change answers with the whole product.**
- **PublicSite** (class-level `[CmsPublicSiteAuthorize]`):
  `GET /api/products/v1/estimation` (the CREDIT price; 404 while unavailable),
  `GET /api/products/v1/credit` (Credit variants on sale, default first, `prices` per real
  currency) — `BusinessCommands/PublicSite/Credits/QueryHandlers/{GetEstimationPrice,GetCreditOffer}QueryHandler`;
  credits endpoints in `consumer-credits`.

## Front-end & tests

- BackOffice.WebUI pages `Products`, `ProductTypes`, `UnitTypes`, `Attributes`, `Currencies`
  (`Models/CatalogueDto.cs`); `Consumers.razor` *Sell credits* card with a *Paid in* picker.
  PublicSite.WebUI: `EstimateTool.razor` shows price + available credits; `BuyCredits.razor`.
- E2E: `BackOffice/{Products,ProductTypes,UnitTypes,Attributes,Currencies}ControllerTests.cs`
  (shared DTOs in `BackOffice/CatalogueDtos.cs`), `PublicSite/ProductsControllerTests.cs`,
  `PublicSite/CreditsControllerTests.cs`. bUnit: `CataloguePagesTests.cs`, `ProductsTests.cs`
  (`FakeCatalogueApi`, `CatalogueTestContext`).
- **The whole E2E suite is charged and funded through the seeded products.** A fact that changes
  `ESTIMATION`'s CREDIT price/active flag or `CREDIT`'s AUD price must **restore it in a
  `finally`**; one that prices a seeded product in another currency must `DELETE .../prices/{currencyId}`
  there too.
