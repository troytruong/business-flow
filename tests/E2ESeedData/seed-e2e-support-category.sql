-- Dry-run fixture for the .claude/skills/e2e-endpoint-test skill: a single reference
-- NDISSupportCategory the E2E suite can search for by name via GET /api/ndissupportcategories/v1,
-- without any test having to create it through the API first.
-- Fixed Id/SupportCategoryNumber so tests can reference it directly instead of round-tripping
-- through a create call. SupportCategoryNumber 5001 is well outside both the real NDIS catalogue's
-- 1-15 range and the 100_000-999_999 range other E2E tests randomly generate for their own
-- throwaway categories, so it can't collide with either.
-- Idempotent: safe to re-run (ON CONFLICT DO NOTHING keyed by the natural unique key).

INSERT INTO cms."NDISSupportCategories"
    ("Id", "SupportCategoryNumber", "SupportCategoryName", "SupportCategoryNamePace", "IsDeleted", "DeletedAt", "DeletedBy", "CreatedDate", "CreatedBy", "ModifiedDate", "ModifiedBy")
VALUES
    ('55555555-5555-5555-5555-555555555501', 5001, 'Assistive Technology', 'Assistive Technology', false, NULL, NULL, now(), NULL, NULL, NULL)
ON CONFLICT ("SupportCategoryNumber") DO NOTHING;
