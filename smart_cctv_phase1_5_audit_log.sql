-- =====================================================================
-- Phase 1.5 addition — audit_log
-- Run this AFTER smart_cctv_phase1_schema.sql.
--
-- Deliberately a new table, not a change to `events`. `events` keeps
-- its Phase 1 meaning ("a detection, evaluated against a rule, with an
-- outcome") and its outcome CHECK constraint untouched. audit_log is
-- the general lifecycle/activity trail (alert created/closed, guard
-- acknowledgement, system messages, etc.) that RulesEngine, and later
-- the REST API, both write to.
-- =====================================================================

CREATE TABLE audit_log (
    audit_log_id  SERIAL PRIMARY KEY,
    event_type    VARCHAR(30) NOT NULL
                  CHECK (event_type IN (
                      'detection', 'camera_health', 'rule_evaluation',
                      'alert_created', 'alert_closed', 'guard_acknowledged', 'system'
                  )),
    camera_id     INTEGER REFERENCES cameras(camera_id) ON DELETE SET NULL,
    zone_id       INTEGER REFERENCES zones(zone_id) ON DELETE SET NULL,
    event_id      INTEGER REFERENCES events(event_id) ON DELETE SET NULL,
    alert_id      INTEGER REFERENCES alerts(alert_id) ON DELETE SET NULL,
    message       TEXT,
    occurred_at   TIMESTAMPTZ NOT NULL,
    created_at    TIMESTAMPTZ NOT NULL DEFAULT now()
);

CREATE INDEX idx_audit_log_event_type  ON audit_log(event_type);
CREATE INDEX idx_audit_log_occurred_at ON audit_log(occurred_at);
