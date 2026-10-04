# Mission 1 tutorial: workstation rehearsal

Scope: HUB-TOOLS-01, through the existing Main production UI. Internal development content; this does not complete the first location or grant participant approval.

## Baseline inspected

The September 20 implementation already contains the production Main provider migration, four tool introductions, assessment, saved results, failure/retry/refresher handling, history and instructor transfer. Its completed Unity report is 99/99 EditMode passes plus the Main Play Mode smoke. Those reports predate this change.

The missing functional tutorial step was applying the controls before scoring: guided tool practice advanced on selection alone. Placement, return/replacement, final review and safety responses were first exercised in the independent check.

## Implementation

- Added a thirteen-step unscored rehearsal after the four tool introductions: inspect board, read job, inspect label, select, place, return, select again, replace, four guided safety decisions and review.
- The learner uses the existing session commands, flat task buttons and world/controller targets. Incorrect or out-of-order actions receive a retry; they cannot advance the step or create a scored attempt.
- Accepted steps, retries, exact submitted commands and completion are recorded in the existing learning-evidence store under `hub-tools-01.rehearsal-1`. The completion event and final step commit in one transaction.
- Reopening a profile restores the rehearsal step, selected job, held tool and placed tool from saved local evidence. Existing orientation, tool lessons and immutable assessment history are retained. A previously taught learner without this version's rehearsal completes it before the next scored run.
- The repository guards scored start as well as the screen/session. A new assessment starts with empty placements and no practice events.
- Instructor exports/imports retain versioned rehearsal evidence and duplicate-import behavior. Importing another installation's evidence cannot grant local practice completion. Older supported transfers remain readable; older app versions will reject the new learning-content version and need updating to import it.
- The tutor accompanies rehearsal instructions, and the presentation shows saved placement/return state. The full player body is not introduced; final hands and tool assets remain outstanding.

No scoring item, threshold, electrical limit, quiz safety gate, fixture energization behavior or database schema version changed. This implements the existing GDD learning-before-assessment requirement (Sections 8, 26.3, 27.2, 28.1 and 29.1); the wording remains draft internal content.

## Verification

- Owner approved backing up and saving the open Main scene. Its previous on-disk state is retained at `Temp/TrainingBackups/Main-before-validation-20260921-031321-836165279c2442c8836716da3fa1381d.unity`. The unsaved Editor changes were saved, not discarded.
- Unity **6000.4.11f1** compiled the source. **111/111 EditMode tests passed**, ending `2026-09-21 03:15:01Z`; see [Test Runner report](TrainingTests.xml). The twelve additional cases cover skipped/wrong actions, five restart positions, transaction rollback/retry, instructor transfer and four malformed-transfer cases.
- The updated [Main Play Mode smoke](TrainingShellPlayMode.txt) **passed** at `2026-09-21T03:15:55.1953227Z`. It exercised the original profile/dashboard/map/briefing path, four tool introductions, mouse/gamepad input, controller inspection/place/return/replacement, incorrect safety practice and correction, all four safety cards, final review, and empty assessed evidence on Ready.
- The same smoke verified pause/input blocking, saved 100-point pass, incomplete failed submission, retained earlier competency, successful retry, history, reopened SQLite evidence and exact three-attempt duplicate import into a separate instructor database.
- Inspected [rehearsal safety](WorkshopRehearsalSafety.png) and [assessment review](TrainingShellAssessment.png) screenshots. The rehearsal instruction, retry message and safety options are readable; the saved practice placement is visible. Assessment retains the existing task sections and explicit review/submit actions.
- Retained labeled internal test learner `WORKSHOP-SMOKE-20260921-031546`. No participant records were used. No `circuitrain*.request` files remained after verification.

This is Editor and synthetic-input evidence. It does not establish physical controller-only usability, phone VR comfort, Android behavior or participant approval. Main was restored after smoke execution. The earlier unsaved-scene validation refusal was resolved by the approved backup/save and is not a remaining blocker.

## First-location continuation

See [first-location status](../First_Location_Status.md) for the ordered route and remaining scope. The tutorial rehearsal has passed its desktop integration checkpoint; continue first-mission acceptance work and the ordered route using these results as the baseline. Cardboard is still absent from the package manifest; physical controller, Android, assets and reviewer acceptance are separate unfinished gates.
