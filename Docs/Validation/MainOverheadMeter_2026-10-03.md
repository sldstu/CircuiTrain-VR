# Main overhead selection and permanent detector leads

Owner refinement dated 2026-10-03, implemented in the saved production `Assets/_CircuiTrain/Scenes/Main.unity`.

## Changes

- Tool identification displays the four supplied tool bodies in a fixed row, 0.52 m apart, under an overhead camera. Arrows, D-pad and left joystick cycle tools; gold highlights the current choice. Enter/A or the separate Confirm button commits a choice. Backspace/B clears the last choice. Neither selecting nor dragging grants evidence or moves the tool.
- One short job purpose replaces the four paper cards and assignment outlines. Disconnected-board inspection and contextual STOP/review/report retain existing durable action meanings and the `hub-tools-01.2` evaluator. Tool-operation tutorials still require actual player manipulation.
- The bench is 2.15 m wide, 1.20 m deep and 0.94 m high, with 0.70 m rear wall clearance. Tool bodies are approximately 0.29 m long. The lamp's tool row and two terminal positions are spread farther apart.
- The detector retains its supplied model/textures and now has a serialized `MeterTestLeads` assembly: black COM and red V/ohm sockets, cables and probes. Exercises move the same probes; the wires remain connected and the assembly stays visible at rest and after completion. A complete reusable visual prefab is saved as `Multimeter_WithLeads.prefab`. [Accessory provenance](../../Assets/_CircuiTrain/Art/Tools/Multimeter/PermanentLeads.md).
- Existing Kenney CC0 `UiSoundKit` clips provide selection, confirmation, rejected-action, grip/release and switch feedback. Repeated completion cues within 70 ms are suppressed. No new audio download or package is required.

## Verification

The Editor layout pipeline backed up Main before saving. `Temp/circuitrain-main-bench-polish.txt` records the measured dimensions, wall clearance and prefab publication. Standalone compilation passed all four Unity-derived assemblies; existing deprecated-API warnings remain.

Final actual Main Play Mode verification **passed** at `2026-10-03T08:12:06.5975195Z`, recorded in [the complete walkthrough log](TrainingShellPlayMode.txt). It used real Input System frames and the production account/session/provider route, covering all four tutorials, overhead selection, unchanged positions, selection without evidence, mouse inspection, keyboard Enter, joystick/A, B correction, STOP/report, result history/refresher and all seven lamp operations. It also verified persistent cables and their socket endpoints, assigned SFX clips, one active audio listener, an outline that encloses each selected tool and clear detector/battery spacing. Pause/controller resume, early-switch rejection, partial abandonment and exact repeated instructor transfer passed.

The saved layout/prefab was republished at `2026-10-03T08:08:47.5663623Z` after final visual fixes. Earlier intermediate runs exposed an inspection target/camera-transition issue and an offset outline; subsequent verification includes those corrections. Captured actual Main images were inspected:

- [Overhead identification](MainOverheadToolSelection.png)
- [Detector operating beside the battery](MainLampOperation6.png)
- [Permanent leads after completion](MainLampLit.png)

The previous 198/198 EditMode run on 2026-10-01 remains the core baseline. No evaluator, persistence schema or assessment gate was changed by this presentation refinement. This note does not claim new hardware testing or listening on physical headphones/speakers. Final technical art, hands, electrical/curriculum review and phone/Cardboard/controller acceptance remain separate work.
