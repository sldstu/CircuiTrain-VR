# Location one: introduction and Madame Short

Owner request: reduce every location to Introduction → Main mission/boss, finish location one in the actual Main workshop, open on Manong Ohmar before tools, remove the unknown box/report task, display the current mission clearly and use one consistent sound per UI type.

**Location one is functionally complete and verified on desktop in the actual Main scene.** The final walkthrough passed **1,330 checks with zero failures**. The remaining eight campaign parts and phone/controller, final-art/audio and expert acceptance are unfinished.

## Implemented scope

The production catalog contains five location pairs, ten parts total. Only **HUB-INTRO-01** and **HUB-BOSS-01** are implemented. The map opens location one's two parts directly. Residential, school, factory and power-plant introductions/bosses remain locked and marked coming soon.

The introduction begins with Ohmar describing the job while the tools and rack are stowed. A top title/phase identifies the current part before gameplay. Each of four supplied tools receives its purpose, a demonstration with matching controls and successful manual player use. The useful battery, switch, bulb and wire symbols are demonstrated on the actual trainer parts; the player confirms a highlighted physical part rather than an answer button. A separate controlled pliers demonstration and player correction remove a harmless bridge before one guided lamp build.

The introduction is unscored. It produces no quiz result, competency rating, stars or assessed attempt. Saved successful practice observations unlock Madame Short. Supported manual tool teaching can be reused; historical assisted teaching is upgraded through append-only new practice evidence.

Madame Short uses the reviewed animated production prefab at the front-right of the work area, clear of the bench and shelf. Her ready camera frames the boss, short diagram and visible bridge fault before one isolated battery-lamp trainer carries the entire assessed task: remove the bridge with held grip, movement, separate lock and release; strip and seat both wires; tighten both screws with ordered clockwise input; attach both meter clips and check; then deliberately switch on. Nine completed physical operations reduce the boss's remaining integrity. Watching, idle time, previews and unconfirmed movement grant no completion.

The active route has no unknown box, Tell Ohmar requirement, red tag, job-slip placement or separate tool-selection assessment. It retains the side rack, active-tool-only 3D presentation, blue pulsing part highlights and arrows, close operation views, live enlarged stripping, detailed Ohmar, textured walls, flush bench and decorative brown-backed wall circuit. The original registration/login forms and automatically assigned learner identifiers are preserved.

UI activation, focus/navigation, toggle and other cue types each use a consistent clip and pitch. Binding/rebinding a mission row preserves its sound listener. Mechanical tool sounds retain distinct grip, lock, turn, strip, seating, meter and completion feedback.

## Evidence versions and progression

| Evidence | Identifier |
|---|---|
| Introduction | `HUB-INTRO-01` / `hub-introduction-1` |
| Boss attempt | `HUB-BOSS-01` / `hub-madame-short-1` |
| Boss rubric | `gdd-0.9-location-one-1` |
| Fixture | `isolated-battery-lamp-bridge-1` |
| Feedback | `madame-short-coaching-1` |

The boss has a new twenty-item, 100-point evaluator and retains the 60-point competency threshold. The visible `SHORT-TRAINER-INCOMPLETE` requirement prevents an unfinished bridge/assembly/check/switch task from passing; it is an internal trainer completion requirement, not a new approved PEC safety rule. Frozen observations determine the saved result. Required retry practice is unscored and cannot alter old attempts. Technical interruptions remain invalid rather than failed scored attempts.

Old HUB-TOOLS-01/02 attempts, content/rubric versions, scores and transfer evidence stay historical. Their passes never unlock the new boss. Current-route dashboard completion counts ten parts; unscored introduction completion uses a completion state without pretending to be a competency result. Results show the **SAVED RESULT** phase and four compact navigation buttons, including Replay/Retry, Back to missions and optional Details. Next remains disabled while residential content is unavailable. A saved outcome is not labeled as a paused active run. Instructor transfer preserves the new versioned practice and boss evidence without granting imported instructor records as local player progress.

## Verification status

