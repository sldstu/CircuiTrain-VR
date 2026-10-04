# HUB-TOOLS-01 preparation evidence

Internal development implementation, 2026-09-14. Scope: the existing desktop teaching and targeted refresher workflow. This does not approve content, add later missions or implement the Qualification Refresher.

## Recorded behavior

- Orientation and teaching completion, each displayed demonstration, guided teaching choices, refresher starts, purpose/new-job/safety practice, refresher completion, retry permission granted/consumed and automatic refresher requirements are separate unscored `LearningRecord` events.
- Events retain stable IDs, learner/Transfer/installation IDs, per-learner source order, UTC, mission/content version, activity, target and outcome. Requirement/consumption events reference the valid attempt that caused them. A requirement may follow a passing attempt when the mission average remains below 60.
- Completion evidence and its profile/grant write share a SQLite transaction. The successful teaching choice also shares the transaction with the lesson advance. An interrupted assessed retry preserves permission; a valid assessed retry consumes it. Preparation never rewrites saved scores.
- Learner and instructor history expose preparation through an expandable unscored activity list. Import preview reports new, unchanged and conflicting preparation records separately from attempts and result reviews.

## Storage and compatibility

- Database schema 3 adds append-only `LearningEvidence`. A schema-1/2 upgrade observes existing local orientation/teaching completion and retry/requirement state as explicit `legacy-*` records with `legacy-unknown` content version. Their timestamps are migration observation times; original completion times are unknown. Existing flags, attempts and raw practice rows remain intact. Migration runs once within the schema transaction.
- New `.ctrain` packages use schema 3 and require a learning array. Schema-1/2 files remain accepted with an explicit notice that structured preparation is absent. They do not create completion evidence or delete later events. Older builds need updating to read schema-3 databases/packages.
- Imports validate owner/source identities, supported activities/versions, event IDs/order, timestamps, outcomes and attempt references before assignment. Existing conflicting IDs/sequences and events attached to conflicting parent attempts are quarantined. Assignment, attempts, reviews, learning and import ledger commit together.
- Imported learning is instructor evidence only; it never updates local profiles or grants retry permission. Queries scope local activity by learner plus installation and instructor activity by the assigned Transfer ID.

## Remaining limits

- Existing demonstrations remain text panels, not authored 3D actions. New evidence describes those current interactions.
- Legacy generic practice rows cannot reliably identify teaching versus refresher context. They remain preserved; the app does not infer missing historical demonstrations or completion dates from them.
- Refresher station position remains transient. Restarting an unfinished refresher starts its stations again, with the earlier start/practice records retained and no completion/grant issued. Durable station resume, instructor-assigned refreshers, richer per-answer response detail, and the later Qualification Refresher remain work.
- The raw legacy practice array remains in exports for compatibility with existing storage. It overlaps new contextual choice events; analytics must not add both arrays as independent activities.
- Main-shell migration, Android IL2CPP/Cardboard/controller testing and expert content approval remain separate gates. The older circuit harness's two unresolved failures are outside this training suite.

## Validation

The retained XML inspected on 2026-09-15 showed 73/73 EditMode tests passed, finishing `2026-09-14 15:45:53Z`; a fresh 73/73 baseline rerun also passed on 2026-09-15 before the tool-presentation work. The saved learner screenshot records earlier UI work, but this update does not invent missing detailed Play Mode evidence. Latest expanded-suite status is in [tool presentation verification](ToolPresentation_2026-09-15.md).
