-- CircuiTrain: game data on top of the existing dashboard schema.
-- Additive only: no table or column the dashboard uses is dropped or renamed.
-- Safe to run more than once (IF NOT EXISTS / ON CONFLICT everywhere).
-- Checked against the dashboard's supabase/schema.sql (CircuTrainThesis): it reuses the
-- dashboard's is_teacher() and its policies on students, circuit_levels and student_attempts,
-- and replaces only its placeholder levels "Level 1" to "Level 4".
--
-- What the game saves:
--   circuit_levels      one row per mission (16), keyed by the game's mission id
--   student_attempts    one row per finished run: HP score, outcome, time, mistake counts
--   attempt_mistakes    each mistake in a run (what, how bad, HP lost, where)
--   attempt_evidence    the run's recorded actions, rubric, gates and feedback (replay / review)
--   lesson_progress     unscored tutorials: current step and completion
--   learning_events     each recorded step inside a tutorial
--   student_mission_progress (view)  best score, attempts and passed/unlocked per mission

-- =====================================================================
-- 1. Missions: circuit_levels gets the game's identifiers
-- =====================================================================
ALTER TABLE public.circuit_levels
  ADD COLUMN IF NOT EXISTS mission_id      text,
  ADD COLUMN IF NOT EXISTS location_number integer CHECK (location_number BETWEEN 1 AND 5),
  ADD COLUMN IF NOT EXISTS location_name   text,
  ADD COLUMN IF NOT EXISTS part            text CHECK (part IN ('tutorial','guided','intro','solo','boss')),
  ADD COLUMN IF NOT EXISTS is_scored       boolean NOT NULL DEFAULT false,
  ADD COLUMN IF NOT EXISTS boss_name       text,
  ADD COLUMN IF NOT EXISTS pass_score      numeric NOT NULL DEFAULT 60 CHECK (pass_score BETWEEN 0 AND 100),
  ADD COLUMN IF NOT EXISTS next_mission_id text;
CREATE UNIQUE INDEX IF NOT EXISTS circuit_levels_mission_id_key ON public.circuit_levels(mission_id);

-- The campaign, in play order. Existing rows with these level numbers are taken over.
INSERT INTO public.circuit_levels (level_number, mission_id, title, description, location_number, location_name, part, is_scored, boss_name, next_mission_id, is_active) VALUES
 ( 1,'HUB-BASICS-01','Tool basics','Meet the stripper, pliers, screwdriver and meter on the wiring board.',1,'Ohmar''s House & Garage','tutorial',false,null,'HUB-CONNECT-01',true),
 ( 2,'HUB-CONNECT-01','First connection','Learn the board''s symbols and wire the lamp circuit, guided.',1,'Ohmar''s House & Garage','guided',false,null,'HUB-MADAME-01',true),
 ( 3,'HUB-MADAME-01','Madame Short','Make the board safe, fix the short and light the lamp. HP is the score.',1,'Ohmar''s House & Garage','boss',true,'Madame Short','HUB-MADAME-02',true),
 ( 4,'HUB-MADAME-02','Madame Short''s revenge','More than one hidden fault. HP is the score.',1,'Ohmar''s House & Garage','boss',true,'Madame Short','RES-INTRO-01',true),
 ( 5,'RES-INTRO-01','Outlet basics','An outlet''s three screws on a trainer board: make it safe, wire it, check it live.',2,'Aling Kuryenta''s House','intro',false,null,'RES-SOLO-01',true),
 ( 6,'RES-SOLO-01','The sala outlet','Install the sala outlet alone. HP is the score.',2,'Aling Kuryenta''s House','solo',true,null,'RES-BOSS-01',true),
 ( 7,'RES-BOSS-01','Revvy','Reversed polarity and a live ground in the house outlets. HP is the score.',2,'Aling Kuryenta''s House','boss',true,'Revvy','SCH-INTRO-01',true),
 ( 8,'SCH-INTRO-01','Introduction · Conduit and grounding','Coming soon.',3,'School','intro',false,null,'SCH-SOLO-01',false),
 ( 9,'SCH-SOLO-01','Solo job · Conduit and grounding','Coming soon.',3,'School','solo',true,null,'SCH-BOSS-01',false),
 (10,'SCH-BOSS-01','The Floater','Coming soon.',3,'School','boss',true,'The Floater','FAC-INTRO-01',false),
 (11,'FAC-INTRO-01','Introduction · Lighting circuits','Coming soon.',4,'Factory','intro',false,null,'FAC-SOLO-01',false),
 (12,'FAC-SOLO-01','Solo job · Lighting circuits','Coming soon.',4,'Factory','solo',true,null,'FAC-BOSS-01',false),
 (13,'FAC-BOSS-01','Lord Overload','Coming soon.',4,'Factory','boss',true,'Lord Overload','PWR-INTRO-01',false),
 (14,'PWR-INTRO-01','Introduction · Protective devices','Coming soon.',5,'Power Plant','intro',false,null,'PWR-SOLO-01',false),
 (15,'PWR-SOLO-01','Solo job · Protective devices','Coming soon.',5,'Power Plant','solo',true,null,'PWR-BOSS-01',false),
 (16,'PWR-BOSS-01','Archibald the Arc','Coming soon.',5,'Power Plant','boss',true,'Archibald the Arc',null,false)
