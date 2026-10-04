# First-mission tool assets

Source files under `Assets/_CircuiTrain/Prefabs/Tools` are preserved. Run with Blender 5.1 in background mode from the project root:

```powershell
& 'C:/Program Files/Blender Foundation/Blender 5.1/blender.exe' -b --factory-startup --threads 4 --python Tools/ToolPipeline/audit_tools.py -- .
& 'C:/Program Files/Blender Foundation/Blender 5.1/blender.exe' -b --factory-startup --threads 4 --python Tools/ToolPipeline/prepare_multimeter.py -- .
```

The audit writes source hashes, triangle counts, texture dimensions and review renders into `Docs/AssetReports/Tools`. It does not publish every source as a mission tool: visual identity must match the GDD tool role.

The conversion publishes a 20 cm, centered, 472-triangle multimeter FBX and 1K base texture under `Assets/_CircuiTrain/Art/Tools/Multimeter`. An opaque display mesh covers the source's painted reading. This model demonstrates instrument identification only. It has no probes, working mode selector, measurement simulation or safety-verification capability.

After Unity imports and compiles, run **CircuiTrain > Training > Publish Reviewed Tool Visuals**. This creates URP materials, an Android texture override and a collider-free prefab, then binds `Training/HubToolVisuals.asset` to Main, HubToolsWorkshop and HubToolsSlice. The publisher refuses dirty scenes. Rerunning updates its generated multimeter outputs and preserves other visual-set role entries. Back up manual edits to generated outputs before deliberately rerunning it.

`HubToolPresentation` places each visual under the same stable tool transform used by the existing session and hitboxes. The visual must never supply answers, add evidence or operate on electrical equipment. Rendering a wrong assignment must preserve the learner's exact choice.

## Exact missing role models

| GDD role | Inspected repository source | Decision |
|---|---|---|
| Insulated screwdriver | Flat and Phillips screwdriver OBJ files | Ordinary exposed-shank screwdrivers; retain authored illustration until a matching insulated-tool visual is supplied/reviewed. Do not infer an insulation rating from handle color. |
| Voltage-testing instrument | Multimeter.glb | Integrated derivative for purpose identification, with blank display. Source license and final technical review remain open. |
| Lineman's pliers | Pliers OBJ | Combination/slip-joint-style head; not silently relabeled as lineman's pliers. |
| Wire stripper | WireCutter.glb and WireCutter_Simple.glb | Both are diagonal cutters; neither has stripping notches. Do not use for the wire-stripper lesson. |

For each missing model, preserve source/license metadata and create a separately optimized prefab. Target under 500 triangles for a small prop and textures at most 1K. Match the role ID (`screwdriver`, `pliers`, `stripper`) in the visual set only after silhouette, scale, pivot, URP material and target-scene review. A model's appearance never establishes electrical certification.

The source `.glb`/`.obj` hashes in `source_audit.json` provide the reproducibility check. These are internal integration artifacts, not final asset or Android acceptance.
