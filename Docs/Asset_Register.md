# CircuiTrain character and boss asset register

## Ohmar close-view revision, 2026-10-05

The owner requested a more detailed mentor in the actual Main workshop. A new derivative uses the unchanged supplied `manong_ohmar.glb` (SHA-256 `32548013ddab2a84cb9f49280e2eaec87a996aacbd2a4dd457ef44b71454c96c`) rather than a replacement character design. Its three skinned LODs contain **17,984 / 5,984 / 2,784 triangles**, retain twenty body bones and Idle/Talk/Acknowledge behavior, and have no invalid normalized skin weights in Blender. Main and the existing Ohmar prefab use these meshes with the original controller, tutor placement and camera poses retained.

New files live under `Art/Characters/manong_ohmar/Detailed`; the existing Mobile derivative and original GLB remain intact. Color and normal maps are 2K on desktop with 1K Android overrides (ASTC 6x6 color, ASTC 4x4 normals). The existing packed surface map remains shared. This is the Ohmar-specific presentation-budget exception recorded in GDD Section 8.1, not a change to every NPC's budget. Phone FPS, memory and thermal acceptance remain unmeasured.

The reproducible script is [build_ohmar_detail.py](../Tools/CharacterPipeline/build_ohmar_detail.py), measured output is [detail report](AssetReports/manong_ohmar_detail.json), and the editable Blender file is `SourceArt/CharactersAndBosses/manong_ohmar/Detailed/ohmar_detailed.blend`. The Main polish helper swaps meshes on the existing skeleton and adds original procedural plaster color/normal maps to the walls. These plaster maps have no external image source. Source-character provenance/licensing limitations below remain unchanged.

## Hub tool continuation, 2026-09-20

Six existing tool source models were audited separately in [tool source audit](AssetReports/Tools/source_audit.json). The multimeter now has a [472-triangle identification derivative](AssetReports/Tools/multimeter_derivative.json), centered at a 20 cm presentation length, with a 1K texture, URP materials and an Android ASTC override. A geometry cover hides the source's painted LCD reading. Main and both tool-development scenes use its prefab through `Training/HubToolVisuals.asset`; [Unity/Play Mode evidence](Validation/FirstMissionAssets_2026-09-20.md) covers integration. This is an identification prop, not an operational test instrument.

The exact insulated-screwdriver, lineman's-pliers and wire-stripper visuals are still required. The audited ordinary screwdriver, combination/slip-joint-style pliers and diagonal cutters were not mapped to those lesson roles. [Tool pipeline](../Tools/ToolPipeline/README.md) lists the gaps and reproducible publishing steps. Original source hashes remain unchanged. Provider is the existing owner repository; source creator/license, final technical review and phone performance remain unresolved. These tool assets are not declared final.

## Character and boss conversion record

Updated 2026-09-11. Status: optimized, basic body-rigged assets for integration review; not final mission acceptance.

The owner's supplied Tripo GLBs remain unchanged in `Assets/_CircuiTrain/Art/Characters` and `Art/Bosses`. Mobile derivatives are in each source's `Mobile` folder. Editable optimized and rigged Blender files are in `SourceArt/CharactersAndBosses`. See the [repeatable pipeline](../Tools/CharacterPipeline/README.md).

## Measured inventory

Triangle counts below are per LOD, not simultaneously rendered totals. All figures have three LODs, a Generic rig, three basic animation clips, and at most four normalized bone influences per vertex.

| Asset ID | Original triangles | LOD0 / LOD1 / LOD2 | Texture edge | Bones | Prefab use |
|---|---:|---|---:|---:|---|
| aling_kuryenta | 1,978,513 | 2,791 / 1,391 / 691 | 512 | 20 | Residential NPC |
| engr_volt | 1,891,385 | 2,791 / 1,591 / 991 | 1,024 | 20 | Power-plant NPC |
| kuya_jouel | 1,963,958 | 2,792 / 1,592 / 992 | 1,024 | 20 | Factory NPC |
| maam_amparo | 1,940,044 | 2,792 / 1,592 / 992 | 1,024 | 20 | School NPC |
| manong_ohmar | 1,965,366 | 2,792 / 1,592 / 992 | 1,024 | 20 | Hub mentor |
| main_character | 1,988,117 | 2,791 / 1,591 / 991 | 1,024 | 20 | Full-body authoring reference only |
| main_character_Hands | Derived from main_character | 2,792 / 1,591 / 991 | Shared player maps | 20 | First-person forearms and hands |
| archibald_the_arc | 1,955,120 | 2,792 / 1,592 / 992 | 1,024 | 20 | Final checkpoint boss |
| lord_overload | 1,875,311 | 2,792 / 1,592 / 992 | 1,024 | 20 | Overload checkpoint boss |
| madame_short | 1,914,123 | 2,792 / 1,592 / 992 | 1,024 | 20 | Short-circuit checkpoint boss |
| revvy | 1,909,728 | 2,792 / 1,592 / 992 | 1,024 | 20 | Reverse-polarity checkpoint boss |
| the_floater | 1,951,297 | 2,792 / 1,592 / 992 | 1,024 | 15 | Missing-ground checkpoint boss |
| the_phantom_phase | 1,965,422 | 2,792 / 1,592 / 992 | 1,024 | 15 | Open-neutral checkpoint boss |