ON CONFLICT (level_number) DO UPDATE SET
  mission_id=EXCLUDED.mission_id, title=EXCLUDED.title, description=EXCLUDED.description,
  location_number=EXCLUDED.location_number, location_name=EXCLUDED.location_name, part=EXCLUDED.part,
  is_scored=EXCLUDED.is_scored, boss_name=EXCLUDED.boss_name, next_mission_id=EXCLUDED.next_mission_id, is_active=EXCLUDED.is_active;

-- =====================================================================
-- 2. Attempts: student_attempts gets what the game's result holds
-- =====================================================================
-- Mapping from the game:
--   score                = HP left (0-100); 60 or more passes
--   completion_status    passed -> 'completed', failed (HP under 60) -> 'failed',
--                        quit / interrupted / invalid -> 'abandoned'
--   Unscored tutorials (Tool basics, First connection, Outlet basics): when finished, the game
--   also adds one 'completed' attempt with score 100, so the dashboard counts the level as cleared.
--   safety_violation     live work, energized short, not isolated, untested power, ohms on live, live ground
--   wrong_connection     reversed polarity, wire on the wrong screw
--   wrong_wire_selection a wire landed on another wire's screw
--   tool_error           too much bare copper, hook the wrong way (counter-clockwise), loose strands
ALTER TABLE public.student_attempts
  ADD COLUMN IF NOT EXISTS client_attempt_id text,           -- the game's attempt id: makes uploads retry-safe
  ADD COLUMN IF NOT EXISTS record_origin text NOT NULL DEFAULT 'unverified', -- 'game_sync' is app-linked; demo imports stay separate
  ADD COLUMN IF NOT EXISTS mission_id        text,           -- e.g. 'RES-BOSS-01' (same as circuit_levels.mission_id)
  ADD COLUMN IF NOT EXISTS passed            boolean,
  ADD COLUMN IF NOT EXISTS end_reason        text CHECK (end_reason IN ('submitted','safety_stop','abandoned','interrupted')),
  ADD COLUMN IF NOT EXISTS hp_lost           integer CHECK (hp_lost >= 0),
  ADD COLUMN IF NOT EXISTS milestones_done   integer CHECK (milestones_done >= 0),   -- faults fixed / steps done
  ADD COLUMN IF NOT EXISTS milestones_total  integer CHECK (milestones_total >= 0),
  ADD COLUMN IF NOT EXISTS small_mistakes       integer NOT NULL DEFAULT 0 CHECK (small_mistakes >= 0),       -- 5 HP each
  ADD COLUMN IF NOT EXISTS workmanship_mistakes integer NOT NULL DEFAULT 0 CHECK (workmanship_mistakes >= 0), -- 15 HP each
  ADD COLUMN IF NOT EXISTS dangerous_mistakes   integer NOT NULL DEFAULT 0 CHECK (dangerous_mistakes >= 0),   -- 40 HP each
  ADD COLUMN IF NOT EXISTS content_version   text,
  ADD COLUMN IF NOT EXISTS rubric_version    text,
  ADD COLUMN IF NOT EXISTS fixture_version   text,
  ADD COLUMN IF NOT EXISTS input_profile     text,           -- 'desktop', 'gamepad', 'vr'
  ADD COLUMN IF NOT EXISTS installation_id   text,           -- which device played it
  ADD COLUMN IF NOT EXISTS result_hash       text,           -- the game's integrity hash of the full record
  ADD COLUMN IF NOT EXISTS synced_at         timestamptz NOT NULL DEFAULT now();
