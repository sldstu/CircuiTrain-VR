-- Restore sequential mission access after 20261124_open_all_student_missions.sql.
-- Recorded attempts, scores, assessment outcomes and lesson evidence are preserved.
BEGIN;

DROP TRIGGER IF EXISTS grant_all_missions_to_student ON public.students;
DROP TRIGGER IF EXISTS grant_new_mission_to_students ON public.circuit_levels;
DROP FUNCTION IF EXISTS public.grant_all_missions_to_student();
DROP FUNCTION IF EXISTS public.grant_new_mission_to_students();

-- Automatic grants have no teacher ID. Explicit grants are for test accounts only.
DELETE FROM public.mission_unlocks AS grant_row
USING public.students AS student
WHERE student.id = grant_row.student_id
  AND (grant_row.unlocked_by IS NULL OR student.is_test_account IS NOT TRUE);

DROP POLICY IF EXISTS "Teachers can manage mission unlocks" ON public.mission_unlocks;
CREATE POLICY "Teachers can manage mission unlocks"
  ON public.mission_unlocks FOR ALL TO authenticated
  USING ((SELECT public.is_teacher()))
  WITH CHECK (
    (SELECT public.is_teacher())
    AND unlocked_by = (SELECT auth.uid())
    AND EXISTS (
      SELECT 1 FROM public.students AS student
      WHERE student.id = mission_unlocks.student_id AND student.is_test_account IS TRUE
    )
  );

DROP POLICY IF EXISTS "Students can read their own unlocks" ON public.mission_unlocks;
CREATE POLICY "Students can read their own unlocks"
  ON public.mission_unlocks FOR SELECT TO authenticated
  USING (
    unlocked_by IS NOT NULL
    AND EXISTS (
      SELECT 1 FROM public.students AS student
      WHERE student.id = mission_unlocks.student_id
        AND student.auth_user_id = (SELECT auth.uid())
        AND student.is_test_account IS TRUE
    )
  );

COMMIT;
