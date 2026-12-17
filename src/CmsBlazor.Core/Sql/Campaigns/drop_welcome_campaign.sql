-- Removes the WELCOME campaign create_welcome_campaign.sql seeded -- but only while nobody has earned
-- anything from it: a redemption (and the Reward transaction that paid it) is history, and deleting
-- the campaign under it would lose it. Refuses rather than silently dropping value.

DO $$
BEGIN
    IF EXISTS (SELECT 1 FROM cms."RewardRedemptions" WHERE "CampaignId" = 'd24dfe29-7e5d-4cff-967c-bddfad3621c6') THEN
        RAISE EXCEPTION 'The WELCOME campaign has issued redemptions; it can''t be removed. End it instead.';
    END IF;
END $$;

-- Rules, reward events and status history go with it (cascades).
DELETE FROM cms."Campaigns" WHERE "Id" = 'd24dfe29-7e5d-4cff-967c-bddfad3621c6';
