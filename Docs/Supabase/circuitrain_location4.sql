-- CircuiTrain: Location 4 is playable (run once in the Supabase SQL editor, after circuitrain_locations.sql).
-- Safe to run again: every statement only sets values.
--
-- 1. The Industrial Factory location is active on the map and the dashboard.
-- 2. Its three missions get their real titles and descriptions, and are active.

-- =====================================================================
-- 1. The location
-- =====================================================================
UPDATE public.locations SET is_active=true WHERE location_number=4;

-- =====================================================================
-- 2. Its missions
-- =====================================================================
UPDATE public.circuit_levels SET title='The new light', is_active=true,
  description='A new LED light hangs unwired over the machine table. Watch the clamp meter read the row, then lock out the circuit and wire the light.'
  WHERE mission_id='FAC-INTRO-01';
UPDATE public.circuit_levels SET title='The flickering row', is_active=true,
  description='One light flickers, one never lit. Lock out, fix both, test and prove it with the clamp. HP is the score.'
  WHERE mission_id='FAC-SOLO-01';
UPDATE public.circuit_levels SET title='Lord Overload', is_active=true,
  description='Machines tapped onto the lights overload the circuit. Find it with the clamp, give the machines their own circuit, fix and prove it. HP is the score.'
  WHERE mission_id='FAC-BOSS-01';

-- Check:
-- SELECT * FROM public.locations WHERE location_number=4;
-- SELECT level_number, mission_id, title, is_active FROM public.circuit_levels WHERE mission_id LIKE 'FAC-%' ORDER BY level_number;
