# CircuiTrain Adaptive Feedback Content Specification

Version 0.1  
Status Draft authoring specification  
Last updated 2026-09-13

Implementation evidence updated 2026-09-14: HUB-TOOLS-01 result hint/evidence/explanation choices now persist and transfer with the frozen attempt's content/feedback version. See [review-history verification](Validation/ReviewHistory_2026-09-14.md). This implements disclosure-event evidence for the internal slice; it does not approve the draft feedback catalog or complete teaching/refresher transfer.

## Purpose

This file is the authoring workbook for the Branching Feedback System described in [GDD Section 36](CircuiTrain_GDD.md#36-adaptive-feedback-and-reflective-coaching). The GDD defines the player experience; this file is where Astra and the content team can add one feedback rule per mistake, gate or rubric family without making the GDD unreadably large.

## Player disclosure contract

The first result state shows only score, outcome, one evidence-based sentence and one reflection question. It does not show the complete answer. The learner chooses whether to request a small hint, view evidence, review a lesson or retry. Full correction appears only after that choice.

Never subtract points merely because a learner opens a hint after the attempt is finalized. If a mission uses a hint policy during the attempt, record that policy explicitly in the mission version.

## Feedback rule schema

```text
feedbackRuleId
missionId
rubricItemId or safetyGateId
condition
priority
knowledgeTags
completeHeadline
completeBody
practiceHeadline
practiceBody
notYetHeadline
notYetBody
reflectionPrompt
hintText
evidenceText
safeNextAction
voiceCue
refresherId
sourceReferences
contentVersion
approvalStatus
```

## Authoring template

Copy this block for each assessed error or gate:

```text
feedbackRuleId: FB-<MISSION>-<SHORT-NAME>
missionId: <canonical mission ID>
rubricItemId or safetyGateId: <stable ID>
condition: <observable evidence condition>
priority: safety | objective | technical | procedure | task
knowledgeTags: <tag list>
completeHeadline: <short encouragement>
completeBody: <what was demonstrated>
practiceHeadline: <passed, practice recommended>
practiceBody: <supportive gap + one thought question>
notYetHeadline: <not yet competent, supportive>
notYetBody: <corrective direction without blame>
reflectionPrompt: <question before hint>
hintText: <principle/category only, not full answer>
evidenceText: <what the attempt recorded>
safeNextAction: <one concrete practice action>
voiceCue: <short optional spoken suggestion>
refresherId: <targeted refresher or blank>
sourceReferences: <TESDA / PEC citation status>
contentVersion: <version>
approvalStatus: Draft | Citation Required | Reviewed | Approved
```

## Starter examples

### Wrong instrument mode

```text
reflectionPrompt: Before reviewing the result, what does this instrument mode measure?
hintText: Check whether the selected mode matches the quantity you intended to verify.
evidenceText: The selected mode did not match the required measurement for this step.
safeNextAction: Review the instrument-mode lesson, then repeat the check on the practice fixture.
```

### Skipped verification

```text
reflectionPrompt: What must be verified before you request restoration or continue?
hintText: Think about the difference between an indicator and a verified test.
evidenceText: The required verification event was not recorded before the next action.
safeNextAction: Replay the verification station and identify the evidence that confirms the safe state.
```

### Safe but incomplete task

```text
reflectionPrompt: Which remaining connection, test or housekeeping step would make this task complete?
hintText: Compare the final state with the mission objective checklist.
evidenceText: Isolation and PPE behavior were recorded, but one completion objective remained unresolved.
safeNextAction: Review the objective checklist and retry the missing step on the practice fixture.
```

## ADHD-friendly limits

- Show no more than three issue cards on the learner screen.
- Keep the reflection prompt to one sentence.
- Give one next action, not a paragraph of corrections.
- Use `What happened?`, `Give me a hint`, `Review this skill` and `Continue` as the main choices.
- Keep all detailed evidence available to the instructor and history view.

## Approval rule

Technical wording, exact electrical explanations, safety-gate corrections and source references remain Draft or Citation Required until the qualified electrical adviser reviews them. Astra may populate proposed rules and tests, but must not mark them Approved by inference.
