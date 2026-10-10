# Three workshop missions and consequential Madame Short

Status: **desktop Main implementation and verification passed**. Unity EditMode passed **262/262** and the final actual Main walkthrough passed **1,661 checks with zero failures** at `2026-10-08T05:05:42.4098745Z`. Current four-assembly compilation, visual review, GDD structure, whitespace and final saved scene-state checks passed. This record covers the October 8 owner-approved revision; hardware acceptance and later locations remain unfinished.

The active first location is **Workshop lamp → Tools and circuit basics → Madame Short**, within five locations and eleven parts. The first task is independent and has no boss. Current teaching is unscored and includes successful manual fault response. The final challenge has its own twenty-item score, competency and safety gates. Ordinary mission names appear in player UI. The removed unknown box, tags, reporting and handover do not return.

## Evidence identities

| Part | Content | Rubric / preparation |
|---|---|---|
| `HUB-LAMP-01` | `hub-lamp-first-1` | `gdd-0.9-first-lamp-1` |
| `HUB-INTRO-01` | `hub-introduction-2` | Unscored observed tool/symbol/guided-lamp/fault practice |
| `HUB-SHORT-01` | `hub-madame-short-2` | `gdd-0.9-short-2` |

Old `HUB-BOSS-01`, `hub-madame-short-1`, `hub-introduction-1` and all earlier tool/lamp results retain their meanings, IDs and versions. The October 7 **248 EditMode tests / 1,330 Main checks** were for the preceding two-part source state, documented in [its dated record](MainLocationOne_2026-10-07.md). They do not verify this revision.

## Current verification record

| Check | Evidence path | Current status |
|---|---|---|
| Unity 6000.4.11f1 EditMode suite | [TrainingTests.xml](TrainingTests.xml), [test progress](TrainingTestProgress.txt) | Passed: 262/262, zero failed/skipped/inconclusive; `2026-10-08 04:45:46Z`–`04:50:00Z`, duration 254.1336557 seconds; XML written `04:50:01Z` |
| Actual Main end-to-end route, faults, retries, results and transfer | [TrainingShellPlayMode.txt](TrainingShellPlayMode.txt) | Passed 1,661 checks, zero failures; `2026-10-08T04:58:11.9521522Z`–`05:05:42.4098745Z`. Includes safe Retry and full safe Replay, four independent results and exact repeated instructor transfer |
| Animation clips deform the supplied mesh and are distinct | [MadameShortAnimation.json](MadameShortAnimation.json), Main walkthrough/captures below | Passed: six skeletal performances on fourteen joints; minimum pairwise mesh difference 0.1529623717. Main observes entrance deformation, live miniature and continuing defeat motion after results |
| Production Main setup and no detached test scene | [MainShortFinalScene_2026-10-08.txt](MainShortFinalScene_2026-10-08.txt) | Confirmed `2026-10-08T05:06:20.4332941Z`: actual `Assets/_CircuiTrain/Scenes/Main.unity` loaded, `playing=False`, `dirty=False`. Earlier MainShortSetup.txt is authoring history only |
| Four standalone assembly compilations | [ShortFinalCompile_2026-10-08.txt](ShortFinalCompile_2026-10-08.txt), produced by `Tools/Validate_Training_Compilation.ps1` | Passed current reset-fix source: CircuiTrain.Training, Assembly-CSharp, CircuiTrain.Training.Tests and Assembly-CSharp-Editor. Exit 0 confirmed at approximately `2026-10-08 04:57:56Z`; captured output was written `04:57:46Z`. Existing obsolete-API warnings remain; this is compilation, not Unity test execution |
| Active eleven-part catalog and preserved archive integrity | `Tools/validate_gdd.ps1` output | Passed after this documentation audit: five locations, eleven parts, one first task, five introductions, five bosses, six scored tasks; archive retains 25 cards / 480 items. Structure only; no runtime approval |
| Whitespace and final Main state | Git check / [final scene inspection](MainShortFinalScene_2026-10-08.txt) | Final scoped `git diff --check Assets/_CircuiTrain Docs Tools` passed exit 0; new source files passed separate trailing-whitespace checks. Main is loaded, saved and out of Play Mode |

