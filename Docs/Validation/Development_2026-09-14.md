# Development verification — 2026-09-14

Scope: continuation of the existing HUB-TOOLS-01 internal development slice, using GDD 0.8.

**Historical verification note:** the pending-rerun and pending-Play-Mode statements below are superseded by [the continuation report](Development_2026-09-14_Continuation.md). The current XML contains 34 passing tests, not the original 29 failures.

## Verified

- `Tools/validate_gdd.ps1`: PASS — 25 mission cards, 24 scored missions, one unscored refresher, 480 rubric items. This validates document structure only.
- Unity 6000.4.11f1 imported the new scripts and generated `Assets/_CircuiTrain/Scenes/HubToolsSlice.unity` and its 25-entry catalog through `TrainingSliceBuilder`.
- After the recovery fixes, Unity's bundled Roslyn compiler compiled the current Training core, Training tests, Assembly-CSharp and Assembly-CSharp-Editor sources using the Editor-generated response files. All four returned exit code 0. Outputs went to ignored `Temp/*.validation.dll`; the running Editor's assemblies were not replaced. Existing obsolete-API warnings remain in unrelated scripts.

## Initial test run and correction

The Editor Test Runner returned [TrainingTests.xml](TrainingTests.xml): 29 cases, all failed in SetUp at `TrainingRepository`'s `PRAGMA busy_timeout=5000` non-query call. SQLite returns a value for this pragma; sqlite-net's non-query method raised `SQLiteException: not an error`. Because construction threw before assignment to the fixture's repository field, the database handle was also left open and teardown could not remove the temporary file.

Corrected initialization to use sqlite-net's `BusyTimeout` property and dispose the connection if any constructor initialization fails. The current core compiles with Unity's bundled compiler. The running Editor was still using its earlier test assembly when the report was produced; **the corrected suite has not yet passed**. New regression tests are not represented by that 29-case report.

The Unity bridge reports no connected Editor instance. Resolve any Editor dialog, refresh changed assets/scripts, then rerun validation. The validation entry point now refuses dirty scenes and retains its report callback across domain reloads. No Play Mode or test pass is inferred from compilation.

Run `CircuiTrain > Training > Run EditMode Validation` after the Editor finishes importing. The result path is `Docs/Validation/TrainingTests.xml`. Tests include fresh-profile guided practice through saved assessment/restart, the final teaching checkpoint, and a real SQLite write-lock failure that must freeze the terminal reason until save retry.

## Play Mode acceptance still required

1. Open `Assets/_CircuiTrain/Scenes/HubToolsSlice.unity` and press Play.
2. Create a test learner; complete orientation, four demonstrations and guided selections. A wrong guided selection must stay unscored.
3. Start the independent check. Inspect the board, read job cards, inspect/choose/place tools, answer the four safety questions, review and submit. Correct all twenty criteria for the 100-point fixture.
4. Verify the initial result hides the full correction; open a hint/evidence/explanation by choice. Check keyboard/gamepad navigation and scrolling.
5. Stop and restart Play Mode. Reopen the saved result and export the pseudonymous `.ctrain` file from history.
6. Set up Instructor Mode using development code `CIRCUITRAIN-DEV` and a new local PIN. Add a consenting test-code roster record, preview the export, assign/import it, then import it again and verify no duplicates.
7. Repeat with failures, a required refresher, abandonment and interrupted recovery.

Storage remains the pre-existing internal development database under `Application.persistentDataPath/InternalDevelopment/circuitrain-v1.sqlite3`. Export files are under its `Exports` folder. Use test codes only. This is a desktop workflow prototype; Android sharing/file picking, Cardboard rendering, final character/prop integration, normal Main-shell migration, detailed graph/statistics views and participant approval remain outstanding.
