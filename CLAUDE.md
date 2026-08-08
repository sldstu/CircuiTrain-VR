# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project state

CircuiTrain-VR is a Unity project currently at the **URP Empty Template** starting point (see `Assets/Readme.asset`, shown in-editor via `Assets/TutorialInfo/Scripts/Readme.cs`). There is no gameplay code, no custom asmdef, and no test suite yet — `Assets/Editor/HubForceResolve.cs` is a one-shot bootstrap script that force-resolves packages on first Editor load and deletes itself and the (now empty) `Assets/Editor` folder afterward; don't rely on it being present.

The project name and "VR" in the repo name indicate the intended direction (a circuit-training VR app), but no XR packages (XR Plugin Management, XR Interaction Toolkit, OpenXR) are installed yet — only the base `com.unity.modules.vr`/`com.unity.modules.xr` platform modules are present in `Packages/manifest.json`. Confirm current package state in `Packages/manifest.json` before assuming XR interaction APIs are available.

## Environment

- Unity **6000.4.11f1** (Unity 6). Open the project with this exact Editor version via Unity Hub — check `ProjectSettings/ProjectVersion.txt` if unsure.
- Render pipeline: **Universal Render Pipeline (URP)** 17.4.0. Two render pipeline asset pairs exist under `Assets/Settings/`: `PC_RPAsset`/`PC_Renderer` and `Mobile_RPAsset`/`Mobile_Renderer`, for desktop vs. mobile/quest-class targets.
- Input: **new Input System** package (`com.unity.inputsystem`), with default actions defined in `Assets/InputSystem_Actions.inputactions`.
- Solution file is `CircuiTrain-VR.slnx` (the modern slnx format, not `.sln`). VS Code is configured (`.vscode/`) with `dotnet.defaultSolution` pointing at it.

## Working with this repo

- There is no CLI build/lint/test pipeline yet (`com.unity.test-framework` is a dependency, but no test assemblies exist under `Assets`). Editor-driven workflows (Play mode, Test Runner window) are the only way to validate changes today.
- Standard Unity project layout: `Assets/` (project content), `Packages/manifest.json` (package dependencies), `ProjectSettings/` (serialized Editor/project settings, checked into git and required — don't ignore or hand-edit carelessly).
- `.gitattributes` applies standard Unity YAML/LFS handling for `.unity`, `.prefab`, `.asset`, `.mat`, and binary asset types — respect existing filters rather than adding ad hoc ones.
- When adding gameplay/editor code, follow standard Unity conventions (this project has none of its own yet to override): scripts under `Assets/Scripts/` (create if needed), editor-only scripts under an `Editor/` subfolder, and asmdefs once the codebase grows beyond a handful of scripts.
