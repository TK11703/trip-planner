-- Preserve append-only historical Notes while enforcing the new limit on new writes.
ALTER TABLE trip_updates
    ADD CONSTRAINT trip_updates_note_message_length_chk
    CHECK (category <> 'note' OR length(message) <= 500) NOT VALID;
