# Main operation guidance and workshop presentation

Owner request: replace opaque target circles with blue translucent pulsing part highlights and movement arrows; magnify stripping without moving the room camera, blur the background, improve Ohmar and texture the walls. Implemented and verified through the actual saved Main route.

## Changes

- Operation guidance copies the actual screw-head, cut-band, wire, clamp or contact mesh with a blue translucent rim/fill shader. There is no drawn solid target pad. Gold inventory/identification selection remains distinct. Gentle unscaled-time pulses affect the visual materials only.
- A soft blue directional ribbon shows wire pulling/positioning. A clockwise arc arrow surrounds the locked screw. Locking clears pull arrows; completion, cancellation and pause clear operation guidance. These effects cannot change assessed evidence or drive tool motion.
- Stripping shows enlarged live copies of the selected articulated tool, wire, sleeve and guidance against a softly blurred room snapshot. The snapshot excludes those same originals so it cannot show duplicate tools/wires. The room camera stays stable during the pull. Pointer coordinates map back to the same actual work plane; controller grip, movement, separate lock and release stay intact. The existing side rail and short cue remain readable.
- Ohmar uses a derivative of his unchanged supplied GLB: 17,984 / 5,984 / 2,784 triangles, twenty bones, retained live tutor animations and original placement. Desktop color/normal maps are 2K with 1K Android overrides. The existing skeleton, controller, tutor camera poses and original Mobile assets are retained. See [asset register](../Asset_Register.md) and [measured derivative report](../AssetReports/manong_ohmar_detail.json).
- Main's walls/ceiling use original procedural plaster color and normal maps. The workbench remains flush with the rear wall, and the brown decorative circuit backing remains scenery.
- GDD Sections 8.1, 19 and owner decision 26 record the presentation changes and Ohmar's specific budget exception. Scoring, competency gates, evidence versions and account flows are unchanged.

## Verification

Final-source actual Main passed **1,515 checks with zero failures** at **2026-10-05T15:50:24.0874918Z**. [Walkthrough report](TrainingShellPlayMode.txt) includes:

- All four manual tutorial operations and the complete two-wire lamp build using real Input System mouse/keyboard/controller events.
- Blue part targets, clockwise/pull arrows and changing pulse intensity while input remains responsive.
- Magnified pointer projection/inverse round trips, a stable room camera during stripping, all eight corners of the entire removed sleeve inside the unobstructed work view, and arrow removal after locking.
- Existing cancel/focus/pause behavior, automatic tutorial advancement, overhead no-drag identification, required retries, saved results and identical instructor-transfer evidence.
- Textured plaster maps, detailed skinned mesh references, actual live tutor-animation vertex deformation and stable world-space character height.
- Existing audible tool/mission feedback, results/navigation, completed bulb and login/registration route.

All four final-source standalone assembly compiler checks passed. These complement Unity compilation and the Main walkthrough; they are not a new NUnit test result. The prior **235/235 EditMode** pass ending `2026-10-05 14:21:38Z` is the unchanged core baseline; EditMode was not rerun for these presentation-only changes. GDD structure passed 25 mission cards and 480 declared rubric items.

Visual review inspected [Ohmar and plaster](MainRoomOverview.png), [clockwise guidance](MainOperationScrewTutorial0.png), [magnified stripping/pull](MainBlueStripPullTutorial.png), [lamp stripping](MainBlueStripPullLamp0.png), [removed sleeve](MainControlledLockedTool3Tutorial.png), and [completed lamp/results](MainLampLit.png). These are real Main captures, not a detached development scene.

Intermediate verification exposed a starting-tip framing issue and an incorrect local-space character-height assertion. The final view uses explicit viewport-to-work mapping and checks character height in world space. A visual pass also removed blurry duplicate foreground originals and reserved space for the entire sleeve. Temporary failed-run captures are retained under `Temp/TrainingBackups/PresentationRuns`, outside the production evidence folder.

Scene changes used a saved-Main backup at `Temp/TrainingBackups/Main-before-presentation-20261005-152918-017.unity`; the Ohmar prefab also has a disk backup. No room rebuild or discard was used. Final Editor inspection at **2026-10-05T15:52:51.7133837Z** confirmed Main alone loaded, saved (`dirty=False`), out of Play Mode and with no pending requests. Unity-generated empty-value trailing spaces in the mentor prefab were trimmed without changing serialized values.

Phone/Cardboard/Bluetooth hardware, Android shader/performance/memory/thermal behavior and final technical/curriculum acceptance remain unverified. M3 and the remaining first-location missions are still unfinished.
