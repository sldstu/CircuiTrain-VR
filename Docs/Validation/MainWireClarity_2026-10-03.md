# Main: flush-wall bench and visible wire operations

Owner direction: the latest correction requires no gap behind the bench, more detailed screws/connection parts and a clearer purpose for the third and fourth tools. It supersedes the earlier rear-clearance request. GDD Sections 8, 29.1 and 29.2 record the current direction.

## Saved scene and presentation

- Actual `Assets/_CircuiTrain/Scenes/Main.unity`, using the supplied workshop, bench, Ohmar and tool assets/recorded derivatives. No detached gameplay test scene replaces this route.
- Bench: 2.15 m wide, 1.20 m deep, 0.94 m high, center z = 2.35 m. Rear edge and rear wall front face meet at z = 2.95 m; measured gap is 0.00 m. The scene was backed up before saving at `2026-10-03T08:59:47.7986697Z`.
- Closer actual-operation camera. Pliers grip a prepared insulated wire, carry the copper end into a terminal clamp and release; the tool withdraws to reveal the result. The stripper removes a hollow marked sleeve from that wire and reveals seven copper strands. Jacket/core stay connected throughout the operation. A single short cue names the action or visible result.
- Tutorial and lamp share authored bevelled screw heads, physically recessed straight slots, helical threaded shanks, annular washers and terminal plates/supports. The supplied screwdriver fits the straight slot.
- Lamp terminal centers are 0.52 m apart. The second loose wire no longer occupies the completed first terminal. Visible battery sockets, insulated wires and fixed holder leads connect the workpiece visually through the two clamps to the bulb holder.
- M1 still uses four fixed tools, an overhead camera, gold selected-tool outline, arrow/D-pad/stick selection and one Confirm. Permanent meter cables/probes and existing SFX remain. No identification dragging, extra operation-button grid or paragraph debrief was introduced. Core action IDs, persistence, rubric versions and competence gates remain unchanged.

## Verification

All four standalone compiler checks passed for final source. They are compilation evidence, not Unity test execution. The unchanged Core baseline remains 198/198 EditMode tests ending October 1 at 12:11:30Z; presentation work did not rerun that suite.

The first full actual Main walkthrough passed at `2026-10-03T09:03:17.2092647Z`. The final walkthrough, including the last released-pliers and visible-connection refinements, **passed** at `2026-10-03T09:12:50.2726615Z` with 556 successful checks. Final report: [TrainingShellPlayMode.txt](TrainingShellPlayMode.txt). The captured overview, detailed fastener, placed wire, stripping before/after and lamp states were visually inspected.

The walkthrough exercises the original account forms, actual tool demonstrations, mouse/controller operations, wrong alignment, insufficient pull, deliberate release and explicit Next Tool. M1 verifies keyboard Enter, joystick/A, B correction, focus without evidence, fixed tools and no drag selection. M2 verifies all seven released operations, wrong-tool and early-switch correction, held-tool pause cancellation, controller resume, both meter contacts, deliberate switch-on, real refresher operations and unlit partial abandonment. Results/history/instructor transfer retain exact saved evidence. The final visual checks also verify that a placed wire remains in the clamp and the released pliers reveal it.

## Captured views

- `MainRoomOverview.png`: supplied bench flush against the wall.
- `MainToolUse0.png`: recessed slotted fastener and washer beneath the actual screwdriver.
- `MainPliersPositioned.png`: copper positioned in the clamp after release.
- `MainWireBeforeStrip.png` and `MainWireAfterStrip.png`: intact jacket versus exposed copper and removed sleeve.
- `MainLampReady.png` and `MainLampLit.png`: same prepared workpiece before and after deliberate switch-on.

## Remaining scope

These are internal desktop Main checks with virtual Input System devices, not physical Bluetooth controller, Cardboard or target-phone acceptance. Source/technical/rubric review, final workpiece art, hands, physical audio mix and phone performance remain open. The first location still requires M3, the Tools boss and the Symbols route/boss. Runtime fixture meshes are owned and destroyed by `MainToolPractice`; dimensions are readable simulation art rather than electrical installation specifications.
