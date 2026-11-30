-- Rebuild missing dashboard lesson markers from recorded game completion events.
-- Scored assessments require their original uploads. Their rows are untouched.
BEGIN;

WITH lesson_kinds (mission_id, started_kind, completed_kind) AS (
  VALUES
    ('HUB-BASICS-01', 'basics-lesson-started', 'basics-lesson-completed'),
    ('HUB-CONNECT-01', 'board-lesson-started', 'board-lesson-completed'),
    ('RES-INTRO-01', 'res-lesson-started', 'res-lesson-completed'),
    ('SCH-INTRO-01', 'sch-lesson-started', 'sch-lesson-completed'),
    ('FAC-INTRO-01', 'fac-lesson-started', 'fac-lesson-completed'),
    ('PWR-INTRO-01', 'pwr-lesson-started', 'pwr-lesson-completed')
), missing AS (
  SELECT DISTINCT ON (e.student_id, l.id)
    e.student_id, l.id AS level_id, l.mission_id, e.client_record_id,
    e.content_version, e.sequence, e.occurred_at AS completed_at, k.started_kind
  FROM lesson_kinds k
  JOIN public.circuit_levels l ON l.mission_id = k.mission_id AND NOT l.is_scored AND l.is_active
  JOIN public.learning_events e ON e.mission_id = k.mission_id AND e.kind = k.completed_kind
    AND (e.level_id IS NULL OR e.level_id = l.id)
  JOIN public.students s ON s.id = e.student_id AND s.is_test_account IS NOT TRUE AND s.archived_at IS NULL
  WHERE NULLIF(e.client_record_id, '') IS NOT NULL
    AND NOT EXISTS (
      SELECT 1 FROM public.student_attempts a WHERE a.student_id = e.student_id AND a.level_id = l.id
    )
  ORDER BY e.student_id, l.id, e.occurred_at, e.sequence, e.client_record_id
), timings AS (
  SELECT m.*, COALESCE(start_event.occurred_at, m.completed_at) AS started_at
  FROM missing m
  LEFT JOIN LATERAL (
    SELECT e.occurred_at
    FROM public.learning_events e
    WHERE e.student_id = m.student_id AND e.mission_id = m.mission_id AND e.kind = m.started_kind
      AND (e.level_id IS NULL OR e.level_id = m.level_id)
      AND e.content_version IS NOT DISTINCT FROM m.content_version
      AND e.sequence < m.sequence AND e.occurred_at <= m.completed_at
    ORDER BY e.sequence DESC, e.occurred_at DESC
    LIMIT 1
  ) start_event ON true
), recovered AS (
  INSERT INTO public.student_attempts (
    student_id, level_id, mission_id, client_attempt_id, attempt_number,
    score, completion_status, passed, end_reason, completion_time_seconds,
    attempted_at, completed_at, content_version, hp_lost, record_origin
  )
  SELECT student_id, level_id, mission_id, 'lesson-' || client_record_id, 0,
    100, 'completed', true, 'submitted', round(extract(epoch FROM completed_at - started_at))::integer,
    started_at, completed_at, content_version, 0, 'game_sync'
  FROM timings
  ORDER BY student_id, level_id
  ON CONFLICT (client_attempt_id) DO NOTHING
  RETURNING mission_id
)
SELECT count(*) AS lesson_markers_recovered FROM recovered;

COMMIT;
