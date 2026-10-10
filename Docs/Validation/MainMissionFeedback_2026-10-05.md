# Main mission feedback and results

Owner correction: audible tool interaction, visible mission start/end and saved score, result navigation, a clear explanation of the former red-tag box, and distinct mission/task text. Implemented in the saved Main route.

## Changes

- Permanent Resources sound bank with fourteen original synthesized cues: selection, lock, screw friction, grip, stripping, seating, clips, meter, operation completion, mission start/end, cancellation, error and switch. The four-voice player uses the SFX mixer bus and existing mute preference. Pointer movement cannot produce unbounded sound playback. UI focus now includes keyboard/controller selection feedback.
- Unity's Game preview mute was found **true** during setup and turned off. Existing gameplay sound preferences were retained. The Main mixer produced nonzero output, with a measured peak of **0.3280**, during the real scene walkthrough; this confirms engine output, not Android/speaker acceptance.
- Upper mission title/phase and short start/end notices; distinct guidance, demonstration and current-task accents/labels. Saved results do not incorrectly inherit the assessment timer's paused label.
- Default result shows the durable score and competency status, Next mission, Replay/Retry, Back to missions and optional Details. Required retry preparation is retained. A failed completion/safety gate includes its recorded reason. The result panel stays below the workpiece so the lit bulb can remain visible.
- Next is available from passed M1 to the implemented M2 lamp. After M2 it is disabled with a coming-soon cue; M3 and later first-location missions remain unfinished.
- The sealed unknown test box has a missing safety check. One cue asks the learner to leave it disconnected and report to Ohmar. No red tag or extra wiring task is added. Existing evidence versions and gate predicates remain unchanged.
- Visible rack selection takes priority over a stale HUD hit. A parked mouse no longer blocks stick/keyboard movement or controller grip/lock. Normal focus-loss cancellation and assessment pause remain active.

## Verification

Unity EditMode passed **235/235**, ending **2026-10-05 14:21:38Z**; see [test results](TrainingTests.xml). GDD structure passed 25 cards and 480 declared rubric items. All four standalone assembly compiler checks passed.

Final-source actual Main passed **1,429 checks with zero failures** at **2026-10-05T14:55:27.4814939Z**; see [walkthrough report](TrainingShellPlayMode.txt). It covers all manual lesson feedback, start/end notices, readable task/result labels, immediate saved score, Next availability and focus, optional Details, the visible completed bulb, both direct and required-practice retries, actual mission-map navigation, preserved saved results and identical instructor transfer. The second retry deliberately leaves the mouse on the rack while operating the wire with the controller, covering the input fix.

Visual review inspected [mission guidance](MainRoomOverview.png), [unknown-box cue](MainUnknownBoxFeedback.png), [M1 result](MainRoomResult.png) and [lit bulb with saved score](MainLampLit.png). These are captures from the real Main run. Intermediate runs exposed an outdated generic-audio assertion, a completed-result pause-label defect, rack/controller input problems and an overstrict one-failure retry assertion; the final run follows the GDD's actual refresher policy. The harness can resume an externally paused assessment through the normal Resume button without changing production focus protection.

Main's existing unsaved scene change was saved before validation, preserving the prior disk version at `Temp/TrainingBackups/Main-before-validation-20261005-135728-1203d1cc7db346898556eb1694575d9c.unity`. No scene rebuild or discard was used.

Post-run Editor inspection at **2026-10-05T14:56:52.2375825Z** confirmed Main alone loaded, `playing=False`, `dirty=False`, with no pending requests. Final-source compilation passed all four assemblies after the walkthrough.

Audio source/provenance: [Workshop audio](../Assets/WorkshopAudio.md). Physical phone/Cardboard, Bluetooth hardware and qualified technical/curriculum acceptance remain unverified.
