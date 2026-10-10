# CircuiTrain mobile character pipeline

Ohmar's October 5 close-view revision is a separate, owner-requested exception to the initial budget below. Run `build_ohmar_detail.py -- --project <root>` with Blender's background Python runner to produce the 18K/6K/2.8K skinned derivative and 2K maps in his `Detailed` folder. It reuses this pipeline's body-rig functions without publishing over the original Mobile files. In a saved Main, **CircuiTrain > Training > Polish Main Mentor and Walls** assigns the new meshes to the existing skeleton/prefab, keeps the controller and camera poses, applies 1K Android texture overrides and adds procedural plaster textures. Its file-request equivalent is `Temp/circuitrain-main-presentation.request`. Target-phone profiling is still required; the rest of this pipeline retains its initial character budget.

Run these scripts with Blender 5.1.2. The repository's source GLBs are never overwritten.
Example from the repository root in PowerShell:

```powershell
$blender = 'C:\Program Files\Blender Foundation\Blender 5.1\blender.exe'
$project = (Get-Location).Path
& $blender --background --factory-startup --threads 6 --python Tools/CharacterPipeline/optimize_models.py -- --project $project
& $blender --background --factory-startup --threads 6 --python Tools/CharacterPipeline/rebake_bosses.py -- $project revvy lord_overload madame_short archibald_the_arc the_phantom_phase
& $blender --background --factory-startup --threads 4 --python Tools/CharacterPipeline/rig_models.py -- --project $project
& $blender --background --factory-startup --threads 4 --python Tools/CharacterPipeline/build_player_hands.py -- $project
& $blender --background --factory-startup --threads 6 --python Tools/CharacterPipeline/render_review.py -- $project rigged --pose
```

In Unity 6000.4.11f1, use **CircuiTrain > Assets > Build Mobile Character and Boss Prefabs**.
Save an untitled interactive scene before running the builder. Existing gameplay scenes are not rebuilt.
The same entry point can be run with `-executeMethod CircuiTrain.EditorTools.CharacterAssetPipeline.BuildAll` in a closed project.
It rebuilds only the mobile character/boss prefabs and their dedicated art-review scene.
Existing Animator controllers are retained so later animation-authoring edits survive a rebuild.
Do not edit generated FBXs directly; change the Blender scripts/profile coordinates or edit the retained rigged Blender files, then export.

## Outputs

- Original supplied GLBs: their existing `Assets/_CircuiTrain/Art/Characters` and `Art/Bosses` folders.
- Mobile FBX, PNG textures, URP materials, animation controllers: the `Mobile` child folder of each source.
- Editable optimized meshes and body rigs: `SourceArt/CharactersAndBosses/<id>` (outside Unity's asset importer).
- NPC and boss prefabs: `Assets/_CircuiTrain/Prefabs/Characters` and `Prefabs/Bosses`.
- Full player-body reference: `Prefabs/Characters/Reference/main_character.prefab`. Do not use this in gameplay.
- First-person forearms/hands: `Prefabs/Characters/main_character_Hands.prefab`.
- Review scene: `Assets/_CircuiTrain/Scenes/ArtReview/CharacterAndBossReview.unity` (not added to build settings).
- Measured geometry, provenance hashes, weight and Unity animation checks: `Docs/AssetReports`.

## Rendering and animation choices

The main LOD aims below 2,800 triangles, with smaller distance LODs. Original UV seams are spatially welded before reduction. Bosses with many disconnected wire details use voxel reconstruction and selected-to-active baking to avoid triangle fragments. This necessarily simplifies small floating details; it does not preserve every strand of the two-million-triangle source.

Textures are 1K or smaller (Aling Kuryenta's source is already 512). The Unity mask packs metallic in R, occlusion in G, and smoothness in A. Normal maps are imported as normal maps. Android overrides use ASTC 6x6 for color/masks and ASTC 4x4 for normals, with mipmaps. ORM images support Blender editing and are not referenced by runtime materials.

Rigs have 20 bones for figures with legs, or 15 for floating bosses, with at most four normalized influences per vertex. These are **Generic body rigs**, not facial/lip-sync rigs, finger-control rigs, or certified Humanoid retargeting Avatars. The supplied pose is preserved. Heat weights are used, with normalized distance weights only for any unweighted vertices (recorded in reports).

- Human characters: Idle (loop), Talk (loop), Acknowledge (one shot).
- Bosses: Idle (loop), React (one shot), Resolved (one shot).
- Controllers expose the corresponding Talk bool and one-shot triggers. Root motion is disabled.
- Hand bones have LeftToolSocket/RightToolSocket children. Hands-only meshes use the player body's bone naming, but controller-driven tool interaction and tracked hand placement are separate gameplay integration work.
- LOD transitions use hard switches to avoid dither/overdraw cost. Colliders are simple triggers on NPCs/bosses. Character meshes are not mesh colliders.

## Verification and remaining acceptance

The 2026-09-11 asset-only Unity check passed all 13 assets and generated the review scene. See [Asset Register](../../Docs/Asset_Register.md) for measurements, evidence and the isolated validation setup's limitations. Run `& Tools/CharacterPipeline/verify_published.ps1` from PowerShell to check published asset GUIDs, controller clip assignments and original source hashes. Do not interpret this as a full-game Play Mode or Android test.

The builder rejects missing rigs/clips, meshes above the GDD's 3,000-triangle ceiling, invalid imported weights, and animations that fail to deform the mesh. It bakes animation samples to compare actual vertex displacement. This checks import and basic deformation, not production choreography.

Inspect the contact sheets and review scene, especially wrists, elbows, clothing and delicate boss parts. Final animation polish, facial expression/lip sync, individual finger articulation, scene wiring and target-phone performance/thermal measurements are separate acceptance tasks. No phone FPS result is implied by an editor check. Keep the full-resolution GLBs unreferenced by production prefabs and outside Resources.

Source attribution: user-supplied Tripo exports. Source hashes are recorded; original Tripo task IDs, generation dates, prompts and license evidence were not included in the GLBs and remain owner-provided metadata.

Intermediate contact sheets, automatic `.blend1` backups and the redundant high-poly audit scene have been moved to the git-ignored `Temp/CharacterPipelineBackups` folder; only current pose previews remain in the reports folder. Unity/Blender process logs live in `Logs/CharacterPipeline`. These temporary files are recoverable until Unity or the owner clears Temp; original GLBs and editable optimized/rigged Blender files are retained outside it.
