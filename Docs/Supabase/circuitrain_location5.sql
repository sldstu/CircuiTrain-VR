-- CircuiTrain: Location 5 is playable (run once in the Supabase SQL editor, after circuitrain_location4.sql).
-- Safe to run again: every statement only sets values.
--
-- 1. The Power Plant location is active on the map and the dashboard.
-- 2. Its three missions get their real titles and descriptions, and are active.

-- =====================================================================
-- 1. The location
-- =====================================================================
UPDATE public.locations SET is_active=true WHERE location_number=5;

-- =====================================================================
-- 2. Its missions
-- =====================================================================
UPDATE public.circuit_levels SET title='The new circuit', is_active=true,
  description='A new exhaust fan waits for its circuit in panel DP-1. Watch the clamp read a circuit, then lock out the main, fit the right breaker and wire the fan.'
  WHERE mission_id='PWR-INTRO-01';
UPDATE public.circuit_levels SET title='The breaker that never trips', is_active=true,
  description='Outlet C''s wire runs hot on a 40 A breaker. Lock out, fit the 20 A breaker, redo the burnt end, test and prove it with the clamp. HP is the score.'
  WHERE mission_id='PWR-SOLO-01';
UPDATE public.circuit_levels SET title='Archibald the Arc', is_active=true,
  description='Every earlier boss''s trick in one open, live panel. Never work inside it live; find each fault, fix it and prove the panel. HP is the score.'
  WHERE mission_id='PWR-BOSS-01';

-- Check:
-- SELECT * FROM public.locations WHERE location_number=5;
-- SELECT level_number, mission_id, title, is_active FROM public.circuit_levels WHERE mission_id LIKE 'PWR-%' ORDER BY level_number;
