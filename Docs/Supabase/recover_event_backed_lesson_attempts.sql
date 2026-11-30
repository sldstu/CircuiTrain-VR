-- Reconcile guided lessons ONLY when the game uploaded both a start and completion event.
-- This cannot create scores or passes for the ten scored assessment missions.
-- Run the preview SELECT first. Run the transaction below only after reviewing its count.

-- PREVIEW: eligible lesson completions missing an attempt row.
WITH lesson_kinds(mission_id, started_kind, completed_kind) AS (
  VALUES
    ('HUB-BASICS-01', 'basics-lesson-started', 'basics-lesson-completed'),
    ('HUB-CONNECT-01', 'board-lesson-started', 'board-lesson-completed'),
    ('RES-INTRO-01', 'res-lesson-started', 'res-lesson-completed'),
    ('SCH-INTRO-01', 'sch-lesson-started', 'sch-lesson-completed'),
    ('FAC-INTRO-01', 'fac-lesson-started', 'fac-lesson-completed'),
    ('PWR-INTRO-01', 'pwr-lesson-started', 'pwr-lesson-completed')
), completed AS (
  SELECT DISTINCT ON (e.student_id, e.mission_id)
    e.id AS completion_event_id, e.client_record_id, e.student_id,
    l.id AS level_id, e.mission_id, e.content_version,
    e.occurred_at AS completed_at, k.started_kind
  FROM public.learning_events e
  JOIN lesson_kinds k ON k.mission_id = e.mission_id AND k.completed_kind = e.kind
  JOIN public.circuit_levels l ON l.mission_id = e.mission_id AND l.is_scored = false
  WHERE e.client_record_id IS NOT NULL AND e.content_version IS NOT NULL
  ORDER BY e.student_id, e.mission_id, e.occurred_at DESC, e.id DESC
), candidates AS (
  SELECT c.*, started.occurred_at AS started_at
  FROM completed c
  JOIN LATERAL (
    SELECT e.occurred_at FROM public.learning_events e
    WHERE e.student_id = c.student_id AND e.mission_id = c.mission_id
      AND e.kind = c.started_kind AND e.content_version = c.content_version
      AND e.client_record_id IS NOT NULL AND e.occurred_at <= c.completed_at
    ORDER BY e.occurred_at DESC LIMIT 1
  ) started ON true
  WHERE NOT EXISTS (
    SELECT 1 FROM public.student_attempts a
    WHERE a.student_id = c.student_id AND a.level_id = c.level_id
      AND a.record_origin = 'game_sync' AND a.completion_status = 'completed'
      AND a.passed = true
  )
)
SELECT mission_id, count(*) AS event_backed_lessons_to_recover
FROM candidates GROUP BY mission_id ORDER BY mission_id;

-- APPLY: paste and run this transaction separately after inspecting the preview.
BEGIN;

ALTER TABLE public.student_attempts
  ADD COLUMN IF NOT EXISTS reconstructed_from_learning_event_id uuid
  REFERENCES public.learning_events(id);

COMMENT ON COLUMN public.student_attempts.reconstructed_from_learning_event_id IS
  'For a guided-lesson result reconstructed from an app-linked start and completion event; never a scored assessment.';

WITH lesson_kinds(mission_id, started_kind, completed_kind) AS (
  VALUES
    ('HUB-BASICS-01', 'basics-lesson-started', 'basics-lesson-completed'),
    ('HUB-CONNECT-01', 'board-lesson-started', 'board-lesson-completed'),
    ('RES-INTRO-01', 'res-lesson-started', 'res-lesson-completed'),
    ('SCH-INTRO-01', 'sch-lesson-started', 'sch-lesson-completed'),
    ('FAC-INTRO-01', 'fac-lesson-started', 'fac-lesson-completed'),
    ('PWR-INTRO-01', 'pwr-lesson-started', 'pwr-lesson-completed')
), completed AS (
  SELECT DISTINCT ON (e.student_id, e.mission_id)
    e.id AS completion_event_id, e.client_record_id, e.student_id,
    l.id AS level_id, e.mission_id, e.content_version,
    e.occurred_at AS completed_at, k.started_kind
  FROM public.learning_events e
  JOIN lesson_kinds k ON k.mission_id = e.mission_id AND k.completed_kind = e.kind
  JOIN public.circuit_levels l ON l.mission_id = e.mission_id AND l.is_scored = false
  WHERE e.client_record_id IS NOT NULL AND e.content_version IS NOT NULL
  ORDER BY e.student_id, e.mission_id, e.occurred_at DESC, e.id DESC
), candidates AS (
  SELECT c.*, started.occurred_at AS started_at,
    COALESCE((SELECT max(a.attempt_number) FROM public.student_attempts a
      WHERE a.student_id = c.student_id AND a.level_id = c.level_id), 0) + 1 AS next_attempt
  FROM completed c
  JOIN LATERAL (
    SELECT e.occurred_at FROM public.learning_events e
    WHERE e.student_id = c.student_id AND e.mission_id = c.mission_id
      AND e.kind = c.started_kind AND e.content_version = c.content_version
      AND e.client_record_id IS NOT NULL AND e.occurred_at <= c.completed_at
    ORDER BY e.occurred_at DESC LIMIT 1
  ) started ON true
  WHERE NOT EXISTS (
    SELECT 1 FROM public.student_attempts a
    WHERE a.student_id = c.student_id AND a.level_id = c.level_id
      AND a.record_origin = 'game_sync' AND a.completion_status = 'completed'
      AND a.passed = true
  )
)
INSERT INTO public.student_attempts (
  student_id, level_id, attempt_number, score, completion_status,
  completion_time_seconds, attempted_at, completed_at,
  client_attempt_id, mission_id, passed, end_reason, content_version,
  record_origin, reconstructed_from_learning_event_id
)
SELECT student_id, level_id, next_attempt, 100, 'completed',
  GREATEST(0, EXTRACT(EPOCH FROM completed_at - started_at)::integer),
  started_at, completed_at, 'lesson-' || client_record_id,
  mission_id, true, 'submitted', content_version,
  'game_sync', completion_event_id
FROM candidates
ON CONFLICT (client_attempt_id) DO NOTHING;

COMMIT;

-- VERIFY after applying: every reconstructed row must point to an unscored mission's completion event.
SELECT count(*) AS reconstructed_lessons,
  count(*) FILTER (WHERE l.is_scored = true OR e.id IS NULL) AS invalid_links
FROM public.student_attempts a
LEFT JOIN public.learning_events e ON e.id = a.reconstructed_from_learning_event_id
LEFT JOIN public.circuit_levels l ON l.id = a.level_id
WHERE a.reconstructed_from_learning_event_id IS NOT NULL;
