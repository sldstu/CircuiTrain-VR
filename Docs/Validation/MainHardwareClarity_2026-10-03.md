# Main: hardware scale and wire clarity

The October 3 owner correction requests smaller screws, a believable switch, cables that clear other objects, copper curved around the terminal shaft, and removal of the large STOP/card labels. GDD Sections 8.1 and 25 record the correction.

## Implementation

- Shared tutorial/lamp terminal heads measure 22 mm instead of 54 mm, with bevelled edges, recessed slots, threaded shanks and 26 mm washers. Driver tips enter the slot floor.
- Seven copper strands form a fixed-radius hook around the shaft, above the washer and below the head. The visible placement animation carries the straight end above the head, lowers outside it, slides alongside the shaft, then forms the hook. Cached mesh buffers preserve length without per-frame allocations.
- The battery has a panel-mounted bevelled bezel and pivoting rocker with surface I/O marks. There is no floating OFF/ON label. Reduced bulb illumination preserves the switch surface detail; the teal work mat gives the black wire contrast.
- Supply cables follow separate rounded lanes and height layers: the black run stays beneath the red jacket while it lowers; the red supply clears the black cable at crossings. Fixed holder cables connect through rear terminal lugs and side sockets. Permanent meter cables exit above the meter body and approach the work from the front. Selection/highlight bounds use the stable meter body, so changing cable curves cannot move the choice target.
- Large STOP/unknown-state/card TextMeshes are removed. A small plain red tag and sealed enclosure appear only during M1's contextual marking/report task, within the work area. The same marking event and competence gate remain.

Controls remain select → point → Use, with automatic demonstrations/next lessons. M1 identification retains its fixed overhead row and separate Confirm. No new action menus, dialogue series or assessment/rubric changes were added.

## Validation

All four standalone assembly checks passed before Unity import; Unity then compiled the integrated runtime and Editor harness. The earlier **207/207 EditMode tests** ending `2026-10-03 10:18:55Z` remain the unchanged Core baseline, not a new test run for this art revision.

After final lighting, prop-position and moving-cable refinements and fresh Unity compilation, the actual saved Main route passed **976 checks** at `2026-10-03T11:45:28.1675149Z`: [Main input and geometry report](TrainingShellPlayMode.txt). Fresh terminal, switch, cable, gameplay and safety-task captures were visually inspected. Earlier 940-check hardware runs at `11:25:33.2573577Z` and `11:33:28.9040896Z` preceded the added moving-jacket clearance checks; the final run supersedes them.

Final Editor inspection at `2026-10-03T11:46:31.1791565Z` confirms Play Mode stopped, only saved `Assets/_CircuiTrain/Scenes/Main.unity` loaded, `dirty=False`, and no pending smoke/refresh request.

The walkthrough inspects measured world mesh geometry and rendered wire segments. It covers head scale, copper angular coverage/seating, copper clearance through the placement animation (minimum 0.900 mm), moving insulation/other-supply clearance, permanent cable/body clearance, supply/battery/holder and supply/supply clearance (minimum 24 mm at crossings), rocker surface markings and tilt, and absence/contextual visibility of the safety props. It also traverses all four player tool lessons, M1 confirmation/correction/report/refresher, seven lamp stages, both meter contacts, blocked premature power, pause/controller resume, retry practice, partial abandonment, compact results/Details and exact instructor transfer.

Close-up captures are made inside Main and restore the gameplay camera after each image:

- [Terminal A](MainHardwareTerminal0.png) and [terminal B](MainHardwareTerminal1.png): copper hooks beneath the smaller screw heads.
- [Rocker off](MainHardwareRockerOff.png) and [rocker on](MainHardwareRockerOn.png): panel bezel, actual tilt and surface markings.
- [Cable routes](MainHardwareWireRoutes.png), [assembled lamp](MainLampReady.png) and [contextual red tag](MainSelectionSafety.png).

## Scope

These are internal desktop/virtual-controller results. Authored fixture dimensions are simulation art, not manufacturer/electrical specifications. Physical phone/controller, final art/hand presentation and curriculum/electrical acceptance remain open. M3, bosses and Symbols are outside this hardware correction and remain unfinished.