The animation report identifies entrance, idle, laugh, hurt, angry and defeat with measured mesh displacement and pairwise pose differences. The supplied Generic rig has no facial, jaw or finger controls. Laughter uses body motion and a fixed electronic chuckle. The silent miniature mirrors the animated model without duplicate cues. Final Main checks and reviewed captures confirm the live character, opposing HP and reactions; the saved result keeps both the animator and portrait camera running while defeat motion advances.

The final replay verifies the focus and control corrections: the schematic hides during controlled tool use and the boss cinematic; the location label hides when boss HP is shown; and controller Confirm selects the physical target before isolation without also clicking a focused Pause button. Reviewed demonstration captures show bent copper ends touching the contacts, simulated heat glow and the 25–29-second meter recheck on the repair terminal contacts.

The foreground meter follow-up is resolved: the source hides the static `BATTERY TRAINER` label whenever `ControlledMeterVisible` is true. Final [MainControlledMeterClipsLamp.png](MainControlledMeterClipsLamp.png), generated `2026-10-08 05:05:38Z`, was inspected: READY is unobstructed, the static label/schematic are absent and both physical lamp clips/rack remain visible.

The final replay passes sound checks for all fourteen permanent workshop clips, audible listener/settings and nonzero engine output (peak 0.3280), with one fixed clip/pitch for each Hover, Press, Toggle, Confirm and Error type. Repeated same-type cues are identical; pointer/controller focus does not duplicate a button cue, disabled buttons emit none, and workshop Select/Cancel/Error reuse the corresponding UI cues. The four manual tool lessons, meter clip/activation checks and physical-symbol route all completed.

Replay/Retry selects a fresh mission before its entrance, resets fixture/counters/HP and restores idle world/miniature poses while preserving required refresher gates. The final walkthrough observes both entrance routes and completes the second full safe replay. The EditMode test assembly is unchanged by these presentation changes; 262/262 remains the reported core-suite result rather than a claimed later rerun.

For the opt-in actual Main smoke, the harness temporarily disables previously enabled native Mouse/Keyboard/Gamepad devices while injecting its synthetic input, then restores their enabled states on cleanup. It retains the production input configuration through cloned smoke settings. This isolates queued device events after the previous meter assertion; it is desktop Main verification, not physical Bluetooth-controller testing.

## Verified checks

The final Main walkthrough covers the physical route, presentation, fault response, Retry/Replay and transfer. The EditMode suite additionally verifies state/evaluator, migration, prerequisite and safety-gate edge cases.

- First screen frames Ohmar with tools stowed, shows the current mission title, preserves account/login behavior and hides all boss presentation.
- Actual selection, bridge grip/carry/lock/release, two wire preparation/position/tightening sequences, two meter contacts and deliberate switch-on save the initial result. Next reaches teaching without relabelling that score.
- Every tool receives its purpose, actual demonstrated controls and successful manual use; symbol matches use physical trainer parts. No answer grid or repeated dialogue buttons appears.
- The 32-second animated close-ups show normal path, unwanted contact/current shortcut, protection, plug disconnection, meter verification, physical contact removal, recheck and restoration. The bent copper ends visibly touch the contacts, the heat glow communicates simulated danger, and the 25–29-second check uses the repair terminals. Watching grants no manual fault completion or boss unlock.
- The learner physically disconnects the source, independently attaches both meter clips and activates the check, identifies/removes the contact, rechecks, reconnects with the rocker off and deliberately powers the lamp. Successful unscored practice alone permits the final encounter.
- The schematic is hidden during controlled tool use and the boss cinematic, leaving the meter readout and active workpiece clear. Before isolation, controller Confirm selects a physical target without also activating Pause; a connected-source meter check exits tool control without verifying isolation and the rocker remains selectable afterward.
- The nine-second skippable menacing entrance precedes creation of the assessed attempt. Authored mesh movement is visible. The live miniature contains visible model pixels below boss HP at top right, opposite player HP at top left, with the location label hidden to prevent overlap.
- Actual premature power-on trips protection and removes 20 HP without pretending the source plug is disconnected. Held/repeated input cannot repeatedly count the same supplied incident.
- A controlled excessive stripper pull creates no committed fault before the separate lock. Committing it makes exposed copper visible, invalidates the repair/check state, removes ten additional HP and triggers the boss reaction.
- Source disconnection and rocker position remain separate. An unchecked off-switch reconnection retains a procedural safety incident without a current/trip; an on-switch short trips protection. Recovery never erases the safety gate.
- Leaving the faulty attempt saves its failed result. Retry first restores the fresh fixture, zero incident counters, idle world/miniature and both HP values at 100 before the menacing entrance. A clean retry finishes six objectives with 100/100 Competent, no failed gates, defeated Madame and the lit checked lamp.
- Replay from that saved success also starts with the restored ready/entrance state, then completes another full safe six-objective 100/100 encounter. The original successful frozen result remains immutable.
- Initial lamp result, failed boss, safe retry and safe replay are four independent saved records. History and repeated instructor import preserve all four exact versions and observations without duplicates. Required repeated-failure practice remains replayable and unscored.
- Four compact result controls, sound preferences and one fixed clip/pitch per UI type remain consistent. Next is unavailable for the unimplemented residential introduction. No player-facing research assessment labels appear.

