# Main selection and single-bulb task

The September 29 owner revision is implemented in the actual Main workshop. Mission 1 uses a closer bench camera, a persistent gold selection outline and a separate Confirm action. Mission 2 uses one battery-lamp workpiece and the four previously learned tools. The GDD records these changes in Sections 8, 29.1 and 29.2.

## Player interaction

- The tutorial retains brief explanation, demonstration, player-controlled operation, verification and explicit Next tool. Demonstration or selection cannot grant tool-use completion.
- Mission 1: select a tool, card or world target, inspect when needed, then Confirm. Clicking or holding a tool alone writes no assessed choice and moves no prop. Selection remains visible while the pointer travels to Confirm. Confirm also handles return/correction, STOP marking and the final job-sheet report.
- Mission 2: strip, position and tighten the first wire, repeat for the second, then complete two separate meter contacts. Each operation requires measured movement and deliberate release. Operate the actual battery-pack switch to light the bulb after the build and check.
- Lamp operation has only optional Pause on the HUD. Wrong-tool and early-power requests receive brief contextual corrections. The premature power request stays in the evidence and cannot light the bulb.
- Pause or focus interruption cancels a held lamp tool without completing it. Retry practice repeats actual operations on the same workpiece.
- Default results show brief competency feedback, one Continue/Practice action and optional Details. Numeric score and rubric remain available inside Details/history.

## Verification

Unity **6000.4.11f1** passed **198/198 EditMode tests**, ending `2026-10-01 12:11:30Z`. This includes seven-operation completion, bounded/incorrect input, deliberate release, early power, incomplete-trainer gating, pause cancellation, active/final save failures, restart, refresher grants and historical/current transfer. The October 3 changes after that run affect only Main presentation and the Editor walkthrough; Core sources remain unchanged. [Test report](TrainingTests.xml).

The final actual Main walkthrough **passed** at `2026-10-03T06:58:43.5950208Z`. It completed the four tool lessons, close selection rehearsal, separate mouse/controller confirmation, no-evidence selection/drag checks, assignment/return, STOP/report, brief results/Details/history, selection refresher and a second independent M1 pass. It then completed all seven lamp operations, blocked an early physical switch request, rejected a wrong tool with brief feedback, canceled a fully progressed but unreleased tool on pause, resumed by controller, switched on the completed bulb, checked optional score Details, repeated the physical lamp refresher, saved a partially started abandoned build as incomplete/unlit and compared repeated instructor imports to the exact saved history. The STOP/mock selection outlines remained inside the closer camera view. No focus interruption occurred. [Main input report](TrainingShellPlayMode.txt).

The first October 3 Main run passed at `2026-10-03T06:50:29.7426050Z`. Visual review then found a STOP/mock outline extending beyond the closer view; its offset was corrected and a viewport check added. Brief wrong-tool/early-switch correction checks were also added. A follow-up stopped because its Editor-update bounds check read the host window size (1280×886) while the fixed Game canvas rendered at 1920×1080; the captured view showed the controls inside the canvas. The check now uses the root canvas pixel rectangle. The final run above verifies these changes.

Rendered Main frames were visually inspected: [close confirmed choices](MainSelectionAssignments.png), [selected STOP mark](MainSelectionSafety.png), [unpowered bulb task](MainLampStart.png), [stripping operation](MainLampOperation3.png), [two-contact check](MainLampOperation6.png), [ready but unlit](MainLampReady.png) and [lit bulb with brief outcome](MainLampLit.png). The operation captures also cover the same workpiece during the unscored refresher; neither playback nor screenshot capture grants learner credit. Main was restored to one saved scene in Edit Mode, with no validation request left pending.

The October 1 walkthrough reached the completed lamp and physical refresher but stopped at an incorrect empty-abandonment expectation. Repository policy discards an abandoned attempt containing no events. The corrected walkthrough starts an actual partial tool operation before leaving, then verifies the saved incomplete outcome and unlit bulb. No repository abandonment policy was changed.

World actions use synthetic Input System mouse/gamepad devices through real Main frames. UI transitions invoke existing button callbacks; they cannot substitute for tool-operation evidence. This is desktop integration evidence, not physical Bluetooth controller or Android acceptance. Current Core/runtime/test/Editor assemblies also pass the standalone Unity/Roslyn compilation check. The GDD structure check passes with 25 mission cards, 24 scored missions and 480 declared items; it does not validate electrical content.

## Versions and remaining scope

M1 keeps `hub-tools-01.2` and its existing assessment semantics. New M2 records use `hub-lamp-02.1`, rubric `gdd-0.8.3`, fixture `isolated-battery-lamp-1` and feedback `lamp-coaching-1`. Historical condition/PPE results retain their original evaluator. `TRAINER-INCOMPLETE` is an internal simulation completion requirement, not a PEC safety rule.

The supplied room, Ohmar and tool models/recorded articulated derivatives remain the visual basis. The bulb, holder, source, switch, wires and terminals are recognizable blockout geometry requiring technical/art review. Hands, final tutor motion/audio, source/license acceptance and physical phone/controller testing remain unfinished. Cardboard XR is absent from the current package manifest. Mission 3, both bosses and the Symbols route remain unimplemented; this is not completion of the whole first location.

See [first-location status](../First_Location_Status.md) for the remaining route.
