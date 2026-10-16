-- CircuiTrain: location names (run once in the Supabase SQL editor, after circuitrain_game_schema.sql).
-- Safe to run again: every statement is idempotent.
--
-- 1. A locations table: the five map locations with the names the game shows.
-- 2. circuit_levels.location_number points at it, and circuit_levels.location_name uses the same names.
-- 3. Location 3's three missions are now playable: real titles and descriptions, active.
-- 4. A view the dashboard can read: each mission with its location.

-- =====================================================================
-- 1. Locations
-- =====================================================================
CREATE TABLE IF NOT EXISTS public.locations (
  location_number integer PRIMARY KEY CHECK (location_number BETWEEN 1 AND 5),
  location_id     text NOT NULL UNIQUE,          -- the game's map id, e.g. 'loc-school-building'
  name            text NOT NULL,                 -- shown on the map and the dashboard
  npc_name        text,
  boss_name       text,
  topic           text,
  is_active       boolean NOT NULL DEFAULT false -- true once its missions are playable
);

INSERT INTO public.locations (location_number, location_id, name, npc_name, boss_name, topic, is_active) VALUES
 (1,'loc-training-academy',  'Manong Ohmar''s House & Garage',       'Manong Ohmar',          'Madame Short',      'Tools and the wiring board', true),
 (2,'loc-residential-house', 'Residential House & Sari-Sari Store', 'Aling Kuryenta',        'Revvy',             'Wire termination',           true),
 (3,'loc-school-building',   'School Building',                     'Ma''am Amparo',         'The Floater',       'Conduit and grounding',      true),
 (4,'loc-industrial-factory','Industrial Factory',                  'Kuya Jouel',            'Lord Overload',     'Lighting circuits',          false),
 (5,'loc-power-plant',       'Power Plant',                         'Engr. Voltaire De Guzman','Archibald the Arc','Protective devices',         false)
ON CONFLICT (location_number) DO UPDATE SET
  location_id=EXCLUDED.location_id, name=EXCLUDED.name, npc_name=EXCLUDED.npc_name,
  boss_name=EXCLUDED.boss_name, topic=EXCLUDED.topic, is_active=EXCLUDED.is_active;

ALTER TABLE public.locations ENABLE ROW LEVEL SECURITY;
DROP POLICY IF EXISTS "locations readable when signed in" ON public.locations;
CREATE POLICY "locations readable when signed in" ON public.locations
  FOR SELECT TO authenticated USING (true);
DROP POLICY IF EXISTS "teachers manage locations" ON public.locations;
CREATE POLICY "teachers manage locations" ON public.locations
  FOR ALL TO authenticated USING (public.is_teacher()) WITH CHECK (public.is_teacher());

-- =====================================================================
-- 2. Missions point at their location
-- =====================================================================
UPDATE public.circuit_levels c SET location_name=l.name
  FROM public.locations l WHERE c.location_number=l.location_number AND c.location_name IS DISTINCT FROM l.name;

DO $$ BEGIN
  IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname='circuit_levels_location_fk') THEN
    ALTER TABLE public.circuit_levels ADD CONSTRAINT circuit_levels_location_fk
      FOREIGN KEY (location_number) REFERENCES public.locations(location_number);
  END IF;
END $$;

-- =====================================================================
-- 3. Location 3 is playable
-- =====================================================================
UPDATE public.circuit_levels SET title='Bonding the lab box', is_active=true,
  description='The lab''s outlet box floats. See how the conduit carries the ground, bond the box and prove it with the meter.'
  WHERE mission_id='SCH-INTRO-01';
UPDATE public.circuit_levels SET title='The lab outlet', is_active=true,
  description='Find what floats with the meter, bond it, prove it and power the lab. HP is the score.'
  WHERE mission_id='SCH-SOLO-01';
UPDATE public.circuit_levels SET title='The Floater', is_active=true,
  description='A coupling that never bit and a green wire on the neutral. Trace, bond and prove it. HP is the score.'
  WHERE mission_id='SCH-BOSS-01';

-- =====================================================================
-- 4. For the dashboard: each mission with its location
-- =====================================================================
CREATE OR REPLACE VIEW public.mission_locations WITH (security_invoker = true) AS
SELECT c.id AS level_id, c.level_number, c.mission_id, c.title, c.part, c.is_scored, c.is_active,
       l.location_number, l.location_id, l.name AS location_name, l.npc_name, l.boss_name AS location_boss
  FROM public.circuit_levels c
  LEFT JOIN public.locations l ON l.location_number=c.location_number
 ORDER BY c.level_number;

-- Check:
-- SELECT * FROM public.locations ORDER BY location_number;
-- SELECT level_number, mission_id, title, location_name, is_active FROM public.mission_locations;
