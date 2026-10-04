# Continuation verification — 2026-09-14

Scope: HUB-TOOLS-01 internal desktop slice, GDD 0.8, Unity 6000.4.11f1. No mission, electrical rule or participant content was promoted to Approved.

## Editor validation

- `Tools/validate_gdd.ps1`: PASS — 25 cards, 24 scored missions, one unscored refresher, 480 rubric items. Document structure only.
- Unity compiled the changed training UI and tests without compilation errors. Existing obsolete-API warnings remain elsewhere.
- The existing SQLite `BusyTimeout`/constructor-disposal correction passed a fresh 32-case baseline run, superseding the original 29 setup failures.
- [TrainingTests.xml](TrainingTests.xml): **34 passed, 0 failed**, ended 2026-09-14 10:48:32 UTC. New cases verify a refresher retry grant through restart/invalid recovery until a valid retry, and exact valid/abandoned/invalid history transfer into a separate instructor database. The latter checks pseudonym exclusion, deduplication and reproducible aggregates.

## Play Mode checks

Used the saved `HubToolsSlice.unity` scene, real `ProductionTrainingProvider`, SQLite and screen button callbacks. Automation invoked UI callbacks through the Unity bridge and allowed/rebuilt the screen between actions. This is an Editor Play Mode smoke check, not a Unity PlayMode Test Runner suite or a physical mouse/controller usability session.

1. Created `SMOKE-20260914`, completed orientation and all four teaching/practice steps, deliberately chose a wrong tool at each guided step and verified practice created no scored history.
2. Used the assessment UI to inspect/read/select/place all four tools, complete the safety card, review and submit: **Passed, 100/100**, each category 25. The initial result hid its explanation. Optional hint/evidence/explanation disclosure did not alter the score.
3. Confirmed abandonment after interaction, submitted another failed attempt, completed the required unscored refresher and verified retry eligibility. Three scored attempts remained (one pass, two failures). Canceling a later attempt before assessed interaction added no result.
4. Stopped Play Mode, reloaded the saved scene and started again. The profile, all three results and refresher permission survived. The reopened 100-point result again hid its explanation.
5. Exported `.ctrain` from learner history. Set up temporary Instructor Mode, created synthetic `SMOKE-STUDENT`, previewed/assigned/imported the file and imported again: three attempts remained. This UI check used the same installation; the EditMode regression separately verified transfer into another installation with exact evidence equality.
6. Verified wrong-PIN rejection and correct temporary-PIN login, locked Instructor Mode and removed only the test credential created by this run. Labeled internal smoke history remains for inspection.
7. Queued Input System Escape during assessment and verified pause. Queued Start on a temporary synthetic Gamepad and verified resume, then removed that device. No physical Bluetooth-controller, gyro, Cardboard or Android result is inferred.

Screenshots: [saved result](TrainingPlayMode-Result.png), [instructor evidence](TrainingPlayMode-Instructor.png). These show a blockout and coded desktop interface, not final art.

## Changes

- Added named `TrainingBack` input for Escape and gamepad east/start/select. It pauses/resumes assessment, backs out of ordinary pages, locks Instructor Mode when leaving the roster, respects focused text editing and blocks leaving a pending save.
- Stage transitions clear stale tray-review notices and disclosure/quit state.
- Moved history Back above the evidence list so initial focus does not scroll past the overview.
- Added the persistence/transfer regressions and refreshed checkpoint/traceability evidence.

## Remaining acceptance

Text demonstration panels and tool proxies remain. Hands/NPC integration, later graph-based missions, Main-shell migration, full versioned teaching/refresher/review transfer records, instructor graphs/filters, Android sharing, Cardboard and device acceptance are unfinished. Real controller-only completion, input-field cancellation and pending-save Back protection still need dedicated input regression coverage; the pending-save session freeze has an EditMode test.

The separate circuit harness remains at **13/15** in its 2026-08-20 report: enclosure bonding and aggregate overload are known failures, still present in inspected rule code. It was not rerun or changed here. The 34 training tests do not establish electrical-rule coverage.

No target-phone performance, electrical-compliance or participant-approval claim is made. Storage remains `Application.persistentDataPath/InternalDevelopment/circuitrain-v1.sqlite3`, with exports in its `Exports` folder. Use test codes only.
