-- E2E seed: 35 trip updates on one trip, for TripUpdatesOverviewFlowTests (it needs a trip with at least 30 updates covering
-- the Audit, Leg, Item, Share and Note categories).
--
-- Local development database only; point it at the throwaway fixture trip (the one in TRIPPLANNER_E2E_TRIP_ID), not a real trip.
-- Idempotent: it removes its own earlier rows (actor_display_name 'E2E Seed') on that trip first.
--
--   Get-Content tests/TripPlanner.E2E.Tests/Seed/seed-trip-updates.sql | docker exec -i <postgres-container> sh -c `
--     'PGPASSWORD="$POSTGRES_PASSWORD" psql -U "$POSTGRES_USER" -d tripplanner -v ON_ERROR_STOP=1 -v trip_id=<trip guid>'
--
-- Remove everything it added with:  delete from trip_updates where actor_display_name = 'E2E Seed';

\set ON_ERROR_STOP on

begin;

delete from trip_updates where trip_id = :'trip_id'::uuid and actor_display_name = 'E2E Seed';

create temp table seed_items on commit drop as
    select row_number() over (order by tracked_item_id) - 1 as idx, tracked_item_id, left(title, 200) as title
    from tracked_items where trip_id = :'trip_id'::uuid;

create temp table seed_legs on commit drop as
    select row_number() over (order by trip_leg_id) - 1 as idx, trip_leg_id, left(title, 200) as title
    from trip_legs where trip_id = :'trip_id'::uuid;

do $$
begin
    if (select count(*) from seed_items) = 0 or (select count(*) from seed_legs) = 0 then
        raise exception 'the trip needs at least one item and one leg';
    end if;
end $$;

-- n mod 5: 0 item, 1 leg, 2 audit, 3 share, 4 note
insert into trip_updates (trip_update_id, trip_id, category, operation, subject_type, subject_id, subject_title, message,
                          actor_user_id, actor_display_name, workflow_source, recorded_at_utc, client_request_id)
select gen_random_uuid(),
       t.trip_id,
       case s.n % 5 when 0 then 'item' when 1 then 'leg' when 2 then 'audit' when 3 then 'share' else 'note' end,
       case s.n % 5 when 0 then 'item.updated' when 1 then 'leg.updated' when 2 then 'trip.updated' when 3 then 'share.updated' else 'note.added' end,
       case s.n % 5 when 0 then 'item' when 1 then 'leg' else 'trip' end,
       case s.n % 5 when 0 then (select tracked_item_id from seed_items where idx = (s.n / 5) % (select count(*) from seed_items))
                    when 1 then (select trip_leg_id from seed_legs where idx = (s.n / 5) % (select count(*) from seed_legs))
                    else t.trip_id end,
       case s.n % 5 when 0 then (select title from seed_items where idx = (s.n / 5) % (select count(*) from seed_items))
                    when 1 then (select title from seed_legs where idx = (s.n / 5) % (select count(*) from seed_legs))
                    else left(t.name, 200) end,
       case s.n % 5 when 0 then 'Updated a trip item.' when 1 then 'Updated a trip leg.' when 2 then 'Updated the trip details.'
                    when 3 then 'Updated who this trip is shared with.' else 'Seed note ' || s.n end,
       t.owner_user_id, 'E2E Seed', 'application',
       now() - make_interval(mins => s.n * 7),
       case s.n % 5 when 4 then gen_random_uuid() else null end
from trips t
cross join generate_series(0, 34) as s(n)
where t.trip_id = :'trip_id'::uuid;

commit;

select category, count(*) as seeded_updates
from trip_updates where trip_id = :'trip_id'::uuid and actor_display_name = 'E2E Seed'
group by category order by category;
