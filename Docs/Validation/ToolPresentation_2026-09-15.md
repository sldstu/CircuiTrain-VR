# HUB-TOOLS-01: visible teaching checkpoint

Scope: **one mission, one location — HUB-TOOLS-01 in the Hub Workshop**. Internal development only. GDD sections 8, 29.1, 30.1, 32.3 and 34 govern this work. No later mission was enabled.

## Completed

- `HubToolPresentation` renders four distinguishable primitive tool models and four numbered job slots in a fixed desktop side viewport. It uses URP materials, no imported/generated assets, no colliders, no forced player-camera motion and no energized simulation or fabricated instrument reading.
- Teaching shows one tool at a time. The demonstration reads/chooses/places/reviews over eight seconds. Replay, pause and a text-equivalent skip lead to separate learner practice; the animation never submits an assessed action or marks practice complete.
- During assessment, purpose instructions and demo highlighting are hidden. The presentation reads `IHubTrainingSession` to show selection, exact confirmed placement (even wrong), return and pause. The existing workflow/provider owns every command and the existing evaluator remains the only scoring authority.
- Added explicit cleanup for test/editor use and runtime destruction. No original GLBs, saved scenes, scoring rules, database schema or package configuration were rewritten by this change.

## Tested

- Unity 6000.4.11f1 imported and compiled the new code. A separate compiler check also built the core, runtime and test assemblies using Unity's generated response files; it is not counted as test execution.
- Baseline rerun: 73/73 passed on 2026-09-15. Expanded run: 84/85, detecting one Editor display-cleanup failure. After correction: **85/85 passed**, report ending `2026-09-15 10:56:51Z`. See `TrainingTests.xml` for the latest rerun timestamp.
- Twelve added cases cover timeline boundaries/clamping, pause/replay, invalid time, all four demonstrations without assessed evidence or auto-completion, exact wrong placement and return, paused action rejection, hidden purpose during assessment, visibility/cleanup and URP/non-colliding geometry.
- Play Mode UI: created `DEMO-TOOLS-20260915`, completed orientation, observed the screwdriver move from tray to job slot, selected My turn, intentionally chose pliers, received a supportive retry, chose screwdriver and advanced to lesson 2. This produced preparation evidence, not a scored attempt. Retained the explicitly named internal profile for review.
- [Observed Play Mode screen](ToolPresentation-PlayMode-20260915.png). After this capture the focus marker was moved below the tool so it would not visually resemble an extra handle. The snapshot is not final art.

## Still unfinished

- This is a **desktop instructional display**, not the actual VR workstation, a final modeled tool set or a complete mission acceptance claim. Tool shapes are illustrative and enlarged for readability; instrument technique/rating and precise physical dimensions are not taught here.
- In-world selection/placement targets, Ohmar Idle/Talk/Acknowledge, first-person hands, optimized supplied workshop props and Main-shell migration still need integration.
- No physical-controller-only, Android IL2CPP, Cardboard, gyro, device-performance or participant-approval result is claimed. The two older circuit-validation gaps remain outside this test suite.
- Instruction/rubric versions remain unchanged; the new motion visualizes the same existing choose/place text. A frozen research build still needs an explicit presentation revision/build manifest and reviewed electrical content.

## Exact next step

Build the **same first mission's workstation interaction** through the existing session interface, connect Ohmar, and rerun the learner-to-instructor acceptance route. Do not start another mission or location yet.