## New capture paths

These outputs of `ExerciseShortCircuitLocation` were checked against the final run beginning `2026-10-08T04:58:11.9521522Z`. Existing shared tool-operation captures remain available for the manual controls. Reviews below refer to inspected images rather than filenames alone.

| Capture | Intended observation | Review |
|---|---|---|
| [MainShortWorkshopOpening.png](MainShortWorkshopOpening.png) | Ohmar first, title and no boss/tools | Reviewed `2026-10-08 04:58:26Z`: clear Ohmar view, ordinary title, one job cue/Start mission, stowed tools and no boss/HP |
| [MainShortWorkshopResult.png](MainShortWorkshopResult.png) | Independent first-task score and Next | Reviewed `2026-10-08 04:59:02Z`: lit assembled lamp, SAVED RESULT, 100/100 Competent and four compact Next/Replay/Back/Details controls |
| `MainShortSymbol0.png` through `MainShortSymbol3.png` | Four physical symbol matches | Reviewed `2026-10-08 05:01:20Z`, `05:01:27Z`, `05:01:35Z`, `05:01:42Z`: battery/switch/bulb/wire highlights match the diagram; ordinary title, Your turn phase, one cue and separate Confirm controls; no answer grid |
| [MainShortDemonstrationShot1.png](MainShortDemonstrationShot1.png) | Bent contact ends, unwanted current shortcut and simulated heat glow | Coordinating reviewer inspected `2026-10-08 05:02:37Z`: bent ends touch both heads, pink heat/contact effect and orange current bypass |
| [MainShortDemonstrationShot3.png](MainShortDemonstrationShot3.png) | Physical supply disconnection | Coordinating reviewer inspected `2026-10-08 05:02:43Z`: blue plug visibly separates from supply, rocker off |
| [MainShortDemonstrationShot5.png](MainShortDemonstrationShot5.png) | Pliers carry the unwanted contact clear | Coordinating reviewer inspected `2026-10-08 05:02:51Z`: close jaws grip/lift copper clear |
| [MainShortDemonstrationShot6.png](MainShortDemonstrationShot6.png) | Corrected-contact recheck with clips on the repair terminals | Coordinating reviewer inspected `2026-10-08 05:02:56Z`: plug removed, copper aside and CONTACTS OK clips on lamp terminals |
| [MainShortFaultPractice.png](MainShortFaultPractice.png) | Manual fault practice before unlock | Reviewed `2026-10-08 05:03:02Z`: blue source-plug highlight, visible contact, short disconnect/isolation cue |
| [MainShortIsolationMeter.png](MainShortIsolationMeter.png) | Independently attached supply clips | Reviewed final `2026-10-08 05:05:02Z`: separate clips on disconnected trainer-side contacts, clear READY readout, schematic/static label hidden |
| [MainShortCheckedRepairPractice.png](MainShortCheckedRepairPractice.png) | Unscored repair checked before reconnect | Reviewed `2026-10-08 05:03:23Z`: copper clear, plug removed, dark lamp and reconnect-then-switch cue |
| [MainShortIntroductionComplete.png](MainShortIntroductionComplete.png) | Current preparation complete, no score | Reviewed `2026-10-08 05:03:24Z`: lit lamp, unscored completion and Start Madame Short/Back controls |
| [MainShortBossReady.png](MainShortBossReady.png) | Boss, animated miniature and opposing HP without location-label overlap | Coordinating reviewer inspected `2026-10-08 05:03:26Z`: clear world/miniature, opposing HP 100, no location-label overlap, short goal |
| [MainShortMenacingEntrance.png](MainShortMenacingEntrance.png) | Moving supplied boss during entrance with schematic hidden | Coordinating reviewer inspected `2026-10-08 05:03:29Z`: enlarged raised hands/face, INTRODUCTION phase, schematic hidden and different miniature pose |
| [MainShortMistakeTrip.png](MainShortMistakeTrip.png) | Protected power-on mistake, laugh and HP 80 | Coordinating reviewer inspected `2026-10-08 05:03:40Z`: HP 80, dark bulb, rocker highlight and protection/disconnect cue |
| [MainShortOverStripBeforeLock.png](MainShortOverStripBeforeLock.png) | Held excessive pull before committing | Reviewed `2026-10-08 05:03:52Z`: enlarged jaws, sleeve/copper and blue pull arrow over blurred bench; hold/move/lock controls and HP 80 |
| [MainShortPlayerCreatedFault.png](MainShortPlayerCreatedFault.png) | Exposed copper, reaction and HP 70 | Coordinating reviewer inspected `2026-10-08 05:03:53Z`: exposed contact visible, plug removed, player HP 70/boss HP 67 and pliers cue |
| [MainShortFailedResult.png](MainShortFailedResult.png) | Preserved failed safety evidence | Reviewed `2026-10-08 05:03:53Z`: 20/100 Not Yet Competent, safety review, HP 70, disabled Next and Retry/Back/Details |
| [MainShortRetryEntrance.png](MainShortRetryEntrance.png) | Fresh reset before Retry's entrance | Coordinating reviewer inspected `2026-10-08 05:03:56Z`: HP 100/100, reset moving world actor/live miniature, INTRODUCTION phase and schematic hidden |
| [MainShortCheckedRepairBoss.png](MainShortCheckedRepairBoss.png) | Final repair check with source still disconnected | Coordinating reviewer inspected `2026-10-08 05:05:40Z`: unplugged source, dark bulb, player HP 100/boss HP 33 and correct reconnect cue |
| [MainShortBossComplete.png](MainShortBossComplete.png) | Saved six-objective 100/100 Competent safe Retry result | Coordinating reviewer inspected `2026-10-08 05:04:48Z`: lit lamp, saved 100/100 Competent, player HP 100/boss HP 0 and four compact controls; Next disabled for coming-soon content |
| [MainShortReplayEntrance.png](MainShortReplayEntrance.png) | Fresh reset before successful Replay's entrance | Coordinating reviewer inspected `2026-10-08 05:04:51Z`: reset actor/miniature, HP 100/100 and fresh INTRODUCTION cinematic pose |
| [MainShortBossReplayComplete.png](MainShortBossReplayComplete.png) | Additional full safe Replay result | Coordinating reviewer inspected `2026-10-08 05:05:41Z`: lit lamp, saved 100/100 Competent, player HP 100/boss HP 0 and four compact controls, with ordinary mission labels |

## Remaining acceptance

Desktop verification does not establish Android gyroscope/Cardboard/recenter, physical Bluetooth-controller comfort, target-phone performance or Android IL2CPP/storage/sharing acceptance. Later eight campaign parts remain coming soon. The protected battery fixture and simulated meter state are not a real installation, measured current, certification of isolation or approved PEC protection specification. Final art/hands/audio, source provenance and qualified curriculum/electrical review remain separate work. No participant approval is granted by this record.
