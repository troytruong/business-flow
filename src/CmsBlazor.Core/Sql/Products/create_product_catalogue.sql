-- The product catalogue every environment starts with. Code finds each row by its code
-- (ProductCodes, ProductTypeCodes, UnitTypeCodes, CurrencyCodes, VariantCodes), so these always exist.
--
--   currencies     CREDIT (internal -- what the Credits/Funds ledgers hold), AUD, USD
--   unit types     EACH, POINT
--   product types  ESTIMATION (paid in CREDIT per EACH), CREDIT (paid in AUD per POINT)
--   products       ESTIMATION -- charged every time a consumer creates an estimation
--                  CREDIT     -- sold to consumers for money; 1 point = 1 credit
--   variants       each product's default STANDARD variant, no attributes
--   prices         ESTIMATION/STANDARD: 10.00 (CREDIT per EACH); CREDIT/STANDARD: 1.00 (AUD per POINT)
--
-- Idempotent: every insert is ON CONFLICT DO NOTHING on a fixed id, so re-running adds nothing.

INSERT INTO cms."Currencies" ("Id", "Code", "Name", "Symbol", "DecimalPlaces", "IsInternal", "IsActive", "CreatedDate", "CreatedBy", "ModifiedDate", "ModifiedBy")
VALUES
    ('36d91582-e680-4789-aac1-75918b84d92d',  'CREDIT', 'Credit',            'CR', 2, true,  true, now(), NULL, now(), NULL),
    ('99e85cce-0805-4394-bb79-3353bcd35360', 'AUD',    'Australian Dollar', '$', 2, false, true, now(), NULL, now(), NULL),
    ('6f8a3d3e-90b9-48bf-9b04-394563ca1771', 'USD',    'US Dollar',         '$', 2, false, true, now(), NULL, now(), NULL)
ON CONFLICT ("Id") DO NOTHING;

INSERT INTO cms."UnitTypes" ("Id", "Code", "Name", "IsActive", "CreatedDate", "CreatedBy", "ModifiedDate", "ModifiedBy")
VALUES
    ('8887ebbf-b0ba-44d3-a577-b46578db0b4c', 'EACH',  'Each',  true, now(), NULL, now(), NULL),
    ('dc6ee33c-8b04-448e-92c3-446818e40550', 'POINT', 'Point', true, now(), NULL, now(), NULL)
ON CONFLICT ("Id") DO NOTHING;

INSERT INTO cms."ProductTypes" ("Id", "Code", "Name", "Description", "CurrencyId", "UnitTypeId", "IsActive", "CreatedDate", "CreatedBy", "ModifiedDate", "ModifiedBy")
VALUES
    ('28c3b5d1-1734-4a03-a6d6-94ffbb3149d3', 'ESTIMATION', 'Estimation', 'Creating NDIS support estimations, paid in credits.', '36d91582-e680-4789-aac1-75918b84d92d', '8887ebbf-b0ba-44d3-a577-b46578db0b4c', true, now(), NULL, now(), NULL),
    ('7d99b3fd-e7ae-4d0c-8bee-1c7cafff80ba', 'CREDIT',     'Credit',     'Credits sold to consumers for money.',                '99e85cce-0805-4394-bb79-3353bcd35360', 'dc6ee33c-8b04-448e-92c3-446818e40550', true, now(), NULL, now(), NULL)
ON CONFLICT ("Id") DO NOTHING;

INSERT INTO cms."Products" ("Id", "Code", "Name", "Description", "ProductTypeId", "IsActive", "IsDeleted", "DeletedAt", "DeletedBy", "CreatedDate", "CreatedBy", "ModifiedDate", "ModifiedBy")
VALUES
    ('f030953f-f46f-41d4-81df-26476ef9ff65', 'ESTIMATION', 'Estimation', 'Creating one NDIS support estimation.', '28c3b5d1-1734-4a03-a6d6-94ffbb3149d3', true, false, NULL, NULL, now(), NULL, now(), NULL),
    ('42c46e97-7021-4d00-af67-b724dc07b5fb', 'CREDIT',     'Credits',    'Credits to spend on estimations.',      '7d99b3fd-e7ae-4d0c-8bee-1c7cafff80ba', true, false, NULL, NULL, now(), NULL, now(), NULL)
ON CONFLICT ("Id") DO NOTHING;

INSERT INTO cms."ProductVariants" ("Id", "ProductId", "Code", "Name", "IsDefault", "IsActive", "CreatedDate", "CreatedBy", "ModifiedDate", "ModifiedBy")
VALUES
    ('167becd2-e1ee-4bf2-af85-dfd0115156a8', 'f030953f-f46f-41d4-81df-26476ef9ff65', 'STANDARD', 'Standard', true, true, now(), NULL, now(), NULL),
    ('cb344aca-691b-44af-93e5-7cafea98c4d3', '42c46e97-7021-4d00-af67-b724dc07b5fb', 'STANDARD', 'Standard', true, true, now(), NULL, now(), NULL)
ON CONFLICT ("Id") DO NOTHING;

INSERT INTO cms."VariantPrices" ("Id", "VariantId", "Amount", "EffectiveFrom", "EffectiveTo", "CreatedDate", "CreatedBy", "ModifiedDate", "ModifiedBy")
VALUES
    ('e3ef0232-8aed-4f08-b35c-a6032067964b', '167becd2-e1ee-4bf2-af85-dfd0115156a8', 10.00, now(), NULL, now(), NULL, now(), NULL),
    ('7bb80913-9b5d-4a92-9927-f20df305d98c', 'cb344aca-691b-44af-93e5-7cafea98c4d3',  1.00, now(), NULL, now(), NULL, now(), NULL)
ON CONFLICT ("Id") DO NOTHING;
