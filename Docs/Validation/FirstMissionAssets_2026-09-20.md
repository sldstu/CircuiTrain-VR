# First mission: real-asset integration and task UI

Scope: HUB-TOOLS-01 and its existing tutorial, through the original Main UI. The first location is not complete; no later mission was enabled. This is internal desktop development evidence.

## Changes

- Reviewed six repository tool models in Blender and recorded hashes, geometry counts, texture dimensions and source renders under `Docs/AssetReports/Tools`.
- Published a 472-triangle, 1K-texture multimeter identification derivative with URP materials and an Android ASTC texture override. Its blank display mesh covers the reading painted onto the source. The prop is not an operational measuring instrument and grants no test/safety evidence.
- Added `HubToolVisualSet` and serialized it in Main, HubToolsWorkshop and HubToolsSlice. Demonstrations and learner placements render the supplied model under the existing stable tool transform. Existing workstation hitboxes, session commands and scoring remain authoritative.
- Added Tools, Safety and Review task sections using the existing style asset, rounded buttons and amber active-section styling. Tool inspection and choice controls are paired. Changing sections does not score or count as tray review; the explicit review action remains separate. Incomplete submissions remain possible with their earned evidence.
- Updated the scene builders so newly built scenes can reuse the same visual set. Added an opt-in asset publisher and prevented Play Mode smoke from starting during EditMode validation.

## Verified

- Unity **6000.4.11f1** compiled the changes.
- **99/99 EditMode cases passed** at `2026-09-20 13:32:18Z`; see [Test Runner report](TrainingTests.xml). The new integration test checks the supplied meter's 500-triangle budget, URP material assignments, blank-display object, absence of extra colliders, wrong-placement display, return to tray and exact evidence count. Existing tests cover scoring, preparation, recovery, persistence and transfers.
- The final [Main Play Mode smoke](TrainingShellPlayMode.txt) passed at `2026-09-20T13:33:41.8975425Z`. It exercised fresh-profile navigation through the original dashboard; all four unscored lessons; a deliberately wrong practice choice; synthetic mouse/gamepad target actions; pause and rejected paused input; the new UI sections; saved 100-point pass; intentional failed submission; retry; history; reopening the database; and duplicate import into a separate instructor database.
- The smoke confirms Main contains no Mock-namespace components and resolves all shell providers to durable training. It verifies the supplied visual is present and that section navigation creates no assessment events.
- Inspected [multimeter teaching](MultimeterTeaching.png), [tool controls](WorkshopToolControls.png), and [assessment review](TrainingShellAssessment.png) screenshots. The supplied model faces the viewer, fits its slot and shows a blank display; the active task section uses the existing amber style.
- Recomputed SHA-256 for all six audited source models: every hash matched. No pending `circuitrain*.request` files remained after validation.

The initial EditMode run was interrupted by a separately requested Play Mode smoke before it wrote final results. That run is not counted as a pass. The final 99-case report above is a complete rerun; smoke now checks the validation-running flag and waits. The final smoke ran afterward.

## Remaining work

The supplied screwdriver meshes, pliers and diagonal cutters do not provide the exact remaining GDD tool roles. They were not silently substituted. The insulated-screwdriver, lineman's-pliers and wire-stripper slots still use the existing illustrations. See [asset requirements and repeatable pipeline](../../Tools/ToolPipeline/README.md). Their matching source models and provenance remain required for final artwork.

The first mission still needs finished hand presentation, tutor/demo polish, physical controller usability, phone/Cardboard rendering and lifecycle checks, Android IL2CPP/storage/sharing validation, target-device performance and the required content/rubric/source approvals. Synthetic input and Editor screenshots do not satisfy those gates. The multimeter source license also remains unresolved.

The first-location continuation route remains Tool Safety Check, Tool Use and Maintenance, Madame Short, Symbol Identification, Diagram Interpretation, Schematic Sketch and Phantom Phase. These are catalog entries only today. Keep completion claims separate for implementation, artwork, device acceptance and participant approval.