CREATE UNIQUE INDEX IF NOT EXISTS student_attempts_client_attempt_id_key ON public.student_attempts(client_attempt_id);
CREATE INDEX IF NOT EXISTS student_attempts_student_level ON public.student_attempts(student_id, level_id, attempt_number);

-- attempt_number is filled in by the database (send 0), so devices never have to agree on it.
-- BEFORE triggers run before the NOT NULL and unique checks.
CREATE OR REPLACE FUNCTION public.next_attempt_number() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
  IF NEW.attempt_number IS NULL OR NEW.attempt_number <= 0 THEN
    PERFORM pg_advisory_xact_lock(hashtext(NEW.student_id::text || NEW.level_id::text));
    SELECT COALESCE(MAX(attempt_number),0)+1 INTO NEW.attempt_number
      FROM public.student_attempts WHERE student_id=NEW.student_id AND level_id=NEW.level_id;
  END IF;
  IF NEW.level_id IS NULL AND NEW.mission_id IS NOT NULL THEN
    SELECT id INTO NEW.level_id FROM public.circuit_levels WHERE mission_id=NEW.mission_id;
  END IF;
  RETURN NEW;
END $$;
DROP TRIGGER IF EXISTS student_attempts_number ON public.student_attempts;
CREATE TRIGGER student_attempts_number BEFORE INSERT ON public.student_attempts
  FOR EACH ROW EXECUTE FUNCTION public.next_attempt_number();

