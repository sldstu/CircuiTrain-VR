-- Run after the attempt provenance migration. Run restore_mission_prerequisites.sql
-- as well if automatic mission grants are still enabled.
-- Reporting only. Saved scores and outcomes remain as recorded.
BEGIN;

CREATE OR REPLACE VIEW public.student_level_progress WITH (security_invoker = true) AS
WITH attempts AS (
  SELECT a.*,
    a.end_reason IS DISTINCT FROM 'interrupted'
      AND (a.end_reason = 'abandoned' OR a.completion_status IN ('completed', 'failed')) AS counts_for_score,
    a.completion_status = 'completed' AND COALESCE(a.end_reason, 'submitted') = 'submitted'
      AND a.passed IS DISTINCT FROM FALSE AS completed_successfully
  FROM public.student_attempts AS a
  WHERE a.record_origin = 'game_sync'
), attempt_summary AS (
  SELECT a.student_id, a.level_id, count(*)::integer AS attempt_count,
    avg(a.score) FILTER (WHERE a.counts_for_score) AS average_score,
    max(a.score) FILTER (WHERE a.counts_for_score) AS best_score,
    min(a.attempt_number) FILTER (WHERE a.completed_successfully AND (NOT l.is_scored OR a.score >= 60)) AS attempts_to_clear,
    min(a.completed_at) FILTER (WHERE a.completed_successfully AND (NOT l.is_scored OR a.score >= 60)) AS completed_at
  FROM attempts AS a
  JOIN public.circuit_levels AS l ON l.id = a.level_id
  GROUP BY a.student_id, a.level_id
)
SELECT s.id AS student_id, l.id AS level_id, l.level_number, l.title AS level_title,
  COALESCE(a.attempt_count, 0) AS attempt_count,
  COALESCE(round(a.average_score, 1), 0::numeric) AS average_score,
  COALESCE(a.best_score, 0::numeric) AS best_score,
  COALESCE(a.attempts_to_clear, 0) AS attempts_to_clear,
  a.attempts_to_clear IS NOT NULL AS is_completed, a.completed_at,
  CASE WHEN NOT l.is_scored THEN NULL
       WHEN a.average_score >= 60 THEN 'Competent'
       WHEN a.average_score < 60 THEN 'Not Yet Competent'
  END AS average_rating
FROM public.students AS s CROSS JOIN public.circuit_levels AS l
LEFT JOIN attempt_summary AS a ON a.student_id = s.id AND a.level_id = l.id
WHERE l.is_active;

CREATE OR REPLACE VIEW public.student_mission_progress WITH (security_invoker = true) AS
WITH attempts AS (
  SELECT a.*,
    a.end_reason IS DISTINCT FROM 'interrupted'
      AND (a.end_reason = 'abandoned' OR a.completion_status IN ('completed', 'failed')) AS counts_for_score,
    a.completion_status = 'completed' AND COALESCE(a.end_reason, 'submitted') = 'submitted'
      AND a.passed IS DISTINCT FROM FALSE AS completed_successfully
  FROM public.student_attempts AS a
  WHERE a.record_origin = 'game_sync'
)
SELECT s.id AS student_id, l.id AS level_id, l.mission_id, l.level_number,
  l.title, l.location_number, l.is_scored, count(a.id) AS attempts,
  max(a.score) FILTER (WHERE a.counts_for_score) AS best_score,
  bool_or(a.completed_successfully AND (NOT l.is_scored OR a.score >= 60)) AS passed,
  min(a.completed_at) FILTER (WHERE a.completed_successfully AND (NOT l.is_scored OR a.score >= 60)) AS first_passed_at,
  max(a.attempted_at) AS last_attempt_at, lp.completed_at AS lesson_completed_at
FROM public.students AS s CROSS JOIN public.circuit_levels AS l
LEFT JOIN attempts AS a ON a.student_id = s.id AND a.level_id = l.id
LEFT JOIN public.lesson_progress AS lp ON lp.student_id = s.id AND lp.level_id = l.id
  AND EXISTS (
    SELECT 1 FROM public.learning_events AS e
    WHERE e.student_id = lp.student_id AND e.mission_id = lp.mission_id AND e.kind LIKE '%completed'
  )
GROUP BY s.id, l.id, lp.completed_at;

COMMIT;
