# Astra Development Start Prompt

Copy the prompt below into Astra with the CircuiTrain-VR repository available.

```text
Continue CircuiTrain-VR development using these files as the authorities:

- Docs/CircuiTrain_GDD.md
- Docs/Curriculum_and_Rule_Traceability.md
- Docs/Adaptive_Feedback_Content_Spec.md
- Docs/Asset_Register.md
- AGENTS.md

Target: Unity 6000.4.11f1, URP 17.4.0, Android phone-based VR with phone gyroscope for looking and Bluetooth controller for actions. Keep the desktop keyboard/mouse fallback working. Do not assume a standalone OpenXR headset.

The owner-approved raw environment GLBs are already in:

- Assets/_CircuiTrain/Art/Environment/HubWorkshop
- Assets/_CircuiTrain/Art/Environment/ResidentialHouse
- Assets/_CircuiTrain/Art/Environment/SchoolBuilding
- Assets/_CircuiTrain/Art/Environment/IndustrialFactory
- Assets/_CircuiTrain/Art/Environment/PowerPlant

There are 21 GLB props in those folders. Characters and bosses are already in their existing Art and Prefabs folders. Do not regenerate them and do not overwrite the supplied source files.

First inspect the current repository, Unity packages, scenes, scripts, dirty files and the generated GLBs. Preserve unrelated user changes. Do not assume that a previous status report is still current.

## First milestone: one complete vertical slice

Implement HUB-TOOLS-01 from a fresh learner profile through:

1. Hub workshop blockout using Unity/Blender structural primitives and the existing generated props.
2. Teaching dialogue and demonstration beats.
3. Controller and desktop input flow.
4. Assessed mission start and completion.
5. Four-category scoring: Task, Procedure, Technical Accuracy and Safety, 25 points each.
6. Passing rule: score >= 60 and every applicable safety gate passes.
7. Safety-gate override and saved evidence.
8. Adaptive Branching Feedback System from GDD Section 36:
   - short result summary first
   - reflection question before the answer
   - optional small hint
   - optional evidence view
   - optional lesson/refresher
   - full correction only after learner choice
   - never reveal the complete answer automatically
   - supportive wording; never shame the learner
9. Durable local save and mission history.
10. Learner export file.
11. Instructor import and student-assignment flow.
12. Restart/reload recovery.
13. Tests for pass/fail threshold, safety override, duplicate callbacks, save/reload and export/import.

## Asset pipeline

For each generated GLB:

- Keep the raw file in its location-specific Art/Environment folder.
- Inspect it in Unity and Blender before gameplay placement.
- Normalize scale to 1 Unity unit = 1 meter.
- Create mobile LODs, simple colliders and URP-compatible materials.
- Prefer Blender/Unity primitives for walls, floors, ceilings, doors, windows, trim and repeated structural pieces.
- Create approved prefabs under Assets/_CircuiTrain/Prefabs/Environment/<Location>.
- Record asset ID, source path, prompt/reference path, generation date, source hash, optimization status and approval state.
- Do not use Tripo API generation or spend credits. Use only the assets already provided unless the owner explicitly authorizes a new generation.

## Implementation rules

- Read the GDD before changing gameplay, UI, scoring, progression, input or assets.
- Preserve the existing UI provider interfaces; replace mocks through those interfaces rather than rewriting screens around concrete gameplay components.
- Keep Competent/Not Yet Competent assessment and safety gates.
- Keep practice/tutorial actions separate from scored attempts.
- Make result data immutable and versioned; derive UI and instructor statistics from saved evidence.
- Do not fabricate electrical approvals, PEC citations, test passes, Android performance or hardware results.
- Treat PEC Highlights as planning/explanatory material only; exact participant-facing electrical rules require traceability and qualified adviser review.
- Do not claim the game is ready for participants until the GDD approval and device gates are satisfied.

## Working order after the first slice

After HUB-TOOLS-01 is playable and tested, continue in the GDD Section 27 route order. Implement one complete mission pattern at a time, update the traceability matrix and tests alongside each mission, and prioritize complete functional mission coverage over final environment art.

## Reporting after each work session

Report in short sections:

- Completed
- Tested
- Files changed
- Still proposed
- Blocked or needs owner/adviser decision
- Exact next step

If the task stops because of context or credit limits, leave saved work intact. On the next instruction, inspect the repository and continue from the last completed checkpoint rather than restarting or duplicating files.
```
