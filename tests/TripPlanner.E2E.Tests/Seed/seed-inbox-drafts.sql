-- E2E seed: pending Inbox drafts for the signed-in test account, so InboxReviewFlowTests have cards in every group.
--
-- Local development database only. Idempotent: it removes its own earlier rows first (all use the sender
-- e2e-seed@example.test), then inserts fresh ones. Run it, for example, with the Aspire Postgres container:
--
--   Get-Content tests/TripPlanner.E2E.Tests/Seed/seed-inbox-drafts.sql | docker exec -i <postgres-container> sh -c `
--     'PGPASSWORD="$POSTGRES_PASSWORD" psql -U "$POSTGRES_USER" -d tripplanner -v ON_ERROR_STOP=1 -v owner_email=you@example.com'
--
-- Expected result in the Inbox (it needs the owner's "2025 Orlando" and "2027 Orlando"-style trips; adjust the dates below
-- to a trip your account owns if it has none that match):
--   Ready to add   : two item drafts that fall inside exactly one trip leg (2 are needed for the bulk button)
--   Needs a choice : an item draft inside a trip's dates that no leg covers
--   Needs details  : an item draft with no start date
--
-- Remove everything this script added with:  delete from inbox_emails where sender = 'e2e-seed@example.test';
-- (parsed_item_drafts rows go with it through the foreign key, or delete them first if your schema does not cascade.)

\set ON_ERROR_STOP on

begin;

delete from parsed_item_drafts where inbox_email_id in (select inbox_email_id from inbox_emails where sender = 'e2e-seed@example.test');
delete from inbox_emails where sender = 'e2e-seed@example.test';

create temp table seed_owner on commit drop as
    select user_id from users where lower(email) = lower(:'owner_email');

do $$
begin
    if (select count(*) from seed_owner) <> 1 then
        raise exception 'owner_email did not match exactly one user';
    end if;
end $$;

create temp table seed_rows (
    n int, subject text, item_type text, title text, location text,
    start_local timestamp, start_tz text, end_local timestamp, end_tz text, code text
) on commit drop;

insert into seed_rows values
    (1, 'E2E seed: dinner reservation',  'reservation', 'Seed dinner at Il Giardino', '1 Harbor Way, Orlando, FL',
        timestamp '2027-01-15 19:00', 'America/New_York', timestamp '2027-01-15 21:00', 'America/New_York', 'SEED-READY-1'),
    (2, 'E2E seed: theme park tickets',  'activity',    'Seed theme park day',        'Orlando, FL',
        timestamp '2027-01-16 10:00', 'America/New_York', timestamp '2027-01-16 18:00', 'America/New_York', 'SEED-READY-2'),
    (3, 'E2E seed: checkout lunch',      'reservation', 'Seed lunch before the flight', 'Airport Rd, Orlando, FL',
        timestamp '2025-04-24 12:00', 'America/New_York', timestamp '2025-04-24 13:00', 'America/New_York', 'SEED-CHOICE-1'),
    (4, 'E2E seed: booking with no date', 'activity',   'Seed booking with no date',  null,
        null, null, null, null, 'SEED-DETAILS-1');

insert into inbox_emails (inbox_email_id, user_id, sender, subject, body_text, received_at, dedupe_hash, parse_status, recipient)
select gen_random_uuid(), o.user_id, 'e2e-seed@example.test', r.subject,
       'Seeded for end-to-end tests. Safe to delete.', now(), 'e2e-seed-' || r.n || '-' || gen_random_uuid(), 'parsed', 'inbox@example.test'
from seed_rows r cross join seed_owner o;

insert into parsed_item_drafts (inbox_email_id, user_id, item_type, title, location, start_local, start_timezone_id,
                                end_local, end_timezone_id, confirmation_code, confidence, review_status, proposed_outcome)
select e.inbox_email_id, e.user_id, r.item_type, r.title, r.location, r.start_local, r.start_tz,
       r.end_local, r.end_tz, r.code, 0.9, 'pending_review', 'item'
from seed_rows r
join inbox_emails e on e.sender = 'e2e-seed@example.test' and e.subject = r.subject;

commit;

select review_status, count(*) as seeded_drafts
from parsed_item_drafts
where inbox_email_id in (select inbox_email_id from inbox_emails where sender = 'e2e-seed@example.test')
group by review_status;
