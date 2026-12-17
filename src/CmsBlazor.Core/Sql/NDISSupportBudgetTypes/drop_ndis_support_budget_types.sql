-- Reverses create_ndis_support_budget_types.sql. Category mappings first (they hold the foreign
-- key to NDISSupportBudgetTypes.Code), then the budget types themselves.

DELETE FROM cms."NDISSupportBudgetTypeCategories"
WHERE ("SupportBudgetCode", "SupportCategoryNumber") IN (
    ('Core', 1), ('Core', 2), ('Core', 3), ('Core', 4), ('Core', 16), ('Core', 21),
    ('CapacityBuilding', 7), ('CapacityBuilding', 8), ('CapacityBuilding', 9), ('CapacityBuilding', 10),
    ('CapacityBuilding', 11), ('CapacityBuilding', 12), ('CapacityBuilding', 13), ('CapacityBuilding', 14),
    ('CapacityBuilding', 15), ('CapacityBuilding', 20),
    ('Capital', 5), ('Capital', 6), ('Capital', 17), ('Capital', 19),
    ('Recurring', 18)
);

DELETE FROM cms."NDISSupportBudgetTypes"
WHERE "Code" IN ('Core', 'CapacityBuilding', 'Capital', 'Recurring');
