# HUB-TOOLS-02: Tool safety check

Internal implementation of GDD Sections 28 and 29.2. This extends the existing session/provider, Main briefing, history and instructor transfer; it does not replace the designed UI shell.

## Implemented behavior

- A saved HUB-TOOLS-01 pass unlocks the second mission. Existing first-mission records and legacy retry grants remain compatible.
- Thirty unscored actions teach rotation/inspection, four condition decisions, rejection tags, quarantine, inspected replacements, unreadable-rating reporting, task-card PPE, deliberate use confirmation and final review. Correct steps persist immediately; incorrect practice requires correction and creates no score. Restart restores progress.
- The independent check starts with no observations, decisions, replacements or PPE inherited from practice. Condition cards require deliberate inspection. Viewing an item or navigating tabs creates no assessed evidence.
- Twenty stable `HUB-TOOLS-02-T/P/A/S1..5` items total 100. Passing requires at least 60 and no failed gate. Procedure/accuracy corrections retain their earlier evidence; unobserved safety behaviors earn zero. Time and hint requests do not reduce points.
- Requesting use opens a separate confirmation. Confirmed use of a damaged original, unchecked replacement or equipment without task PPE blocks the action and records G2, freezes the attempt and saves a Failed result. An incorrect classification is not a gate.
- Mission-specific retry permission prevents a Mission 1 refresher from authorizing a Mission 2 retry. Technical interruptions remain Invalid and preserve earned retry permission. Earlier saved passes survive later failures.
- Versioned inspection actions, practice, scores, gate evidence and feedback travel through the existing schema-3 export/import. Imports preserve history rather than granting local preparation or local route progress.
- A separate runtime 3D blockout displays originals, quarantine, replacements, rotation and PPE state. Mission 1's world controls are disabled while Mission 2 is active. It is an inspection prototype, not final tool art.

## Fixture and approval boundary

The internal task card represents **disconnected handling only**, with eye protection and work gloves. It supplies no electrical ratings, live-work procedure or claim that handling gloves are electrically rated. Four authored condition cases are a sound driver, a split driver handle, a split lead with unreadable rating, and worn/corroded pliers. Source/rule references remain Draft (`TOOL-001 / SAFE-002`); content, rubric and participant-use review are still required. The current refresher repeats the inspection contrast and safe-kit preparation using these cases.

Mission 3 and the remaining bosses/Symbols content are still unavailable. Hands, final assets/animation/audio, phone VR/Cardboard, physical Bluetooth-controller acceptance, Android persistence/sharing and performance remain separate unfinished acceptance work.

## Verification

Final Unity 6000.4.11f1 run: **145/145 EditMode tests passed**, ending `2026-09-21 10:07:02Z`. The suite adds 34 Mission 2 cases to the prior 111-test baseline. New coverage includes prerequisite enforcement, independent starting state, restart at three practice positions, atomic completion on storage failure, twenty-item arithmetic, wrong/corrected classifications, sequence correction, missing evidence, gate freeze with high scores, pause/deduplication, mission-specific refreshers, interrupted retries and mixed-mission import.

Main Play Mode smoke **passed** at `2026-09-21T10:09:22.9309314Z`. It exercised the original access/dashboard/map/briefing route, all Mission 1 tutorial/rehearsal/assessment behavior, Mission 2 prerequisite unlock and briefing, all thirty practice actions through real UI callbacks, fresh assessment state, 100-point submission, explicit unsafe-use confirmation, G2 failure and retention of prior competence. Repeated instructor import preserved all five exact mixed-mission attempts. Synthetic gamepad/mouse checks cover the existing Mission 1 workstation; Mission 2 was exercised through task-control callbacks, not physical hardware.

Inspected `ToolSafetyInspection.png`, `ToolSafetyAssessment.png` and the final `ToolSafetyResult.png`. Original/replacement labels were clarified after the first capture; the final result keeps the saved quarantine/PPE state. All four assemblies pass `Tools/Validate_Training_Compilation.ps1`; remaining compiler warnings are pre-existing deprecated Unity API calls outside this implementation. No request files remain pending. The smoke retains a clearly labeled internal learner and its five attempts in the local development database.
