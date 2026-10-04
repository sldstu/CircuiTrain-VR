# HUB-TOOLS-01 interactive workshop checkpoint

Internal blockout implementation; final Editor/Play Mode validation remains incomplete. No participant or electrical approval is claimed.

## What changed

`HubToolsWorkshop.unity` is a separate scene using the existing `ProductionTrainingProvider` and `IHubTrainingSession`. Its builder refuses to overwrite an existing scene. The older HubToolsSlice display remains available; Main-shell migration is still outstanding.

`HubWorkstationCommands` routes deliberate actions through the session. Reading a job chooses a destination without filling it. Choosing a tool, inspecting its label and confirming placement remain distinct observations. Focus and demonstration do not create assessed evidence. Corrections preserve the earlier wrong placement. The session owns the selected job across both world and flat controls; new attempts reset it.

`HubWorkshopInteraction` adds ten broad hitboxes: four moving tool targets, four fixed job labels, board inspection and tray review. Hitboxes follow displayed tools and are disabled during noninteractive phases, pause and pending saves. Controller focus clears UI selection; leaving that mode restores task controls. Workstation commands use named Input System actions, with no XR or tracked-controller assumption.

Ohmar uses the existing reviewed prefab and controller. Teaching enables Talk; a successful guided choice triggers Acknowledge; assessment uses Idle. These placeholder animations need a visual review. Original GLBs, character materials and animation assets were not modified.

## Controls

| Action | Desktop | Gamepad |
|---|---|---|
| Enter/leave workstation navigation | F2, or task-panel button | Left shoulder |
| Focus previous/next target | Left/right arrows | D-pad left/right |
| Choose tool/read job or board/review tray | Click target; Enter in workstation mode | South face button |
| Inspect focused tool label | Right click; I in workstation mode | North face button |
| Confirm held tool in the last-read job | P in workstation mode; existing task-panel button | Right trigger |
| Return selected job's tool | Delete in workstation mode; task-panel button | Left trigger |
| Pause/resume assessment | Escape | Start/back/east via existing TrainingBack |

Reading a job through the task panel updates the same destination used by workstation placement. A hover never counts as reading or inspection. Completing safety answers, submission and history remain in the task panel.

## Evidence and limits

- Unity 6000.4.11f1 generated the serialized workshop scene and passed **93/93 EditMode tests** at `2026-09-19 13:19:09Z`. See `TrainingTests.xml`. The eight added cases covered practice/assessment boundaries, explicit placement, correction, paused actions, invalid target indices, restart and instructor import/deduplication.
- The subsequent shared-job fix plus shared-control and runtime-hitbox tests bring the authored suite to **95 cases**. That final suite has **not run** in Unity yet.
- The current core, runtime, test and Editor assemblies were compiled using `Tools/Validate_Training_Compilation.ps1` and Unity's compiler/reference files. This is compilation evidence, not Test Runner or Play Mode evidence.
- `WorkshopPlayModeValidation` supplies an opt-in menu check that creates a labeled internal learner, invokes actual workflow buttons, injects virtual mouse/gamepad input over real frames, checks teaching and assessment, exercises pause, saves a result and compares duplicate instructor imports. It has been compiled but **not executed**. Its screenshots/report do not yet exist.
- Standard UnityMCP discovery found no Editor instances. A temporary attempt to start the local bridge did not restore connectivity; direct handshakes timed out, including outside the sandbox. The Editor process reported responding, so it was not force-closed. The temporary bootstrap and queued Play Mode request were removed.
- Physical controller-only operation, final layout/Ohmar animation, hands, Android IL2CPP, Cardboard/gyro, file sharing, performance and expert approvals remain unverified. The package manifest still contains no Cardboard XR plugin.

## Resume verification

1. Open this project in Unity **6000.4.11f1**, resolve any Editor dialog and choose **Assets > Refresh**.
2. Run **CircuiTrain > Training > Run EditMode Validation**. Require the current 95-case suite to pass; inspect the XML timestamp.
3. With one clean saved scene open, run **CircuiTrain > Training > Run Workshop Play Mode Smoke**. It preserves the previous scene, uses an explicitly labeled internal learner and writes `WorkshopPlayMode.txt` plus teaching/assessment/result screenshots under this directory. Check for `PASSED`, then inspect all images.
4. Open `Assets/_CircuiTrain/Scenes/HubToolsWorkshop.unity` and manually verify target readability, wrong choice/return/correction, mouse-to-controller switching, pause, all four safety answers, submit, history and saved retry. Validate Ohmar's framing and state transitions.
5. Complete normal Main-shell/provider integration and remaining first-mission acceptance before enabling HUB-TOOLS-02. Follow the eight-entry Tools/Symbols route to finish the first location.