Unity **6000.4.11f1** EditMode passed **248/248 tests**, with zero failures, ending `2026-10-06 16:33:19Z`. New location tests cover observed manual preparation, symbol/bridge prerequisites, nine boss objectives, persistence/restart, physical refresher permission, incomplete/high-score failure, invalid interruption, transfer replay and fabricated-completion rejection, transactional introduction-save failure and supported manual/assisted teaching compatibility. Provider tests verify unscored introduction status, saved unlocks, failure/refresher behavior, retained lifetime passes and exclusion of old passes from new boss progression.

All **four standalone assemblies** passed the final-source Unity/Roslyn compiler check. This is compilation evidence, not a hardware test. The GDD validator passed **five active locations, ten active parts, five introductions and five bosses**, separately preserving the **25 archived cards / 480 rubric items**. `git diff --check` passed with exit code 0.

**Final actual Main walkthrough: PASSED, 1,330 checks, zero failures**, at `2026-10-06T17:27:48.4517049Z` (October 7 local time). See the [actual Main walkthrough log](TrainingShellPlayMode.txt). The final run includes the following corrected findings:

- Catalog filtering waits until the map opens, preserving authored references before provider resolution and restoring original login startup. The direct two-part picker says “Introduction, then the boss.”
- Confirm must be released after pause/resume, focus changes and stage transitions before it can act again. A held Resume input previously selected the wrong tool; the final run verified release protection and a clean saved 100-point result.
- Interrupted bridge selection clears without an error or boss-progress credit. Completed unscored retry practice gives a short toast and mission-end sound before returning from Refresher to Ready.
- The diagram uses an explicit CanvasRenderer and UIVertex mesh path to avoid blank output. The boss and ready camera are clear of shelf/bench occlusion, with the bridge fault visible before starting. Checks passed for diagram culling, visible mesh, opacity and full screen bounds, plus boss size, visible major bounds and non-overlap with the shelf and bench.

Earlier or partial runs are superseded by this final-source result.

The Main walkthrough used its real account registration/login path and drove mouse, keyboard and synthetic Bluetooth-style gamepad inputs through the runtime controls. It verified Ohmar-first framing, stowed tools, all manual lessons, four physical symbol practices, demonstrated/player bridge correction, guided unscored lamp completion, saved boss unlock, actual boss/diagram, held-Resume release protection, interruption cleanup, integrity from nine observed operations, the physical switch, a saved 100-point Competent result, compact result/navigation controls, consistent UI sounds and exact repeated instructor transfer.

Final captures were visually reviewed:

| Capture | Observed result |
|---|---|
| [Opening](MainLocationOneOpening.png) | Ohmar is clear, tools are stowed and the stray overlay name is absent. |
| [Symbols](MainLocationOneSymbol0.png) | Actual battery, open-switch, lamp and wire strokes render; the active symbol and physical part are highlighted blue. |
| [Bridge practice](MainLocationOneBridgePractice.png) | The copper bridge and side tool rack are visible during practical pliers use. |
| [Introduction complete](MainLocationOneIntroductionComplete.png) | The bulb is lit and no 100-point score is shown for unscored practice. |
| [Boss introduction](MainLocationOneBossIntroduction.png) | The whole boss is at the front-right, clear of the bins; Ohmar, the table and the complete diagram remain visible. |
| [Boss result](MainLocationOneBossResult.png) | The bulb is lit, objectives show 9/9 and the saved result is 100/100 Competent. SAVED RESULT and four compact buttons are visible; Next is disabled with residential content coming soon. |

At `2026-10-06T17:39:50.2442926Z`, final editor inspection showed **Main alone loaded, dirty=False and playing=False**. The reviewed captures and final log belong to the completed reduced location-one walkthrough.

## Limits

Location one is functionally complete on desktop as an isolated battery simulation in Main. Final hands/tool/fixture art, mentor/boss/audio presentation acceptance and curriculum/electrical/source-license review remain unfinished. Android phone gyroscope/Cardboard/recenter, physical Bluetooth controller usability, lifecycle/performance, IL2CPP SQLite and file-sharing/picker acceptance are outstanding. Cardboard is not installed. Synthetic gamepad input does not prove phone/controller hardware acceptance. The eight later campaign parts remain unimplemented.
