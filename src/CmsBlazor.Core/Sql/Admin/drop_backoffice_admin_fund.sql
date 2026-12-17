-- Removes the bootstrap admin's seeded fund. Its ledger rows go with it (ON DELETE CASCADE).
DELETE FROM cms."Funds" WHERE "Id" = '79f0b595-25bd-4485-842c-02bcdb72246d';
