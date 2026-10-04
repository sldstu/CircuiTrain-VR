# Result-review history verification — 2026-09-14

Scope: GDD 0.8 Sections 16, 31, 33 and 36; HUB-TOOLS-01 internal desktop prototype. The instructor can now receive and inspect which result hints, evidence views and explanations a learner chose to open. No assessment arithmetic or content approval changed.

## Implementation

`ReviewRecord` stores a stable event ID, saved attempt ID, feedback-rule ID, disclosure level, original UTC timestamp, per-attempt sequence, content version and feedback version. The immutable attempt owns the actual feedback text and learner/source identity. Review choices do not award or subtract points. A repeated callback with the same supplied event ID is idempotent; a different payload under that ID is rejected. Deliberate later requests receive new event IDs.

`TrainingRepository` migrates schema 0/1 to schema 2 in its schema transaction. `CoachingReviews` has unique event IDs and attempt/sequence pairs plus an attempt foreign key. Migration interprets the existing `rule:level:UTC` rows, retains IDs/timestamps, derives per-attempt order from original row order, validates against the saved feedback and preserves all original `ReviewEvents` rows. If a legacy row cannot be interpreted, initialization fails and rolls back without deleting data. The existing database path is retained.

Exports now explicitly declare `.ctrain` schema 2 and include a required `reviews` array. Attempt, practice, review and export-ledger reads/writes use one transaction. Only reviews attached to the selected local learner's attempts are included. Existing checksum, size and attempt validation remain; the 500,000-event cap now counts attempt events, practice and reviews together. Parsed parent attempts/checksums are reused during review validation.

The importer accepts schema-1 files with no reviews and labels the missing coverage in preview. New schema-2 files and upgraded databases require the updated app; older builds will reject them. An older import cannot remove reviews received later. Duplicate reviews are unchanged; differing event IDs under the same sequence, changed same-ID reviews and reviews dependent on a conflicting attempt are quarantined. Assignment, attempts, reviews and ledger commit or roll back together.

The existing UI provider interface now exposes instructor review queries. The preview and import result display review counts, and the student view lists choices alongside the frozen attempt evidence. Queries require the instructor role and selected roster association. Learner logging rejects another profile's saved result.

## Tests

Unity **6000.4.11f1**, Editor Test Runner: [TrainingTests.xml](TrainingTests.xml), **52 passed / 0 failed**, latest report start 2026-09-14 15:18:48 UTC, end 15:19:07 UTC. The prior 34 cases remain passing. Added cases cover:

- Durable, ordered review logging, callback deduplication, ownership and unchanged attempt JSON.
- Legacy review migration, repeat startup, and rollback of malformed legacy data.
- Cross-installation import of later review choices after the parent attempt was already received; reimport of old/new exports; roster isolation and instructor login enforcement.
- Missing parent/schema/review fields, unsupported feedback rule/version, invalid disclosure/time and duplicate review IDs/sequences.
- Same-ID conflicts, same-sequence conflicts and conflicting parent attempts, including idempotent quarantine.
- A real SQLite trigger-induced review insertion failure proving rollback of roster assignment, inserted attempts and import ledger, followed by a successful retry.
- Schema-1 import without fabricated reviews, followed by schema-2 enrichment and another legacy import that leaves reviews intact.

The initial new test run found nine assertions expecting null where Unity returns an empty serialized roster string. Those assertions were corrected to verify the actual unassigned state; no import rejection or rollback rule was weakened.

## Play Mode smoke check

Opened the saved `HubToolsSlice.unity` scene, using the real provider/database and invoking actual UI button callbacks through Unity MCP. The existing internal test profile retained all three attempts; three earlier review choices migrated successfully. Opened a saved failed result, requested a hint and explanation and compared its complete serialized result before/after: unchanged. The UI export contained schema 2, three attempts and five reviews, excluding the learner alias.

Temporary Instructor Mode previewed and assigned that file to the existing synthetic `SMOKE-STUDENT` roster record. Preview showed three unchanged attempts and five unchanged reviews on this same installation. The student view showed the review choices; importing again retained exactly five. Selecting the older schema-1 export displayed the missing-review-history notice. The temporary test credential was removed, Play Mode stopped and the original Main scene restored without saving scene edits.

Screenshots: [transfer preview](ReviewHistory-Preview.png), [instructor review history](ReviewHistory-Instructor.png). Separate-installation insertion and exact review equality are verified by the EditMode tests; the UI smoke used one installation. This is callback-driven Editor smoke validation, not physical controller, Android, IL2CPP or Cardboard acceptance.

## Still unfinished

Full teaching/refresher assignment/completion transfer, broader feedback authoring, Main-shell migration, 3D demonstrations, remaining missions, Android file integration and device testing remain open. The existing bonding and aggregate-load rule gaps are unaffected. No participant or electrical-compliance approval is claimed.
