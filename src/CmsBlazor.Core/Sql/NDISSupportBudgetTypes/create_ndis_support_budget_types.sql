-- Seeds the 4 official NDIS plan budget types and their mapping to the 21 NDIS support category
-- numbers, from support-budget.csv. Master data -- not user-editable, and not read from the NDIS
-- catalogue XLSX itself; NDISSupportCatalogueImportProcessor looks up this mapping (by
-- SupportCategoryNumber) to populate NDISSupportCategoryEntity.SupportBudgetCode on every import.
-- Budget types are inserted before the category mapping since the mapping's SupportBudgetCode is a
-- real foreign key to NDISSupportBudgetTypes.Code (see NDISSupportBudgetTypeCategoryEntity's own
-- comment for why SupportCategoryNumber is deliberately NOT also a foreign key).
-- Idempotent: safe to re-run (every INSERT is ON CONFLICT DO NOTHING).

INSERT INTO cms."NDISSupportBudgetTypes"
    ("Id", "Code", "Name", "Description", "IsDeleted", "DeletedAt", "DeletedBy", "CreatedDate", "CreatedBy", "ModifiedDate", "ModifiedBy")
VALUES
    (gen_random_uuid(), 'Core', 'Core', 'Everyday supports, personal assistance, community participation and home/living supports.', false, NULL, NULL, now(), NULL, NULL, NULL),
    (gen_random_uuid(), 'CapacityBuilding', 'Capacity Building', 'Supports that build skills, independence, coordination, employment, therapy and choice/control.', false, NULL, NULL, now(), NULL, NULL, NULL),
    (gen_random_uuid(), 'Capital', 'Capital', 'Assistive technology, home modifications, SDA and AT repair/rental.', false, NULL, NULL, now(), NULL, NULL, NULL),
    (gen_random_uuid(), 'Recurring', 'Recurring', 'Regular recurring transport funding.', false, NULL, NULL, now(), NULL, NULL, NULL)
ON CONFLICT ("Code") DO NOTHING;

INSERT INTO cms."NDISSupportBudgetTypeCategories"
    ("Id", "SupportBudgetCode", "SupportCategoryNumber", "IsDeleted", "DeletedAt", "DeletedBy", "CreatedDate", "CreatedBy", "ModifiedDate", "ModifiedBy")
VALUES
    (gen_random_uuid(), 'Core', 1, false, NULL, NULL, now(), NULL, NULL, NULL),
    (gen_random_uuid(), 'Core', 2, false, NULL, NULL, now(), NULL, NULL, NULL),
    (gen_random_uuid(), 'Core', 3, false, NULL, NULL, now(), NULL, NULL, NULL),
    (gen_random_uuid(), 'Core', 4, false, NULL, NULL, now(), NULL, NULL, NULL),
    (gen_random_uuid(), 'Core', 16, false, NULL, NULL, now(), NULL, NULL, NULL),
    (gen_random_uuid(), 'Core', 21, false, NULL, NULL, now(), NULL, NULL, NULL),
    (gen_random_uuid(), 'CapacityBuilding', 7, false, NULL, NULL, now(), NULL, NULL, NULL),
    (gen_random_uuid(), 'CapacityBuilding', 8, false, NULL, NULL, now(), NULL, NULL, NULL),
    (gen_random_uuid(), 'CapacityBuilding', 9, false, NULL, NULL, now(), NULL, NULL, NULL),
    (gen_random_uuid(), 'CapacityBuilding', 10, false, NULL, NULL, now(), NULL, NULL, NULL),
    (gen_random_uuid(), 'CapacityBuilding', 11, false, NULL, NULL, now(), NULL, NULL, NULL),
    (gen_random_uuid(), 'CapacityBuilding', 12, false, NULL, NULL, now(), NULL, NULL, NULL),
    (gen_random_uuid(), 'CapacityBuilding', 13, false, NULL, NULL, now(), NULL, NULL, NULL),
    (gen_random_uuid(), 'CapacityBuilding', 14, false, NULL, NULL, now(), NULL, NULL, NULL),
    (gen_random_uuid(), 'CapacityBuilding', 15, false, NULL, NULL, now(), NULL, NULL, NULL),
    (gen_random_uuid(), 'CapacityBuilding', 20, false, NULL, NULL, now(), NULL, NULL, NULL),
    (gen_random_uuid(), 'Capital', 5, false, NULL, NULL, now(), NULL, NULL, NULL),
    (gen_random_uuid(), 'Capital', 6, false, NULL, NULL, now(), NULL, NULL, NULL),
    (gen_random_uuid(), 'Capital', 17, false, NULL, NULL, now(), NULL, NULL, NULL),
    (gen_random_uuid(), 'Capital', 19, false, NULL, NULL, now(), NULL, NULL, NULL),
    (gen_random_uuid(), 'Recurring', 18, false, NULL, NULL, now(), NULL, NULL, NULL)
ON CONFLICT ("SupportBudgetCode", "SupportCategoryNumber") DO NOTHING;
