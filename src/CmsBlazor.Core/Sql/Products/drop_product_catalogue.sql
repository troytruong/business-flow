-- Removes the seeded catalogue, children first. Transactions are unaffected: each keeps its own
-- snapshot of what it bought.
DELETE FROM cms."VariantPrices"   WHERE "Id" IN ('e3ef0232-8aed-4f08-b35c-a6032067964b', '7bb80913-9b5d-4a92-9927-f20df305d98c');
DELETE FROM cms."ProductVariants" WHERE "Id" IN ('167becd2-e1ee-4bf2-af85-dfd0115156a8', 'cb344aca-691b-44af-93e5-7cafea98c4d3');
DELETE FROM cms."Products"        WHERE "Id" IN ('f030953f-f46f-41d4-81df-26476ef9ff65', '42c46e97-7021-4d00-af67-b724dc07b5fb');
DELETE FROM cms."ProductTypes"    WHERE "Id" IN ('28c3b5d1-1734-4a03-a6d6-94ffbb3149d3', '7d99b3fd-e7ae-4d0c-8bee-1c7cafff80ba');
DELETE FROM cms."UnitTypes"       WHERE "Id" IN ('8887ebbf-b0ba-44d3-a577-b46578db0b4c', 'dc6ee33c-8b04-448e-92c3-446818e40550');
DELETE FROM cms."Currencies"      WHERE "Id" IN ('36d91582-e680-4789-aac1-75918b84d92d', '99e85cce-0805-4394-bb79-3353bcd35360', '6f8a3d3e-90b9-48bf-9b04-394563ca1771');