NPCs expose Idle, Talk and Acknowledge. Bosses expose Idle, React and Resolved. These are simple procedural body motions, not authored performance animation. Hands retain the player's body-bone naming and basic clips; they are not a tracked-hand or finger-grasp system.

## Configuration and appearance review

- URP Lit materials use base color, normal and packed metallic/occlusion/smoothness maps. Android texture overrides use ASTC 6x6 for color/masks and ASTC 4x4 for normals, with mipmaps and CPU texture readback disabled.
- Three skinned LODs share one material per character. NPC/boss prefabs have simple trigger capsules and hand attachment sockets; no high-poly mesh collider is used. Hands have no body collider.
- Full-body player prefab lives under `Prefabs/Characters/Reference` and is excluded from the review lineup. Only the hands derivative is intended for player presentation.
- Revvy, Lord Overload, Madame Short, Archibald and The Phantom Phase use voxel reconstruction, new UVs and selected-to-active texture baking. This preserves broad forms while simplifying the disconnected wires that fragmented under direct reduction. Fine wire strands and facial details cannot all survive this triangle budget.
- The Phantom Phase's blueprint-like surfaces use reduced metallic/smoothness values for a matte paper appearance.
- Blender front/back pose contact sheets were visually inspected. [Front preview](AssetReports/rigged_pose_front.png) and [back preview](AssetReports/rigged_pose_back.png) are Blender renders, not Android or Unity screenshots.

## Evidence and acceptance boundary

Source mesh counts, texture dimensions and original rig absence are in [source audit](AssetReports/source_audit.json). Each `<id>_optimization.json` and `<id>_rig.json` records source SHA-256, output paths, geometry counts and weight checks. The [hands report](AssetReports/player_hands.json) records its separate geometry extraction.

On 2026-09-11, all 13 assets passed [Unity import and deformation validation](AssetReports/unity_prefab_validation.json), and the editor process exited successfully. The twelve originals total 23,298,384 triangles; their LOD0 derivatives total 33,501 (99.86% fewer). The separate hands derivative adds 2,792 LOD0 triangles but replaces, rather than accompanies, the full body in gameplay. All thirteen exported FBXs total 11,410,892 bytes; this is not the APK size or runtime memory footprint.

Unity validation used Editor 6000.4.11f1 in an isolated asset-only project. Package Manager startup was failing, so the validation session used `-noUpm` with the project's cached URP Lit shader and include files. The isolated setup emitted missing URP fallback-shader warnings; rendering was not validated. This validates asset import and editor code, not the complete game's package graph, runtime rendering or Android build. No duplicate validation shader was published into the game project.

Generated prefabs, materials, controllers, importer settings and the review scene were published with existing main-project model/texture GUIDs preserved. The [publication verifier](../Tools/CharacterPipeline/verify_published.ps1) checks serialized GUID resolution, three assigned controller clips and unchanged original GLB hashes. It does not resolve FBX subasset file IDs; the Unity import checks are the complementary evidence. Detailed local process logs are in the git-ignored `Logs/CharacterPipeline` folder.

Publication verification passed: 39 serialized files, 884 resolved non-built-in GUID references, three assigned motions in each of 13 controllers, and all 12 original GLB hashes unchanged. All 13 published FBXs match the validated copies byte-for-byte. The review scene is not listed in `EditorBuildSettings.asset`.

The builder checks all three LOD counts, valid Generic Avatars, normalized imported weights, bone/clip counts and actual skinned-vertex movement from sampled animation clips. Passing these checks is not evidence of final animation quality, electrical-content correctness, gameplay integration or phone performance.

Remaining acceptance work:

1. Owner review of the simplified silhouettes and faces in the dedicated art-review scene.
2. Authored mission placement, dialogue/boss animation triggers and controller-driven hand/tool placement.
3. Additional animation only where mission interactions require it: locomotion, fingers, facial expressions and lip sync are not included in this conversion.
4. In-game URP visual checks, desktop Play Mode regression, and Android device performance/thermal testing. The exact study phone and controller remain unselected.
5. Source/license metadata below before declaring assets final under the GDD definition of done.

## Provenance and licensing

For all twelve originals: provider is the owner; generation service is Tripo3D according to the owner. The owner reports a Pro subscription. This is not independent license verification.

Original generation date, Tripo task ID, model version, exact generation prompt and license/terms evidence were not supplied with the exports. These fields remain **owner confirmation required**, rather than inferred from file timestamps or reconstructed from later conversation prompts. Local source hashes identify the exact files used by this conversion.

Art direction follows the approved original CircuiTrain designs with expressive animated-film proportions inspired by DreamWorks and Moana. No source film characters or meshes are included.
