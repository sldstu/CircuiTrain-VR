-- Read-only list of missing attempt records for active missions and non-test accounts.
WITH lesson_kinds (mission_id, completed_kind) AS (
  VALUES
    ('HUB-BASICS-01', 'basics-lesson-completed'),
    ('HUB-CONNECT-01', 'board-lesson-completed'),
    ('RES-INTRO-01', 'res-lesson-completed'),
    ('SCH-INTRO-01', 'sch-lesson-completed'),
    ('FAC-INTRO-01', 'fac-lesson-completed'),
    ('PWR-INTRO-01', 'pwr-lesson-completed')
), coverage AS (
  SELECT s.student_number, l.level_number, l.mission_id, l.title, l.is_scored,
    EXISTS (
      SELECT 1 FROM public.student_attempts a
      WHERE a.student_id = s.id AND a.level_id = l.id
    ) AS has_attempt,
    EXISTS (
      SELECT 1 FROM public.learning_events e
      WHERE e.student_id = s.id AND e.mission_id = l.mission_id
        AND (e.level_id IS NULL OR e.level_id = l.id)
        AND e.kind = k.completed_kind AND NULLIF(e.client_record_id, '') IS NOT NULL
    ) AS has_lesson_event,
    EXISTS (
      SELECT 1 FROM public.lesson_progress p
      WHERE p.student_id = s.id AND p.level_id = l.id AND p.completed_at IS NOT NULL
    ) AS has_lesson_summary
  FROM public.students s CROSS JOIN public.circuit_levels l
  LEFT JOIN lesson_kinds k ON k.mission_id = l.mission_id AND NOT l.is_scored
  WHERE s.is_test_account IS NOT TRUE AND s.archived_at IS NULL AND l.is_active AND l.mission_id IS NOT NULL
)
SELECT student_number, mission_id, title, is_scored,
  CASE
    WHEN has_lesson_event THEN 'Can recover from a synced lesson completion event'
    WHEN has_lesson_summary THEN 'Completion summary only; original record missing'
    ELSE 'No synced attempt or completion record'
  END AS evidence_status
FROM coverage
WHERE NOT has_attempt
ORDER BY student_number, level_number;
