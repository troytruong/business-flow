# Plan: product catalogue (types, units, currencies, variants, attributes) and selling credits

Status: **approved and implemented**, with all 15 decisions as recommended. The live description is
the `product-catalogue` skill ([.claude/skills/product-catalogue/SKILL.md](../.claude/skills/product-catalogue/SKILL.md)). Beyond this plan, the build also added
`GET /api/credits/v1/mine/purchases` (so a consumer sees their pending purchases) and refuses
`CreditPoint` payment methods for credit sales (credits can't buy credits).

> **Revised (user decision, 2026-09-29): a product without attributes can have several variants.**
> Decision 12 now applies only to variants that HAVE attribute values: those must differ in them,
> while a variant with no values is told apart by its code (unique within the product).

> **Revised again (user decision, 2026-09-29): every product can be paid in several currencies.** A
> product type keeps its ONE unit but no longer has a currency; each variant is priced separately in
> every currency it's sold in (`VariantPrices.CurrencyId`, one current price per variant per currency),
> with no conversion between them. Estimations are still paid only in credits (their CREDIT price);
> credit sales name the currency they're paid in — an admin's budget currency, or the consumer's pick.
> Migration `PriceVariantsPerCurrency`. Where this plan says a type has one currency, the live
> description in the `product-catalogue` skill wins.

> **Revised after implementation (user decision): unit types are master data, and a product type has
> exactly ONE unit as well as one currency.** `UnitTypes` no longer belong to a type; `ProductTypes`
> carries `UnitTypeId` beside `CurrencyId`, both locked once the type has products. So a variant has
> **one** price history (an amount of the type's currency per one of its unit), `VariantPrices` lost
> `UnitTypeId`/`ProductTypeId` and the composite FKs that carried them, and decision 10 no longer
> applies. The diagram and the API table below reflect the revision.

## Why

Today a product has a hard-coded `ProductType` enum with one member (`Estimation`). It has no
units, no currency, no variants and no attributes, and there is one price per product, quietly
assumed to be in credits (`ProductPrices.CreditAmount`). You want a real catalogue:

- **Currencies, product types and unit types as data admins manage.** Each product type has its
  own unit types and one payment currency:

  | Product type | Unit type | Paid in |
  | --- | --- | --- |
  | Estimation | Each | **Credit** — the internal credit currency |
  | Credit | Point | **a real currency** — AUD, USD, … |

- **Products have variants.** Every product has one or more variants, and **prices belong to
  variants**, not products. `ProductPrices` is renamed **`VariantPrices`**. A price is per variant,
  per one of the product type's unit (*revised: a type has exactly one unit*).
- **Attributes are managed in their own table** (code, name). Creating a product **assigns
  attributes to it**; its variants **inherit** those attributes, and **each variant has its own
  value** for each of them (e.g. a *Duration* attribute with value *12 months* on one variant and
  *24 months* on another).
- **A Credit product**, alongside the Estimation product, **sold two ways**: a consumer buys credits
  themselves, and an admin's deposit to a consumer is a sale of that product.

Because "Credit" is a currency in the same list as AUD and USD, one rule covers every purchase:

- **Paid in the internal Credit currency** (an estimation): the price is debited from the buyer's
  `Credits` ledger, as today.
- **Paid in a real currency** (credits): the money is paid outside the system with a payment method
  and is only recorded on the transaction. The ledgers move **what was delivered**: the points,
  which become credits.

## Decisions for you to confirm

| # | Decision | Recommendation |
| --- | --- | --- |
| 1 | How many payment currencies a product type has | **Exactly one**, chosen by an admin from the managed currencies. The alternative is several per type, with a price per currency and a currency choice at checkout. |
| 2 | Changing a product type's currency later | **Not allowed once the type has products**, since their prices would silently change meaning. |
| 3 | What a Point is worth | **1 point = 1 credit.** Buying N points adds N to the consumer's `Credits`. |
| 4 | Who pays for a credit sale, and where the credits come from | **The consumer pays** with one of **their own** payment methods. **The credits come out of an admin's `Funds`**: the calling admin when an admin sells, or a configured **platform seller account** (default: the bootstrap admin) when the consumer buys. |
| 5 | What this does to today's deposit | A deposit **to a consumer becomes a credit sale**: the consumer's payment method, a **variant** of the Credit product, and a **number of points**. **Admin → admin top-ups are unchanged.** |
| 6 | When a credit sale completes | **Created Pending**, with the seller's funds held; **an admin marks it Completed once the money arrives.** There is no payment gateway. |
| 7 | Who manages a consumer's payment methods | **The consumer, on the PublicSite** (add, list, remove their own). Admins can still add one for them. |
| 8 | Opening prices | The Estimation product's default variant: **10 Credit per Each**, as today. The Credit product's default variant: I'll assume **1.00 AUD per Point**. |
| 9 | Changing a product's type later | **Not allowed**: its variants are priced in that type's units. Deactivating a currency, product type, unit type or attribute only stops *new* use of it. |
| 10 | Must a variant be priced in every unit? | *Superseded:* a product type now has exactly one unit, so a variant has one price. It can be bought only while it has a current price. |
| 11 | Must a variant have a value for every attribute? | **Yes, when the variant is created**: it inherits all of its product's attributes and needs a value for each. An attribute assigned to the product *later* is left empty on existing variants until an admin sets it. |
| 12 | Must variants of a product differ? | **Yes**: no two variants of a product may have exactly the same attribute values, or nothing tells them apart. So a product with no attributes has exactly one variant. Variant codes are unique within their product. |
| 13 | Which variant a purchase uses | **Each product has exactly one default variant.** Creating an estimation charges the Estimation product's **default** variant. A credit sale names the variant, with the default preselected in the UIs. |
| 14 | Removing an attribute from a product | **Refused while any of its variants has a value for it** (the values would lose their meaning). Otherwise allowed. |
| 15 | What an attribute value is | **Plain text.** Typed values (number, date, a fixed list) can come later without reshaping the tables. |

## Entity relationship diagram

**Solid lines are real foreign keys. Dashed lines are references with no foreign key**: a
snapshot copy, a polymorphic reference, or a party id pointing into an identity database. All
tables are in `cms_blazor` except `CONSUMER` (`cms_consumer`) and `BACKOFFICE_USER`
(`cms_backoffice`), drawn only so the dashed links have somewhere to point.

### The catalogue

New tables: `CURRENCIES`, `PRODUCT_TYPES`, `UNIT_TYPES`, `ATTRIBUTES`, `PRODUCT_ATTRIBUTES`,
`PRODUCT_VARIANTS`, `VARIANT_ATTRIBUTE_VALUES`. `PRODUCT_PRICES` is renamed `VARIANT_PRICES` and
reshaped. `PRODUCTS` has a type instead of the enum.

```mermaid
erDiagram
    CURRENCIES {
        uuid Id PK
        string Code UK "AUD, USD, CREDIT - never changes"
        string Name
        string Symbol
        int DecimalPlaces
        bool IsInternal "true only for CREDIT, exactly one"
        bool IsActive
    }
    PRODUCT_TYPES {
        uuid Id PK
        string Code UK "ESTIMATION, CREDIT - never changes"
        string Name
        string Description
        uuid CurrencyId FK "payment currency, locked once the type has products"
        uuid UnitTypeId FK "the ONE unit it is sold in, locked once the type has products"
        bool IsActive
    }
    UNIT_TYPES {
        uuid Id PK
        string Code UK "EACH, POINT - master data, never changes"
        string Name
        bool IsActive
    }
    ATTRIBUTES {
        uuid Id PK
        string Code UK "never changes"
        string Name
        bool IsActive
    }
    PRODUCTS {
        uuid Id PK
        string Code UK "ESTIMATION, CREDIT - never changes"
        string Name
        string Description
        uuid ProductTypeId FK "never changes"
        bool IsActive
    }
    PRODUCT_ATTRIBUTES {
        uuid Id PK
        uuid ProductId FK "alternate key with AttributeId"
        uuid AttributeId FK "the attributes this product's variants carry"
    }
    PRODUCT_VARIANTS {
        uuid Id PK
        uuid ProductId FK
        string Code "unique within its product"
        string Name
        bool IsDefault "exactly one per product"
        bool IsActive
    }
    VARIANT_ATTRIBUTE_VALUES {
        uuid Id PK
        uuid VariantId FK "unique with AttributeId"
        uuid AttributeId FK
        uuid ProductId FK "attribute must be assigned to the variant's product"
        string Value "plain text"
    }
    VARIANT_PRICES {
        uuid Id PK
        uuid VariantId FK "one current price per variant"
        decimal Amount "the type's currency per one of the type's unit"
        datetime EffectiveFrom
        datetime EffectiveTo "null = current, one current per variant"
    }

    CURRENCIES ||--o{ PRODUCT_TYPES : "is the payment currency of"
    UNIT_TYPES ||--o{ PRODUCT_TYPES : "is the unit of"
    PRODUCT_TYPES ||--o{ PRODUCTS : "classifies"
    PRODUCTS ||--o{ PRODUCT_ATTRIBUTES : "is assigned"
    ATTRIBUTES ||--o{ PRODUCT_ATTRIBUTES : "is assigned to"
    PRODUCTS ||--|{ PRODUCT_VARIANTS : "has"
    PRODUCT_VARIANTS ||--o{ VARIANT_ATTRIBUTE_VALUES : "has values"
    PRODUCT_ATTRIBUTES ||--o{ VARIANT_ATTRIBUTE_VALUES : "is valued by"
    PRODUCT_VARIANTS ||--o{ VARIANT_PRICES : "is priced by"
```

### The money

Changed: `TRANSACTIONS` gains the currency, product-type, unit-type and **variant** snapshot
columns (it already has product and unit-price ones). A purchase is a transaction; there is no
purchase table.

```mermaid
erDiagram
    TRANSACTIONS {
        uuid Id PK
        string TransactionType "Deposit, Paid, ..."
        string Status "Pending, Processing, Completed, Cancelled"
        decimal Quantity "points for a credit sale, 1 for an estimation"
        decimal Amount "total, in CurrencyCode"
        string ReferenceEntityType "Estimation for a purchase"
        uuid ReferenceEntityId "polymorphic - no FK"
        string CurrencyCode "snapshot - CREDIT or AUD"
        string ProductCode "snapshot"
        string ProductName "snapshot"
        string ProductTypeCode "snapshot"
        string ProductTypeName "snapshot"
        string VariantCode "snapshot"
        string VariantName "snapshot"
        jsonb VariantAttributes "snapshot - code, name, value of each attribute"
        string UnitTypeCode "snapshot"
        string UnitTypeName "snapshot"
        decimal UnitPrice "snapshot - price of one unit then"
    }
    TRANSACTION_PARTIES {
        uuid Id PK
        uuid TransactionId FK "unique"
        uuid FromPartyId "no FK"
        string FromPartyType "Consumer or BackOfficeUser"
        string FromPartyFullName "snapshot"
        uuid ToPartyId "no FK - null for an estimation purchase"
        string ToPartyType
        string ToPartyFullName "snapshot"
    }
    TRANSACTION_PAYMENTS {
        uuid Id PK
        uuid TransactionId FK "unique"
        uuid PaymentMethodId FK
        uuid PayerId "no FK"
        string PayerType
        string Status
    }
    TRANSACTION_HISTORIES {
        uuid Id PK
        uuid TransactionId FK
        string Status
        string TransactionType
    }
    PAYMENT_METHODS {
        uuid Id PK
        uuid OwnerId "no FK"
        string OwnerType "Consumer or BackOfficeUser"
        string PaymentType
        string Status
        string DisplayName
    }
    CREDITS {
        uuid Id PK
        uuid OwnerId "no FK - unique with OwnerType"
        string OwnerType "always Consumer"
        decimal Balance "in the internal CREDIT currency"
        decimal Reserved
    }
    CREDIT_HISTORIES {
        uuid Id PK
        uuid CreditId FK
        uuid TransactionId "no FK - null for a manual adjustment"
        string TransactionType "Incoming or Outgoing"
        decimal Amount
        decimal BalanceAfter
        string Reason
    }
    FUNDS {
        uuid Id PK
        uuid OwnerId "no FK - unique with OwnerType"
        string OwnerType "always BackOfficeUser"
        decimal Balance "in the internal CREDIT currency"
        decimal Reserved
    }
    FUND_HISTORIES {
        uuid Id PK
        uuid FundId FK
        uuid TransactionId "no FK - null for the seeded opening balance"
        string TransactionType "Incoming or Outgoing"
        decimal Amount
        decimal BalanceAfter
        string Reason
    }
    ESTIMATIONS {
        uuid Id PK
        uuid OwnerId "no FK - the consumer"
    }
    PRODUCT_VARIANTS {
        uuid Id PK
        string Code "unique within its product"
    }
    CONSUMER {
        uuid Id PK "cms_consumer"
    }
    BACKOFFICE_USER {
        uuid Id PK "cms_backoffice"
    }

    TRANSACTIONS ||--|| TRANSACTION_PARTIES : "is between"
    TRANSACTIONS ||--o| TRANSACTION_PAYMENTS : "is settled by - none for an estimation purchase"
    TRANSACTIONS ||--|{ TRANSACTION_HISTORIES : "logs its status in"
    PAYMENT_METHODS ||--o{ TRANSACTION_PAYMENTS : "pays"
    CREDITS ||--o{ CREDIT_HISTORIES : "records moves in"
    FUNDS ||--o{ FUND_HISTORIES : "records moves in"

    TRANSACTIONS |o..o{ CREDIT_HISTORIES : "moved credits in"
    TRANSACTIONS |o..o{ FUND_HISTORIES : "moved funds in"
    TRANSACTIONS }o..o| ESTIMATIONS : "bought - reference"
    TRANSACTIONS }o..o| PRODUCT_VARIANTS : "snapshot of - by product and variant code"
    CONSUMER ||..o| CREDITS : "owns"
    BACKOFFICE_USER ||..o| FUNDS : "owns"
    CONSUMER ||..o{ PAYMENT_METHODS : "owns"
    BACKOFFICE_USER ||..o{ PAYMENT_METHODS : "owns"
    CONSUMER ||..o{ TRANSACTION_PARTIES : "is a party to"
    BACKOFFICE_USER ||..o{ TRANSACTION_PARTIES : "is a party to"
    CONSUMER ||..o{ ESTIMATIONS : "owns"
```

## Part 1 — The catalogue

All in `Database.Cms`, all admin-managed. The diagram above is the schema. What it enforces:

- **Currencies**: `Code` is unique and never changes (ISO 4217, plus the internal `CREDIT`).
  **Exactly one internal currency**, by a partial unique index on `IsInternal`. No exchange rates:
  nothing converts between currencies.
- **Unit types** (*revised*): master data like currencies — `Code` unique and never changes.
- **Product types**: each has exactly one currency and exactly one unit type, both locked once the
  type has products (decision 2, extended to the unit).
- **Attributes**: a master list (`Code` unique and never changes, `Name`, `IsActive`). An attribute
  means nothing on its own until it's assigned to a product.
- **Products**: the `ProductType` enum column is replaced by `ProductTypeId`. The enum is deleted,
  and code finds types, units, currencies and variants by code constants, as it already finds
  products by `ProductCodes`.
- **Product attributes** (`ProductId`, `AttributeId`): which attributes a product's variants carry.
  Assigned when the product is created, and can be added or removed later (decision 14).
- **Variants**: every product has at least one, and **exactly one default** (partial unique index
  on `ProductId` where `IsDefault`). Codes are unique within their product.
- **Variant attribute values**: one value per variant per attribute. The composite FKs
  (`VariantId`, `ProductId`) → `ProductVariants`(`Id`, `ProductId`) and (`ProductId`,
  `AttributeId`) → `ProductAttributes` mean **a variant can only hold values for attributes
  assigned to its own product**, even in the database. Each variant needs a value for every
  attribute when it's created (decision 11), and variants of a product must differ (decision 12),
  which the handler enforces.
- **Variant prices**: **one price history per variant** (*revised*). The rules are unchanged: never
  edited in place, setting one closes the current row, and at most one current price per variant,
  by a partial unique index where `EffectiveTo` is null. `Amount` is in the product type's currency,
  per one of its unit.
- **Seed** (migrations):
  - currencies `CREDIT` (internal), `AUD` and `USD`;
  - product types `ESTIMATION` (paid in `CREDIT`) and `CREDIT` (paid in `AUD`);
  - unit types `EACH` (Estimation) and `POINT` (Credit);
  - the `ESTIMATION` product with its default variant `STANDARD` at **10 CR per Each**;
  - a new `CREDIT` product with its default variant `STANDARD` at **1.00 AUD per Point**.

  No attributes are seeded; both products start without any.
- **Creating an estimation** charges the `ESTIMATION` product's **default variant's** current price
  **per Each**, in `CREDIT`. If there's no such price, or the product, variant, type, unit or
  currency is inactive, it's refused as "not available", as today.
- **Transaction snapshot**, as in the diagram, adds `CurrencyCode`,
  `ProductTypeCode`/`ProductTypeName`, `VariantCode`/`VariantName`, `VariantAttributes` (a `jsonb`
  list of each attribute's code, name and value at that moment), and `UnitTypeCode`/`UnitTypeName`.
  These sit next to the existing product and price copies. All are copies, never foreign keys.
- **BackOffice API**, Admin only:

  | Resource | Endpoints |
  | --- | --- |
  | Currencies | `api/currencies/v1`: list, get, create, update (name, symbol, decimal places, active) |
  | Unit types | `api/unittypes/v1`: list, get, create, update (name, active) — *revised: master data* |
  | Product types | `api/producttypes/v1`: list (with unit and currency), get, create, update (`currencyId`, `unitTypeId`) |
  | Attributes | `api/attributes/v1`: list, get, create, update (name, active) |
  | Products | `api/products/v1`: list, get (with attributes, variants and each variant's current price), create (type, attributes, and a first variant with its values and a price), update (name, description, active); `POST .../{id}/attributes`, `DELETE .../{id}/attributes/{attributeId}` |
  | Variants | `api/products/v1/{id}/variants`: list, create (code, name, a value for each product attribute), update (name, active, default, values) |
  | Variant prices | `api/products/v1/{id}/variants/{variantId}/prices`: history, and set `{ amount }` |

- **BackOffice UI**: new *Currencies*, *Unit Types*, *Product Types* and *Attributes* pages. On *Products*:
  - pick the type and assign attributes when creating a product;
  - each product lists its variants, each with its attribute values, a *default* badge, its current
    price (or "not on sale"), *Set price* and history;
  - add or edit a variant with a value per attribute.

  Prices always show their currency and unit, e.g. "10 CR per Each" and "1.00 AUD per Point".

Part 1 is independent of decisions 3–7, so it can ship on its own if you want to settle part 2
separately.

## Part 2 — Selling credits (assuming the recommendations)

One transaction shape for both ways of selling:

- `TransactionType.Deposit`, **from the seller admin** (the credits leave their `Funds`) **to the
  consumer** (the credits arrive in their `Credits`).
- `TransactionPayment` names **the consumer's own payment method**, with the consumer as payer.
- Snapshot of the chosen **variant of the `CREDIT` product**: `Quantity` = points, `UnitPrice` =
  that variant's current price **per Point**, `Amount` = money total, `CurrencyCode` = `AUD`, plus
  the variant's code, name and attribute values.
- **Created Pending**: the seller's funds are held for `Quantity` credits. **Completed** moves
  `Quantity` credits from the seller's funds to the consumer's credits, with an `Outgoing` and an
  `Incoming` ledger row as today. **Cancelled** releases the hold.

**The ledger rule** lives in one place (`PartyLedgerExtensions` / `UpdateTransactionStatusCommandHandler`)
and is decided by the snapshotted currency, never guessed:

- If the transaction's currency is the internal one, the ledgers move `Amount`. That covers an
  estimation purchase, and deposits and top-ups in credits.
- If it's a real currency, the ledgers move the credits delivered: `Quantity` points = credits
  (decision 3). The money is recorded but never enters a ledger.

The two entry points:

1. **Admin sells** — `POST /api/transactions/v1/deposit` for a consumer recipient becomes
   `{ toPartyId, paymentMethodId (the consumer's), variantId, points }`, and the seller is the
   calling admin. Admin → admin top-ups keep today's request and behaviour. The BackOffice deposit
   card becomes "sell credits": pick the consumer's payment method and a Credit variant (default
   preselected), enter points, see the price and total in its currency.
2. **Consumer buys** — new PublicSite `POST /api/credits/v1/purchase`
   `{ paymentMethodId, variantId, points }`. The seller is the configured platform account
   (`CreditSales:SellerBackOfficeUserId`, default the bootstrap admin). It stays Pending until an
   admin completes it in the BackOffice.
   - Also `GET /api/products/v1/credit`: the Credit product's active variants, with their
     attributes and current price per Point.
   - Consumer payment-method endpoints on the PublicSite: `GET`, `POST` and `DELETE /api/paymentmethods/v1`.
   - A PublicSite *Buy credits* page and a *My payment methods* section. The estimate tool's price
     line shows its currency ("10 CR").

## Migrations

The uncommitted product migrations were regenerated as `AddProductCatalogue` (every catalogue
table, with `ProductPrices` replaced by `VariantPrices` — a clean create, not a rename, since
nothing was committed — plus the nullable transaction snapshot columns) and `SeedProductCatalogue`
(embedded SQL `Sql/Products/create_product_catalogue.sql`: currencies, types, units, both products
and their default variants and prices).

## Tests

- **E2E, part 1**:
  - **Currencies**: round trip, including that a second internal currency is refused.
  - **Product types**: round trip, including changing the currency before the type has products
    and being refused after.
  - **Attributes**: round trip.
  - **Products and variants**:
    - create a product with attributes and a first variant;
    - add a second variant with different values;
    - a variant with the same values as another is refused (decision 12);
    - a variant missing a value, or with a value for an attribute not assigned to its product, is
      refused;
    - removing an attribute that variants have values for is refused (decision 14);
    - exactly one default variant.
  - **Variant prices**:
    - repricing one variant leaves the other variants alone;
    - a variant can't be bought while it has no current price.
  - **Product types**: the unit and currency switch freely before the type has products, and are
    both refused after.
  - **Estimation purchase**: charges the default variant and snapshots its code, name, attributes,
    type, unit and currency.
- **E2E, part 2**:
  - an admin sale holds the seller's funds, and completing it moves `Quantity` credits while the
    transaction records the AUD amount and the variant;
  - a consumer purchase stays Pending until an admin completes it;
  - the consumer's payment-method round trip, including that a consumer can't use or delete
    someone else's method.
  - `E2EFixture.FundConsumerAsync` becomes a credit sale, so the whole suite exercises the new
    path.
- **bUnit**: the *Currencies*, *Product Types* and *Attributes* pages, and variant and price
  management on *Products*.

## Verification

1. Build is clean, and `IDE0005` shows only the two existing warnings.
2. Review the regenerated migration:
   - every table and composite FK in the diagram is present;
   - the partial unique indexes: one internal currency, one default variant per product, and one
     current price per variant and unit;
   - `ProductPrices` is gone;
   - the snapshot columns are nullable.
3. Rebuild the stack; `migrate` exits 0; the seeded catalogue is present.
4. The E2E and bUnit suites pass.
5. Render the new BackOffice and PublicSite pages as a signed-in user, create a product with
   attributes and two variants priced differently, and walk through one admin sale and one
   consumer purchase from creation to completion.
