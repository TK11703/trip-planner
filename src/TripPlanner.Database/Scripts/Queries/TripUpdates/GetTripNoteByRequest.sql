SELECT
    u.trip_update_id AS "TripUpdateId",
    u.trip_id AS "TripId",
    u.category AS "Category",
    u.operation AS "Operation",
    u.subject_type AS "SubjectType",
    u.subject_id AS "SubjectId",
    u.subject_title AS "SubjectTitle",
    true AS "SubjectAvailable",
    u.message AS "Message",
    u.actor_display_name AS "ActorDisplayName",
    u.workflow_source AS "WorkflowSource",
    u.recorded_at_utc AS "RecordedAtUtc"
FROM trip_updates u
WHERE u.trip_id = @TripId
  AND u.actor_user_id = @ActorUserId
  AND u.client_request_id = @ClientRequestId;
