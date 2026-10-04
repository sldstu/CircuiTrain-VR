# Main hands-on workbench

The September 25 owner direction is implemented in the real Main route: short contextual prompts, direct manipulation of tools, and no tool-choice or placement menu during Mission 1's workstation rehearsal or independent assessment. The original account screens, supplied room, workbench, Ohmar and saved session/provider contracts remain in use.

## Player flow

- Each tool gets one short explanation, an actual operation demonstration, and player-controlled practice. **My turn** readies the tool. There are no HUD action buttons during the operation; verified use and release unlock **Next tool**.
- Rehearsal teaches board inspection, reading a physical job card, inspecting the actual tool, holding it, moving it into a job area, releasing it, and returning it to its original bench spot.
- Assessment uses the same physical objects. A held tool follows the pointer or left stick. Only release inside an empty job area records placement; a missed drop restores the tool without placement evidence. Returning an assigned tool requires carrying it home and releasing it.
- The safety clipboard opens one required question at a time. Finishing those answers returns to the workbench. The review clipboard records the final tray review and opens the explicit hand-in control.
- Clicking visible tools while the safety panel is open cannot create pickup evidence. Pause and focus interruptions cancel local carrying without inventing a placement.

## Controls

| Action | Desktop | Gamepad |
|---|---|---|
| Point at an object | Mouse | D-pad cycles physical targets |
| Inspect a tool | Right-click | Y / north button |
| Read a card / inspect board | Left-click | Right trigger |
| Pick up a tool | Hold left mouse button | Hold right trigger |
| Carry | Move mouse / WASD | Left stick |
| Place / return | Release over job area / original bench spot | Release right trigger over the same area |
| Pause assessment | Escape | Start |

Tool-operation controls remain documented in [the hands-on tutorial note](MainHandsOn_2026-09-24.md).

## Validation

The first actual Main walkthrough passed at `2026-09-26T13:20:47.4417425Z`. It exercised all four tool operations, zero operation buttons, physical rehearsal, missed-drop rejection, mouse placement, D-pad/trigger/stick placement, Mission 1's saved 100-point result, history, Mission 2's existing pass/G2 routes, and exact repeated instructor transfer.

Review afterward found oversized physical labels and two panel-flow gaps. Labels were reduced, legacy pickup during Mission 1 panels was removed, and safety completion returned to the bench. All four relevant assemblies passed the standalone compiler check. The final September 26 rerun passed M1's tutorial, workbench, saved result and history, then failed because M2's Quarantine button extended outside the resized Game view. That run was not a full pass. The September 28 practical-ending work supersedes M1's quiz/panel flow and includes a responsive HUD correction.

The unchanged Core suite's most recent Unity result is **171/171 passed**, ending `2026-09-24 15:02:36Z`. These are Editor tests, not phone/controller hardware acceptance. Main's automated walkthrough drives synthetic Input System mouse/gamepad devices through real frames and the actual scene; UI menu transitions use their existing button callbacks.

Reports: [Main Play Mode](TrainingShellPlayMode.txt), [Core tests](TrainingTests.xml). Screenshots: [tool operation](MainToolUse1.png), [carrying a tool](MainWorkbenchUse.png), [prepared workbench](MainWorkbenchAssessment.png).

## Remaining work

At this checkpoint, first-person hands, final technical/art review, phone/Cardboard and physical controller acceptance remained unfinished. Mission 2's condition/replacement presentation and interaction menus still needed the same hands-on treatment. Mission 1's targeted refresher was still a choice-based recall step; the September 28 continuation replaces it with bench actions. Later first-location missions/bosses were not implemented by this change; see [the route status](../First_Location_Status.md).