-- =====================================================================
-- 3. Each mistake in a run
-- =====================================================================
CREATE TABLE IF NOT EXISTS public.attempt_mistakes (
  id           uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  attempt_id   uuid NOT NULL REFERENCES public.student_attempts(id) ON DELETE CASCADE,
  kind         text NOT NULL,      -- game's mistake kind, e.g. 'EnergizedLiveGround', 'WrongWrap'
  category     text NOT NULL CHECK (category IN ('safety_violation','wrong_connection','wrong_wire_selection','tool_error')),
  severity     text NOT NULL CHECK (severity IN ('small','workmanship','dangerous')),
  hp_cost      integer NOT NULL CHECK (hp_cost >= 0),
  description  text NOT NULL,      -- e.g. 'Touched the wiring before proving it dead with the meter'
  where_on_board text,             -- terminal or outlet, e.g. 'AL'
  event_sequence integer,          -- which recorded action caused it
  created_at   timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS attempt_mistakes_attempt ON public.attempt_mistakes(attempt_id);

-- =====================================================================
-- 4. The full record of a run (for replay, checking and the "Details" view)
-- =====================================================================
CREATE TABLE IF NOT EXISTS public.attempt_evidence (
  attempt_id   uuid PRIMARY KEY REFERENCES public.student_attempts(id) ON DELETE CASCADE,
  events       jsonb NOT NULL DEFAULT '[]',   -- [{sequence, utc, activeSeconds, action, target, value}]
  rubric_items jsonb NOT NULL DEFAULT '[]',   -- [{id, description, points, knowledgeTag}]
  failed_gates jsonb NOT NULL DEFAULT '[]',   -- [{id, reason}]  e.g. HP under 60
  feedback     jsonb NOT NULL DEFAULT '[]',   -- coaching cards shown on the result screen
  created_at   timestamptz NOT NULL DEFAULT now()
);

-- =====================================================================
-- 5. Unscored tutorials: progress and each step
-- =====================================================================
CREATE TABLE IF NOT EXISTS public.lesson_progress (
  student_id      uuid NOT NULL REFERENCES public.students(id) ON DELETE CASCADE,
  level_id        uuid NOT NULL REFERENCES public.circuit_levels(id),
  mission_id      text NOT NULL,
  content_version text NOT NULL,
  current_step    integer NOT NULL DEFAULT 0 CHECK (current_step >= 0),
  total_steps     integer CHECK (total_steps >= 0),
  started_at      timestamptz NOT NULL DEFAULT now(),
  completed_at    timestamptz,
  updated_at      timestamptz NOT NULL DEFAULT now(),
  PRIMARY KEY (student_id, level_id)
);
CREATE TABLE IF NOT EXISTS public.learning_events (
  id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  client_record_id text UNIQUE,     -- the game's record id: retry-safe
  student_id      uuid NOT NULL REFERENCES public.students(id) ON DELETE CASCADE,
  level_id        uuid REFERENCES public.circuit_levels(id),
  mission_id      text NOT NULL,
  content_version text,
  kind            text NOT NULL,    -- e.g. 'res-lesson-started', 'res-lesson-action', 'res-lesson-completed'
  sequence        integer NOT NULL,
  action          text,             -- e.g. 'BoardStrip'
  target          text,
  value           text,
  outcome         text,             -- 'correct' / 'incorrect' / 'complete'
  occurred_at     timestamptz NOT NULL,
  created_at      timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS learning_events_student ON public.learning_events(student_id, mission_id, sequence);

-- =====================================================================
-- 6. Per student, per mission: what the dashboard and the game's map need
-- =====================================================================
CREATE OR REPLACE VIEW public.student_mission_progress WITH (security_invoker = true) AS
SELECT s.id AS student_id, l.id AS level_id, l.mission_id, l.level_number, l.title, l.location_number, l.is_scored,
       COUNT(a.id)                                      AS attempts,
       MAX(a.score)                                     AS best_score,
       BOOL_OR(COALESCE(a.passed, a.completion_status='completed')) AS passed,
       MIN(a.completed_at) FILTER (WHERE COALESCE(a.passed, a.completion_status='completed')) AS first_passed_at,
       MAX(a.attempted_at)                              AS last_attempt_at,
       lp.completed_at                                  AS lesson_completed_at
FROM public.students s
CROSS JOIN public.circuit_levels l
LEFT JOIN public.student_attempts a ON a.student_id=s.id AND a.level_id=l.id
LEFT JOIN public.lesson_progress lp ON lp.student_id=s.id AND lp.level_id=l.id
GROUP BY s.id, l.id, lp.completed_at;

-- =====================================================================
-- 7. Security for the new tables. students, circuit_levels and student_attempts keep the
--    dashboard's own policies (students add and read their own attempts, teachers do everything).
--    The dashboard's public.is_teacher() is reused, not redefined.
-- =====================================================================
CREATE OR REPLACE FUNCTION public.my_student_id() RETURNS uuid LANGUAGE sql STABLE SECURITY DEFINER SET search_path='' AS $$
  SELECT student.id FROM public.students AS student WHERE student.auth_user_id=(SELECT auth.uid())
$$;
REVOKE ALL ON FUNCTION public.my_student_id() FROM public;
GRANT EXECUTE ON FUNCTION public.my_student_id() TO authenticated;

ALTER TABLE public.attempt_mistakes ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.attempt_evidence ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.lesson_progress  ENABLE ROW LEVEL SECURITY;
ALTER TABLE public.learning_events  ENABLE ROW LEVEL SECURITY;

-- A mistake or evidence row belongs to whoever owns its attempt.
DROP POLICY IF EXISTS "Teachers and owners can read mistakes" ON public.attempt_mistakes;
CREATE POLICY "Teachers and owners can read mistakes" ON public.attempt_mistakes FOR SELECT TO authenticated
  USING ((SELECT public.is_teacher()) OR EXISTS (SELECT 1 FROM public.student_attempts a WHERE a.id=attempt_id AND a.student_id=(SELECT public.my_student_id())));
DROP POLICY IF EXISTS "Owners can add mistakes" ON public.attempt_mistakes;
CREATE POLICY "Owners can add mistakes" ON public.attempt_mistakes FOR INSERT TO authenticated
  WITH CHECK (EXISTS (SELECT 1 FROM public.student_attempts a WHERE a.id=attempt_id AND a.student_id=(SELECT public.my_student_id())));
DROP POLICY IF EXISTS "Teachers can manage mistakes" ON public.attempt_mistakes;
CREATE POLICY "Teachers can manage mistakes" ON public.attempt_mistakes FOR ALL TO authenticated
  USING ((SELECT public.is_teacher())) WITH CHECK ((SELECT public.is_teacher()));

DROP POLICY IF EXISTS "Teachers and owners can read evidence" ON public.attempt_evidence;
CREATE POLICY "Teachers and owners can read evidence" ON public.attempt_evidence FOR SELECT TO authenticated
  USING ((SELECT public.is_teacher()) OR EXISTS (SELECT 1 FROM public.student_attempts a WHERE a.id=attempt_id AND a.student_id=(SELECT public.my_student_id())));
DROP POLICY IF EXISTS "Owners can add evidence" ON public.attempt_evidence;
CREATE POLICY "Owners can add evidence" ON public.attempt_evidence FOR INSERT TO authenticated
  WITH CHECK (EXISTS (SELECT 1 FROM public.student_attempts a WHERE a.id=attempt_id AND a.student_id=(SELECT public.my_student_id())));
DROP POLICY IF EXISTS "Teachers can manage evidence" ON public.attempt_evidence;
CREATE POLICY "Teachers can manage evidence" ON public.attempt_evidence FOR ALL TO authenticated
  USING ((SELECT public.is_teacher())) WITH CHECK ((SELECT public.is_teacher()));

DROP POLICY IF EXISTS "Teachers and owners can read lessons" ON public.lesson_progress;
CREATE POLICY "Teachers and owners can read lessons" ON public.lesson_progress FOR SELECT TO authenticated
  USING ((SELECT public.is_teacher()) OR student_id=(SELECT public.my_student_id()));
DROP POLICY IF EXISTS "Owners can add lessons" ON public.lesson_progress;
CREATE POLICY "Owners can add lessons" ON public.lesson_progress FOR INSERT TO authenticated
  WITH CHECK (student_id=(SELECT public.my_student_id()));
DROP POLICY IF EXISTS "Owners can update lessons" ON public.lesson_progress;
CREATE POLICY "Owners can update lessons" ON public.lesson_progress FOR UPDATE TO authenticated
  USING (student_id=(SELECT public.my_student_id())) WITH CHECK (student_id=(SELECT public.my_student_id()));
DROP POLICY IF EXISTS "Teachers can manage lessons" ON public.lesson_progress;
CREATE POLICY "Teachers can manage lessons" ON public.lesson_progress FOR ALL TO authenticated
  USING ((SELECT public.is_teacher())) WITH CHECK ((SELECT public.is_teacher()));

DROP POLICY IF EXISTS "Teachers and owners can read learning events" ON public.learning_events;
CREATE POLICY "Teachers and owners can read learning events" ON public.learning_events FOR SELECT TO authenticated
  USING ((SELECT public.is_teacher()) OR student_id=(SELECT public.my_student_id()));
DROP POLICY IF EXISTS "Owners can add learning events" ON public.learning_events;
CREATE POLICY "Owners can add learning events" ON public.learning_events FOR INSERT TO authenticated
  WITH CHECK (student_id=(SELECT public.my_student_id()));
DROP POLICY IF EXISTS "Teachers can manage learning events" ON public.learning_events;
CREATE POLICY "Teachers can manage learning events" ON public.learning_events FOR ALL TO authenticated
  USING ((SELECT public.is_teacher())) WITH CHECK ((SELECT public.is_teacher()));

GRANT SELECT ON public.student_mission_progress TO authenticated;
