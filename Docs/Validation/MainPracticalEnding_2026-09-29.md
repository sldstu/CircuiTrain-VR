# Main practical ending and retry practice

The owner's direction is implemented in the actual Main workshop: brief contextual instructions, physical tool handling and a practical mission ending. The existing login/registration screens, supplied room, workbench, tools and Ohmar remain in use.

## Player flow

- The four tool introductions retain explain, demonstrate, player use, verification and explicit Next tool. Demonstrations cannot grant learner completion, and active tool use has no HUD action buttons.
- Rehearsal and independent assessment use board/card inspection and hold, carry, release and return actions on the actual workbench tools.
- Carry the STOP tag onto the unknown-state mock fixture. This marks the mock; it does not operate or energize it. A missed drop grants no safety evidence.
- Pick up the job sheet after checking the tray and release it in Ohmar's handover area. Pickup records review; release records the report and submits an assessment. Holding or moving the sheet alone cannot submit.
- A missed handover or interruption returns the sheet to its bench spot. During guided practice, picking it up again preserves the completed review and still requires the physical handover; it cannot strand the learner at the report step.
- The default saved result has one next action (Continue or Practice) and optional Details. Detailed evidence and history are available only when requested.
- Retry preparation uses the missed tools on the same bench: pick up, place, return, then place again, followed by STOP-tag, review and handover. Saved progress resumes after restart. Only the completed physical sequence grants a retry; old choice-based completion cannot bypass it.

## Controls

| Action | Desktop | Controller |
|---|---|---|
| Point at tools, cards or fixtures | Mouse | D-pad cycles physical targets |
| Inspect a tool | Right-click | Y / north button |
| Read card / inspect board | Left-click | Right trigger |
| Pick up tool, STOP tag or job sheet | Hold left mouse button | Hold right trigger |
| Carry | Move mouse / WASD | Left stick |
| Place, return or hand over | Release over the destination | Release right trigger over the destination |
| Pause assessment | Escape | Start |

Focus loss or pause cancels carrying without inventing a placement. [Tool-operation controls](MainHandsOn_2026-09-24.md) remain unchanged.

## Persistence and assessment

New M1 assessments use `hub-tools-01.2`, rubric `gdd-0.8.2`, fixture `disconnected-tool-tray-2` and feedback `coaching-2`. The rubric retains twenty stable items and 100 points. Historical `hub-tools-01.1` results retain their original quiz evidence/evaluator and transfer unchanged. The physical rehearsal uses `hub-tools-01.rehearsal-2`.

The final refresher handover and retry permission commit together. A failed save cannot grant the retry. Imported learning evidence cannot manufacture local progress or retry permission. Returning learners with an existing M1 pass can continue M2 after its own preparation; taking a new M1 assessment requires the current M1 preparation.

## Verification

Unity 6000.4.11f1 passed **183/183 EditMode tests**, ending `2026-09-29 10:42:41Z`. This includes historical/current version transfer, practical action scoring, rejected quiz shortcuts, interrupted/resumed refresher work, restart after job-sheet review, atomic handover/save failure and the M2 prerequisite migration regression. [Unity test report](TrainingTests.xml).

The final actual Main walkthrough passed at `2026-09-29T10:45:15.9462783Z`: original account forms, four tool operations, physical rehearsal, mouse/controller assignments, STOP tag, job-sheet handover, saved 100-point result, optional evidence/history, physical refresher, a second independent assessment, M2's existing pass/G2 flows and exact repeated instructor transfer. The run deliberately missed the handover in both rehearsal and refresher, verified no completion, then picked the sheet up again without repeating review and completed the physical handover. No focus interruption occurred in this final run. [Current walkthrough report](TrainingShellPlayMode.txt).

The earlier full run at `2026-09-29T10:37:23.9389246Z` preceded the dropped-sheet recovery fix; earlier September 28/29 partial runs were interrupted by focus loss. The final run above supersedes those results. World actions use synthetic Input System mouse/gamepad devices through real Main frames; menu transitions invoke their existing UI callbacks. This is desktop integration evidence, not physical controller or phone acceptance.

The workbench camera was lowered to avoid ceiling clipping. The mock's old label now hides beneath the placed STOP tag; the resulting cue points to the job sheet. Rendered Main frames were inspected for the table, tools, Ohmar and legible STOP tag: [marked fixture](MainPracticalSafety.png), [handover](MainJobHandIn.png), [short result](MainRoomResult.png), [physical refresher](MainPracticalRefresher.png).

## Remaining scope

Mission 2 still uses its existing condition-action menus and lacks complete damaged-condition/replacement visuals. It is the next interaction/content task. First-person hands, final technical/art review, physical Bluetooth controller and Android/Cardboard acceptance remain unfinished. Later first-location missions and bosses are not implemented by this change. See [first-location status](../First_Location_Status.md).
