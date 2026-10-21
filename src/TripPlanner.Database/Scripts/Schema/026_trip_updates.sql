CREATE TABLE trip_updates (
    trip_update_id uuid PRIMARY KEY,
    trip_id uuid NOT NULL REFERENCES trips (trip_id) ON DELETE CASCADE,
    category text NOT NULL,
    operation text NOT NULL,
    subject_type text NOT NULL,
    subject_id uuid NOT NULL,
    subject_title text NOT NULL,
    message text NOT NULL,
    actor_user_id text NOT NULL,
    actor_display_name text NULL,
    workflow_source text NOT NULL,
    recorded_at_utc timestamptz NOT NULL,
    client_request_id uuid NULL,
    CONSTRAINT trip_updates_category_chk
        CHECK (category IN ('audit', 'leg', 'item', 'share', 'note')),
    CONSTRAINT trip_updates_operation_chk
        CHECK (operation IN (
            'note.added', 'trip.created', 'trip.updated',
            'leg.created', 'leg.updated', 'leg.deleted',
            'item.created', 'item.updated', 'item.deleted',
            'share.added', 'share.updated', 'share.removed')),
    CONSTRAINT trip_updates_subject_type_chk
        CHECK (subject_type IN ('trip', 'leg', 'item')),
    CONSTRAINT trip_updates_subject_title_chk
        CHECK (length(subject_title) BETWEEN 1 AND 200),
    CONSTRAINT trip_updates_message_chk
        CHECK (length(btrim(message)) BETWEEN 1 AND 4000),
    CONSTRAINT trip_updates_actor_user_id_chk
        CHECK (length(actor_user_id) BETWEEN 1 AND 200),
    CONSTRAINT trip_updates_actor_display_name_chk
        CHECK (actor_display_name IS NULL OR length(actor_display_name) <= 200),
    CONSTRAINT trip_updates_workflow_source_chk
        CHECK (workflow_source IN ('application', 'inbox-planner')),
    CONSTRAINT trip_updates_category_operation_subject_chk
        CHECK (
            (category = 'audit' AND operation IN ('trip.created', 'trip.updated')
                AND subject_type = 'trip' AND subject_id = trip_id AND client_request_id IS NULL)
            OR (category = 'leg' AND operation IN ('leg.created', 'leg.updated', 'leg.deleted')
                AND subject_type = 'leg' AND client_request_id IS NULL)
            OR (category = 'item' AND operation IN ('item.created', 'item.updated', 'item.deleted')
                AND subject_type = 'item' AND client_request_id IS NULL)
            OR (category = 'share' AND operation IN ('share.added', 'share.updated', 'share.removed')
                AND subject_type = 'trip' AND subject_id = trip_id AND client_request_id IS NULL)
            OR (category = 'note' AND operation = 'note.added'
                AND subject_type = 'trip' AND subject_id = trip_id
                AND client_request_id IS NOT NULL AND workflow_source = 'application')
        )
);

CREATE UNIQUE INDEX trip_updates_note_request_uq
    ON trip_updates (trip_id, actor_user_id, client_request_id)
    WHERE client_request_id IS NOT NULL;

CREATE INDEX trip_updates_trip_recorded_idx
    ON trip_updates (trip_id, recorded_at_utc DESC, trip_update_id DESC);
