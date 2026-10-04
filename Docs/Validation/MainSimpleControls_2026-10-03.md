# Main: select, point and Use

The October 3 owner correction replaces repeated dialogue buttons and separate manipulation controls with one sequence: select an actual tool, point at its work target, press Use once. GDD Sections 8.1, 29.1 and 29.2 record this decision.

The later [hardware correction](MainHardwareClarity_2026-10-03.md) supersedes this document's fixture screenshots and mutable Main input report. The dated control/Core results below remain historical evidence for this control revision.

## Implemented behavior

- Actual saved Main, supplied room/bench/Ohmar/tools and documented tool derivatives. The bench remains flush against the rear wall; meter leads stay permanently attached. No detached test scene substitutes for Main.
- One short purpose cue, automatic demonstration, actual world tool selection, targeted Use and automatic next lesson. No Show me, My turn, Pick up or Next tutorial buttons. The four successful actions provide preparation without a duplicate selection rehearsal.
- Mouse/controller aiming and click/A share the same validated target rules. Selection only readies a tool. Use begins an assisted visible screw turn, wire placement, stripping or probe-contact animation. No wheel rotation, grip, pull or release input is required. The meter requires a separate targeted Use on each contact.
- Wrong tools/targets cannot complete the action. Pause/focus interruption cancels unfinished playback without credit. Completed work remains unchanged; a cancelled action needs a fresh Use.
- M1 uses its overhead fixed row, selected-tool highlight and explicit Confirm. That confirmation includes checking the shown identity, avoiding a separate inspection-button chore. M2 builds the same bulb circuit through seven tool stages, then deliberate switch-on. Its HUD has only optional Pause. Results remain brief, with numeric scoring inside optional Details/history.

## Evidence and history

New teaching records use `hub-tools-hands-on.2`; accepted player `Use` and engine `AdvanceUse` are stored separately. Historical manual `.1` records remain replayable and cannot contain the newer commands. Assisted animations are not evidence of manually measured gripping, rotating, pulling or release.

The lamp remains content `hub-lamp-02.1`, fixture `isolated-battery-lamp-1`, feedback `lamp-coaching-1`. Use-based evidence selects rubric `gdd-0.8.4` with target/action descriptions; historical manual evidence retains `gdd-0.8.3` and its exact descriptions/feedback. The evaluator and import validation check the evidence against the saved rubric. Competence/completion gates, twenty item IDs and 100 maximum points remain intact.

## Verification

Unity 6000.4.11f1 EditMode passed **207/207 tests**, ending `2026-10-03 10:18:55Z`: [Test Runner XML](TrainingTests.xml). New cases cover all four targeted actions, both contacts, cancellation, persistent preparation without duplicate rehearsal, exact simple/manual lamp transfer and rejected forged rubric labels. All four standalone compiler checks also passed; compilation is not test execution.

The initial actual Main walkthrough passed at `2026-10-03T10:22:30.2513113Z`. After selection-hint, stale-marker and outline-visibility refinements, the final actual Main walkthrough **passed** at `2026-10-03T10:37:34.0344184Z` with **467 successful checks**: [Main input report](TrainingShellPlayMode.txt). It exercises real Input System frames, rather than awarding progress through UI callbacks.

The walkthrough verifies automatic uncredited demonstrations, no tutorial action buttons, a highlighted candidate before confirmation, hidden stale operation markers, mouse/D-pad/joystick selection, wrong tools/targets, one Use per operation and two separate meter contacts. It also verifies automatic next lessons and preparation without duplicate selection rehearsal; M1 fixed-row confirmation/correction/reporting; all seven lamp stages, blocked early switch, cancelled animation/controller resume, real retry practice, unfinished abandonment, compact results/optional numeric Details and exact repeated instructor transfer. Existing account forms and remembered username are retained; tests use labeled internal accounts.

Final Editor inspection at `2026-10-03T10:39:08.7714746Z` confirmed Play Mode stopped, only `Assets/_CircuiTrain/Scenes/Main.unity` loaded and `dirty=False`.

Captured Main views were visually inspected:

- [Overhead selection](MainSimpleSelectTool0.png): four fixed tools, bright gold candidate outline, one short selection cue and no tutorial buttons.
- [Driver use](MainSimpleUsingTool0.png), [meter contact](MainSimpleUsingTool1.png), [placed wire](MainSimpleTool2.png) and [stripped wire](MainSimpleTool3.png): focused workpiece, actual tool assets and brief feedback.
- [Lamp operation](MainSimpleLampOperation1.png), [assembled circuit](MainLampReady.png) and [lit result](MainLampLit.png): same workpiece and deliberate final power action.

## Limits

Internal desktop/virtual-controller validation does not establish physical phone/controller acceptance, Cardboard support, final tool/fixture art, first-person hands, participant usability or electrical/curriculum approval. M3, the first-location bosses and Symbols content are still unfinished. This change verifies targeted simulated actions; it does not establish manual tool dexterity or real electrical-work competence.
