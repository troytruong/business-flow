-- The standing WELCOME campaign: every consumer who registers gets 200 credits, once (by account
-- and by email address) -- something to spend on creating their first estimations.
--
-- It's an ordinary campaign (see the campaigns skill): Active from the moment this runs, one rule
-- reacting to every registration (no conditions), one once-per-consumer reward event. Nothing is
-- retroactive -- the engine only rewards registrations from when its status history says it was
-- Active -- and admins can pause, end or clone it like any other.
--
-- Its FUNDER is the bootstrap admin (the fixed id create_backoffice_admin.sql gives it), whose AUD
-- budget SeedBackOfficeAdminFund/ReplaceFundsWithBudgets opened: each 200 credits costs 200 x the
-- Credit product's AUD price from that budget. This runs against cms_blazor, while the admin lives in
-- cms_backoffice, so it can't check the admin exists. Idempotent on the campaign's unique code.

WITH campaign AS (
    INSERT INTO cms."Campaigns"
        ("Id", "Code", "Name", "Description", "CurrencyCode", "FunderId", "FunderType", "FunderFullName",
         "StartsAt", "EndsAt", "MaxRedemptions", "IssuedRedemptions", "Status",
         "CreatedDate", "CreatedBy", "ModifiedDate", "ModifiedBy")
    VALUES
        ('d24dfe29-7e5d-4cff-967c-bddfad3621c6', 'WELCOME', 'Welcome credits',
         '200 free credits for every new consumer, to try creating estimations.', 'AUD',
         'dd7b7c75-276c-43ea-94e9-2e0aafd5ed8c', 'BackOfficeUser', 'System Administrator',
         now(), NULL, NULL, 0, 'Active',
         now(), NULL, now(), NULL)
    ON CONFLICT ("Code") DO NOTHING
    RETURNING "Id"
),
history AS (
    INSERT INTO cms."CampaignStatusHistories"
        ("Id", "CampaignId", "Status", "ChangedAt", "CreatedDate", "CreatedBy", "ModifiedDate", "ModifiedBy")
    SELECT gen_random_uuid(), "Id", 'Active', now(), now(), NULL, now(), NULL
    FROM campaign
),
rule AS (
    INSERT INTO cms."CampaignRules"
        ("Id", "CampaignId", "Name", "TriggerType", "Priority", "CreatedDate", "CreatedBy", "ModifiedDate", "ModifiedBy")
    SELECT '26d68cdc-f134-4350-8831-bab48c0b171a', "Id", 'Every new consumer', 'ConsumerRegistered', 1, now(), NULL, now(), NULL
    FROM campaign
    RETURNING "Id"
)
INSERT INTO cms."CampaignRewardEvents"
    ("Id", "RuleId", "Name", "RewardType", "Points", "OncePerConsumer", "CreatedDate", "CreatedBy", "ModifiedDate", "ModifiedBy")
SELECT 'c8668db7-dbef-405b-bb90-977602a6e69d', "Id", 'Welcome credits', 'GrantCredits', 200, true, now(), NULL, now(), NULL
FROM rule;
