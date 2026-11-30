-- Run after 20261124_attempt_provenance.sql. Works before or after the earlier rename.
BEGIN;

ALTER TABLE public.student_attempts
  DROP CONSTRAINT IF EXISTS student_attempts_record_origin_check;

UPDATE public.student_attempts
SET record_origin = 'legacy'
WHERE record_origin IN ('demo_seed', 'imported');

ALTER TABLE public.student_attempts
  ADD CONSTRAINT student_attempts_record_origin_check
  CHECK (record_origin IN ('game_sync', 'legacy', 'unverified'));

COMMENT ON COLUMN public.student_attempts.record_origin IS
  'game_sync identifies app-linked records. legacy identifies the November 22 demonstration cohort. unverified identifies records without a confirmed source.';

-- Audit the scores of scored missions with terminal outcomes that use remaining HP.
-- Only compare the mistake costs when all reported mistakes have detail rows.
CREATE OR REPLACE VIEW public.student_attempt_score_checks WITH (security_invoker = true) AS
WITH mistake_totals AS (
  SELECT attempt_id, count(*) AS detail_count, sum(hp_cost) AS total_hp_cost
  FROM public.attempt_mistakes
  GROUP BY attempt_id
)
SELECT a.id AS attempt_id, a.student_id, a.level_id, a.record_origin, a.score,
  a.hp_lost, a.mistakes, coalesce(m.detail_count, 0) AS mistake_detail_count,
  CASE WHEN a.hp_lost IS NOT NULL THEN greatest(0, 100 - a.hp_lost) END AS expected_score_from_hp,
  CASE WHEN coalesce(m.detail_count, 0) = a.mistakes
    THEN greatest(0, 100 - coalesce(m.total_hp_cost, 0))
  END AS expected_score_from_mistakes,
  CASE
    WHEN a.hp_lost IS NOT NULL AND a.score <> greatest(0, 100 - a.hp_lost) THEN 'mismatch'
    WHEN coalesce(m.detail_count, 0) <> a.mistakes THEN 'insufficient_details'
    WHEN a.score <> greatest(0, 100 - coalesce(m.total_hp_cost, 0)) THEN 'mismatch'
    ELSE 'consistent'
  END AS score_check
FROM public.student_attempts AS a
JOIN public.circuit_levels AS l ON l.id = a.level_id
LEFT JOIN mistake_totals AS m ON m.attempt_id = a.id
WHERE l.is_scored AND a.end_reason IN ('submitted', 'safety_stop');

REVOKE ALL ON public.student_attempt_score_checks FROM PUBLIC, anon;
GRANT SELECT ON public.student_attempt_score_checks TO authenticated;

COMMIT;
