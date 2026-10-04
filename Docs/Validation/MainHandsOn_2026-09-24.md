# Main hands-on tutorial

The owner clarified that tool introductions must explain, demonstrate actual use, let the player control the tool, verify the operation, and only then offer Next tool. This supersedes the earlier selection/bobbing-tool walkthrough. The GDD records the correction in Sections 8 and 29.1.

## Implemented in Main

- Ohmar explains one tool, then the camera frames the disconnected trainer on the supplied workbench.
- Demonstration moves and operates the actual tool using a separate instance of the same operation rules. It cannot complete learner practice.
- The player aligns and turns the screwdriver; places both meter probes on the marked trainer contacts; grips, carries and releases the copper sample with pliers; and grips, pulls and releases the marked insulation with the stripper.
- Selecting a tool only picks it up. Wrong alignment, passive screwdriver holding, partial probe contact and incomplete sample movement cannot complete the lesson. Release and explicit Next tool are required.
- Mouse pulling is measured from actual pointer displacement. Holding a stationary pointer cannot keep removing insulation. Menus/focus interruption release held input and require re-arming.
- Versioned learning evidence restores partial hands-on practice. Legacy selection flags cannot bypass it, while finalized assessment history remains unchanged. The independent Mission 1 rubric remains twenty items / 100 points.

## Controls

| Action | Mouse / keyboard | Controller |
|---|---|---|
| Move the working end | Mouse over the trainer, or WASD | Left stick |
| Hold / squeeze | Hold left mouse button | Hold right trigger |
| Turn screwdriver | Mouse wheel, or Q/E | Right stick left/right |
| Pull insulation | Drag toward you while holding | Left stick down while holding |
| Let go | Release left mouse button | Release right trigger |
| Continue | Next tool after success | Select Next tool after success |

## Assets and scope

Main retains the supplied room, bench, shelf, board, Ohmar, screwdriver and meter. Pliers preserve the original five geometry components and texture, split into articulated arms. The supplied diagonal cutter had no stripping notches: the derivative retains its red handles and uses newly authored paired notched jaws. Source models remain intact. See [derivative provenance](../../Assets/_CircuiTrain/Art/Tools/Practice/AssetProvenance.md).

Probes, the screw and disconnected sample are trainer fixtures. Meter contact feedback is a simulation of placing probes, not an electrical reading or proof that an unknown circuit is safe. Final tool appearance/technical review, first-person hands, physical controller/phone acceptance and the remaining first-location work are still outstanding.

## Validation

- Initial new Unity suite: 170/171 passed. The one failed test still expected old selection-only advancement; its expectation was corrected to require operation, release and explicit Next tool.
- Main Play Mode passed at `2026-09-24T14:57:44.5413372Z`, including all four actual mouse/controller operations, incorrect alignment, no automatic selection/demonstration credit, two probe contacts, actual carry/pull, stationary-mouse rejection, explicit advancement, the first-mission assessment/history and the second-mission route.
- The corrected Unity suite passed **171/171** at `2026-09-24 15:02:36Z`, followed by a Main walkthrough pass at `2026-09-24T15:04:29.3123298Z`. Screenshot review also identified meter-label scaling that needed further correction.
- September 26 continuation replaces Mission 1's action menus with physical workbench manipulation, readies the tool directly from My turn, and fixes the meter-label scale. See [the latest Main evidence](MainWorkbench_2026-09-26.md) for current-source validation and limits.

Reports: [Unity tests](TrainingTests.xml), [actual Main walkthrough](TrainingShellPlayMode.txt).
