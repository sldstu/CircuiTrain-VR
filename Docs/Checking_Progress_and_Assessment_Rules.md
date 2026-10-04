# CircuiTrain Progress and Assessment Rules

**Purpose:** Short documentation for the project checking.  
**Design authority:** `CircuiTrain_GDD.md` v0.8.  
**Important:** The assessment model is implemented as the project design and core code foundation. Full Unity Play Mode and Android verification are still pending.

## What CircuiTrain has completed so far

- A complete Game Design Document: story, locations, mission route, tutors, tools, scoring, feedback, learner history, instructor review, and offline data transfer.
- A curriculum and rule traceability document connecting planned missions to TESDA Electrical Installation and Maintenance materials and PEC planning references. Exact participant-facing electrical rules still require qualified-adviser approval.
- An adaptive feedback design: supportive summary first, a reflection question before the answer, optional hint/evidence/refresher, and no automatic full-answer spoiler.
- Prepared 3D character and boss assets, including mobile-oriented versions, basic rigs, animation controllers, colliders, Unity prefabs, and an art-review scene.
- Twenty-one owner-supplied environment props organized by location: Hub Workshop, Residential House, School Building, Industrial Factory, and Power Plant. The originals are preserved while mobile optimization and placement review continue.
- The first vertical-slice mission specification: **HUB-TOOLS-01 — Tool Identification and Selection**.

## How scoring works

Every assessed mission has **100 total points** divided into four equal categories.

| Category | Maximum | What it measures |
|---|---:|---|
| Task Completion | 25 | Did the learner complete the required task state? |
| Procedure | 25 | Did the learner use the required safe sequence? |
| Technical Accuracy | 25 | Was the first choice correct, or was it later corrected? |
| Safety | 25 | Did the learner demonstrate and maintain the required safety behavior? |
| **Total** | **100** | Overall mission score |

Each category contains five rubric items worth up to **5 points each**.

### Passing rule

A learner is recorded as **Passed / Competent** only when both conditions are true:

1. The unrounded mission score is **60.0 or higher**, and
2. Every applicable **safety gate** passes.

Examples:

| Earned score | Safety gate result | Final result |
|---:|---|---|
| 59.5 | Passed | Not Yet Competent / Failed |
| 60.0 | Passed | Passed / Competent |
| 85.0 | Failed | Not Yet Competent / Failed — score is still retained |
| 100.0 | Passed | Passed / Competent |

The displayed score may be rounded to one decimal place, but the stored unrounded score decides the result. A score of 59.5 does **not** become a pass.

### What a safety gate does

A safety gate is a mission-specific critical rule. It can override a high numerical score, but it does not erase the learner's earned category scores.

- Example: a learner earns 85 points but fails a required safety gate.
- Final result: **Not Yet Competent / Failed**.
- The record still shows the earned 85 points, the failed gate, evidence, and the recommended refresher.

For **HUB-TOOLS-01**, incorrect quiz or tool-selection answers are coaching and scoring mistakes, not automatic safety-gate failures. An unexpected live simulation state is treated as a technical interruption, not a fabricated learner failure.

## Partial-credit rules

- **Task items:** 5 points when the required final task state is correct; otherwise 0. A corrected final task can earn full task-completion credit.
- **Procedure items:** 5 points for the correct sequence the first time; 2.5 points only when an explicitly repeatable step is correctly redone after a sequence correction; otherwise 0.
- **Accuracy items:** 5 points for the correct first confirmed choice; 2.5 points when corrected later in the same attempt; otherwise 0.
- **Safety items:** 5 points only when the safety behavior is observed and maintained; otherwise 0.
- **Hints:** requesting a hint costs no points, but it cannot erase a previously recorded wrong action.

## Attempt history, retries, and refreshers

- Every valid attempt keeps its score, category totals, item evidence, feedback, and result.
- The learner sees their score history, mission average, pass rate, and overall average.
- The instructor can import a learner's exported offline record only after the learner has agreed to be assigned to that instructor's local roster.
- A targeted **unscored refresher** is required after either:
  - two consecutive valid failed attempts in the same mission, or
  - at least three valid attempts with a mission average below 60.
- The refresher revisits only weak skills, then asks the learner to apply them to a new practice task before another scored attempt.
- A technical interruption is marked **Invalid** and does not lower averages, pass rates, or count as a failure.

## First mission example: HUB-TOOLS-01

The learner is taught by **Manong Ohmar** in the Hub Tool Workshop.

1. Learn the purpose and limitation of four tools: insulated screwdriver, voltage-testing instrument, lineman's pliers, and wire stripper.
2. Complete guided, unscored practice with retry-friendly explanations.
3. Confirm readiness for the assessed activity.
4. Match tools to four independent job cards.
5. Complete safety/limits questions, review the tray, and submit.
6. Receive a short result, optional reflective feedback, and a saved history record.

The training board remains disconnected; this first mission does not require energizing an electrical installation.

## Next development target

Finish and verify the complete playable **HUB-TOOLS-01** vertical slice in Unity: workshop blockout, teaching dialogue, desktop/controller input, scoring, saved records, learner export, instructor import, restart recovery, and automated tests.
