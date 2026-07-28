-- Phase 1.6: adds end-of-segment tracking to `detections`.
--
-- Previously a single `detected_at` timestamp was the whole record of a
-- detection. The video processor now aggregates continuous motion into one
-- row per segment (start -> end -> duration) instead of writing a row per
-- frame/trigger, so we need somewhere to store the end of that span.
--
-- Existing rows are untouched: ended_at is nullable, so scenario-driven
-- (simulator) detections that only ever have a single instant continue to
-- work unchanged with ended_at = NULL.

ALTER TABLE detections ADD COLUMN IF NOT EXISTS ended_at timestamptz NULL;
