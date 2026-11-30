# CircuiTrain Game Design Document

Version 0.10

Status Agreed baseline with proposed detailed production specification  
Target Unity 6000.4.11f1 with URP 17.4.0  
Primary platform Android mobile virtual reality  
Last updated 2026-10-08 (Location 1 rebuilt on the 230 V wiring board: four missions, HP-as-score bosses, retry until passed)

## 1 Document purpose

This is the canonical design and implementation reference for CircuiTrain. It consolidates the research manuscript, curriculum mapping, lore bible, mission table, UI architecture, concept art, and current Unity implementation into one file. Development agents must read this document before making gameplay, content, UI, scoring, input, progression, or asset decisions.

When this document conflicts with older planning files, this document wins unless a newer approved decision is recorded here. The revised research manuscript remains authoritative for research methodology and ethics. The TESDA Electrical Installation and Maintenance NC II Training Regulations define the competency basis. A licensed copy of the Philippine Electrical Code Part 1 2017 Edition and licensed electrical-engineer review define the normative electrical rules. The available IIEE PEC 2017 Highlights and Impacts PDF is explanatory and must not be represented as the complete code.

Mission-to-source mappings, rule status, validation evidence, and adviser approval are maintained in [Curriculum and Rule Traceability](Curriculum_and_Rule_Traceability.md). A mission cannot be approved for participant use while a required PEC citation or expert verification in that matrix remains unresolved.

### 1.1 Reading this document as an Astra handoff

The active campaign is now **five locations and sixteen parts**: Location 1 at Ohmar's workshop has four missions (Tool basics, First connection, Madame Short, Madame Short's revenge) because it also teaches the tools; Locations 2-5 have three each (guided introduction, solo job, boss). Six parts are unscored lessons and ten are scored. The owner's October 8 wiring-board decision (Section 9.1) supersedes the earlier battery-trainer route the same day. Section 29 retains its 25 older cards as a historical content library for reuse, not an active mission inventory or prerequisite chain. Player-facing names are normal mission names; research assessment labels never appear in gameplay.

Sections 1-25 retain the previously agreed direction. Sections 26-36 propose the missing implementation details on 2026-09-11 and 2026-09-12: exact teaching and task beats, rubric items, progression edge cases, layouts, interface behavior, data contracts, adaptive feedback and acceptance tests. These additions are design proposals within the agreed scope, not a claim that the owner approved every new line or that the game already implements them. Resolve any conflict in favor of the locked owner decisions in Section 25 until a newer decision is approved and recorded.

Three kinds of completion must remain distinct: **design coverage** means every planned mission has a specification; **implementation completion** means its assets, code and tests work together; **participant approval** additionally requires source citations, qualified electrical review and the research/hardware acceptance gates. The reduced route below is owner-approved scope. Its detailed boss rubrics and runtime conversion remain implementation work; older cards do not establish completion of the new encounters.

Navigation:

- Sections 2-8: product, platform, story and teaching loop.
- Sections 9-13: curriculum, circuit rules, scoring and progression.
- Sections 14-17: learner/instructor flow, UI, offline data and research evidence.
- Sections 18-25: art, asset pipeline, performance, schedule and owner decisions.
- [26 Production design contract](#26-production-design-contract): what is proposed, what is fixed and how to implement safely.
- [27 Campaign and session flow](#27-campaign-and-session-flow): complete critical path and retry state machine.
- [28 Mission authoring and scoring contract](#28-mission-authoring-and-scoring-contract): shared action, rubric, safety and event rules.
- [29 Complete mission specifications](#29-complete-mission-specifications): superseded 25-card content library, retained for reuse and historical traceability.
- [30 Spaces and asset specifications](#30-spaces-and-asset-specifications): blockout dimensions, workstations and content reuse.
- [31 Interface and offline instructor flows](#31-interface-and-offline-instructor-flows): screens, file exchange and errors.
- [32 Narrative and presentation direction](#32-narrative-and-presentation-direction): dialogue, story beats, sound and animation.
- [33 Implementation contracts](#33-implementation-contracts): code migration and data requirements.
- [34 Verification and production gates](#34-verification-and-production-gates): tests, coverage and release conditions.
- [35 Astra execution brief and decision register](#35-astra-execution-brief-and-decision-register): instructions for continuing development.

## 2 Product definition

CircuiTrain is a first-person, mobile VR electrical wiring training game for Electrical Installation and Maintenance learners in the Philippines. It combines competency-based instruction, Filipino environments and characters, gamified mission progression, and immediate electrical safety feedback.

The learner restores electrical safety across five connected locations. Each location teaches selected TESDA EIM NC II competencies. Electrical faults become named boss encounters, but every boss action must remain an educational electrical task rather than unrelated combat.

CircuiTrain supplements laboratory instruction. It does not replace supervised practical work, TESDA assessment, professional licensing, or real electrical safety procedures.

## 3 Design pillars

1. Learn by doing. Every lesson moves from explanation to a physical or decision-based action.
2. Safety is mechanically real. Incorrect wiring changes the circuit model and produces immediate, explainable feedback.
3. Evidence before rewards. Every scored attempt produces a transparent 0-100 score, a Passed or Failed result, category evidence, and safety-gate evidence that the learner and instructor can review.
4. Filipino identity. Characters, language, locations, props, and situations should feel locally observed rather than generically tropical.
5. Mobile VR clarity. Interactions, environments, UI, and assets must remain legible and performant on an Android phone in a stereoscopic viewer.
6. One input abstraction. Desktop controls, phone gyroscope, viewer input, and Bluetooth controller input feed the same gameplay actions.

## 4 Audience and use context

Primary learners are Filipino TVET or senior high school EIM students who know basic electrical theory but have limited live-board practical experience. The research build is intended for a supervised laboratory session.

The application must support repeated safe practice, immediate correction, session logging, and instructor review. Official electrical terms, tool names, symbols, rubric labels, and competency language use technically precise English. Character dialogue uses natural Taglish by default. Subtitles are always available, and content assets must remain structured so Filipino and English variants can be added without rewriting gameplay.

## 5 Platform and controls

### 5.1 Locked platform direction

- Android phone inserted into a Cardboard-compatible stereoscopic VR viewer.
- Phone gyroscope and Cardboard head tracking control looking and aiming.
- A Bluetooth gamepad or controller performs selection, grabbing, tool use, rotation, confirmation, cancellation, and menu navigation.
- Mouse and keyboard remain a development and accessibility fallback, not the research experience.
- The renderer is URP with a mobile profile.
- Learner and instructor functions operate offline on Android phones; no cloud connection is required for the research build.

The intended XR foundation is the Google Cardboard XR Plugin for Unity because the product is phone-based VR, not a standalone OpenXR headset application. The controller must use Unity Input System actions so its exact brand can be assigned later without rewriting gameplay.

### 5.2 Logical actions

This table is the general vocabulary for later mission bindings. The first workshop's current bindings are specified in Section 8.1: left stick/pointer movement, A/left-click Confirm, RT/right-mouse held Grip, clockwise left-stick/arrow screw rotation, D-pad/arrow meter focus and B/Esc tool cancellation. Start pauses the assessment; Esc pauses only when no tool is selected.

| Action | Phone or headset source | Controller source | Desktop fallback |
|---|---|---|---|
| Look and aim | Gyroscope and head tracking | Not required | Mouse |
| Point or focus | Center reticle | Optional right stick | Mouse cursor |
| Select or use | Viewer button when available | Primary face button or trigger | Left click |
| Grab or release | Not applicable | Shoulder, grip, or secondary button | Right click |
| Rotate held item | Head-relative assisted rotation | Right stick or shoulder pair | Mouse wheel or Q and E |
| Change tool | Not applicable | D-pad or face button | R |
| Back or pause | Not applicable | Start or back button | Escape |

### 5.3 No-hardware development rule

Development must not stop while the viewer and controller are unavailable. Every interaction is first implemented against named Input System actions and verified with desktop input. Gyroscope and Cardboard rendering are verified using an Android development build on the available phone. Final controller bindings and comfort validation remain hardware acceptance tasks.

## 6 Player fantasy and story

The player is a middle-aged electrician who lost their memory after an arc flash accident. They remember their name and gradually reconstruct their skills while helping restore unsafe electrical infrastructure across the community. The underlying antagonist is systemic negligence and corruption, not a single villain.

Manong Ohmar, a veteran electrician and former TESDA trainer, shelters and retrains the player in his house and garage. He is gruff, patient, technically strict, and personally affected by the same unsafe practices that caused the player's accident.

The story progresses through Aling Kuryenta at the residential house, Ma'am Amparo at the school, Kuya Jouel at the factory, and Engr. Voltaire De Guzman at the power plant. The final confrontation with Archibald the Arc reconstructs the accident that caused the player's amnesia.

There is no AI companion. The former VOLTI concept is retired.

### 6.1 Character presentation

- Gameplay is first person.
- NPCs use optimized 3D models in the environment and portrait dialogue for readable conversations.
- Player hands are visible during interaction.
- The default player identity is male. No full player body is shown in gameplay, menus, reflections, or cinematics; only first-person hands are required where interaction needs them.
- A female player model is not required for the research build.
- Dialogue is text-first. Voice-over hooks may be added without making recorded VO a blocking requirement.

## 7 Core game loop

1. Select an unlocked location, module, and mission.
2. Read the competency, job context, safety briefing, required PPE, and required tools.
3. Inspect the work area and isolate power when required.
4. Select the correct tools and materials.
5. Perform the electrical procedure in ordered, observable steps.
6. Receive immediate coaching for procedural mistakes and safety violations.
7. Test and validate the work before energizing.
8. Restore power and observe the circuit result.
9. Receive the saved 0-100 score and competency outcome, with next mission, replay/retry and back-to-missions actions. Category breakdown, gate evidence and specific feedback remain optional Details.
10. Save progress and session evidence, then return to the hub or continue.

## 8 Teaching loop

Tutorial content uses SEE, LEARN, DO, PROVE.

| Phase | Player experience | System responsibility |
|---|---|---|
| SEE | The camera gently frames one tool, symbol, terminal, or device. | FocusRig and FocusTarget |
| LEARN | Ohmar briefly explains its name, purpose, and safety relevance, then demonstrates its actual operation on the training fixture. | Tutorial script, dialogue, highlight, demonstrated tool interaction |
| DO | The player controls the tool to perform the demonstrated action. Selecting the tool or advancing dialogue cannot complete this phase. | Input, tool interaction, mission objective |
| PROVE | The game verifies the action and immediately explains success or correction. | Mission manager, graph, rule engine, coaching library |

Hub lessons provide free retries. Assessment missions reduce assistance and enforce the authored safety and time rules.

For the current October 8 route, Section 9.1 defines Workshop lamp before Tools and circuit basics and the final Madame Short challenge. The dated decisions below retain the history of the interaction design. Their references to an old standalone identification mission, box, tag or report cannot reintroduce those retired tasks into the active route. Retain their surviving manual controls and presentation refinements where Section 9.1 uses them.

Historical owner clarification, 2026-09-24: the first tool tutorial follows explain → show actual use → player uses the tool → verify → explicit next tool. The latest control refinement, recorded October 4 in Section 8.1, restores manual manipulation while retaining automatic lesson advancement. Retain the supplied Main workshop, tools, workbench and Manong Ohmar, brief contextual teaching and verified world use; practice mistakes carry no score penalty.

Owner clarification, 2026-09-25: gameplay must remain hands-on, with one brief contextual instruction and few screen controls. Moving, gripping, turning, placing and returning tools happen on the actual objects in Main. Do not replace these operations with lists of action buttons or tool-choice menus. Mission 1's workbench rehearsal and independent selection task use the same direct interaction; short safety questions and explicit hand-in remain where the assessment requires a decision.

Owner clarification, 2026-09-28: the tutorial and mission ending must also remain practical. This supersedes the September 25 exception for safety questions: remove Mission 1's safety quiz, choice-only refresher and automatic paragraph/question debrief. The learner physically marks a clearly non-energizable, unknown-state mock fixture with a STOP tag, reviews the prepared tray, and carries the job sheet to Ohmar to report and hand in the work. These observable actions replace quiz evidence in a new version of the same twenty-item, 100-point assessment. Do not translate a gesture into fabricated quiz answers. Keep historical results and their original rubrics intact. The result presents a short score/status, one primary continuation/practice action and optional details. Targeted retries use physical tool placement, return and handover rather than answer buttons.

Owner change received 2026-09-29, recorded 2026-09-30: **Mission 1 keeps its tool-selection purpose, with a closer camera, a clear highlight on the current selection and one separate Confirm action. Do not require dragging tools, tags or papers.** Pointing or cycling changes the visible selection without granting evidence; confirmation commits the selected world action. This replaces the September 25/28 manipulation style, while retaining the current selection, stop/mark, review and report objectives. Tool-use lessons still require actual player-controlled operations.

**Mission 2 becomes one simple light-bulb connection task using all four learned tools.** Replace the repeated condition/PPE/classification menus with an isolated, simulated battery-powered lamp trainer: prepare and position the two wire ends, tighten the two terminals, place the meter contacts, then operate the fixture's switch and see the bulb light. Keep the workpiece visible through the whole task, with one short action cue at a time. No repeat quiz, action-answer menu or paragraph debrief follows the build. Show a brief Competent or Try again outcome and one continuation/practice action; score and detailed evidence remain available through optional Details. These are owner-approved experience changes, not approval of the draft electrical/rubric content or a claim that implementation has passed verification.

Owner refinement, 2026-10-03: **Mission 1 displays the four tools in one evenly spaced, fixed row beneath an overhead camera.** Arrow keys, D-pad or joystick cycle only the tools; a gold outline shows the current choice and one separate Confirm action commits it. Present one short job purpose at a time, without four paper cards, assignment outlines, dragging or moving the confirmed tool. Backspace/B can clear the last committed choice for correction. Retain the contextual disconnected-board inspection and final STOP/report observations through the same Confirm control. The detector's black COM and red positive V/ohm leads, sockets and probes are permanent parts of its visual assembly, including when resting, being taught and used. Reduce the Main workbench; keep tools and lamp contacts separated. Add brief, distinct selection, confirmation, rejected-action and tool-interaction SFX through the existing sound palette; visible feedback remains sufficient with audio muted.

Latest owner correction, 2026-10-03: **Place the bench flush against the rear wall, with no gap.** This supersedes the earlier request for visible wall clearance. Improve screw/terminal detail with bevelled heads, recessed straight slots, washers, threaded shanks and a visible clamp. Explain the third and fourth tools through the workpiece: pliers grip and position an insulated wire's prepared copper end in the terminal; the wire stripper pulls away the outer insulation to expose copper. Show the jacket, exposed strands and removed sleeve clearly in a closer operation view. Keep the explanation and outcome to one short cue; retain actual player use and the overhead/no-drag identification interaction.

### 8.1 Primary tutorial introductions

Historical owner control correction, 2026-10-03: **select the tool → point at where it is used → press Use once** used assisted operation animations. The newer manual control refinement below supersedes this control mode for new play. Retain its historical evidence and the short cue, automatic demonstration/advancement, fixed overhead identification and brief result/optional Details decisions.

Persist the player's selection/targeted `Use` separately from engine `AdvanceUse` playback. Do not describe an assisted animation as measured manual gripping, wheel rotation, longitudinal pulling or deliberate release. Preserve historical manual-input records and their meaning. This is an owner-approved control simplification, not a new claim of manual tool dexterity or participant approval.

Latest owner control refinement, recorded **2026-10-04**: keep the purpose → show → player operates loop, but give the player direct control of each selected tool. Tool identification remains overhead highlight → Confirm, with no dragging. During operation, move the selected tool with the pointer or left stick; Confirm is left click/A/Enter, held Grip is right mouse/RT, and Cancel is Esc/B. Cancel exits the tool, clears unfinished grips/locks/clips and returns it to the bench. Pause or focus loss cancels unfinished work without granting completion. Start remains the pause button. Keep one short contextual cue and brief SFX; no repeated dialogue choices or Next Tool button.

Owner teaching clarification, **2026-10-06**: Mission 1 must visibly introduce **each tool's name and purpose**, show how it works **with the actual controls alongside each demonstrated action**, then let the learner operate that tool before introducing the next one. Show the supplied full-size tool during its introduction; do not hide it or flash a purpose cue for less than a second. Initial presentation timing is five seconds for the short introduction and approximately fourteen to twenty-three seconds for a step-by-step demonstration. Show one current action and its mouse/keyboard/controller binding at a time, including selection, movement, locking, clockwise rotation, separate held grip and release, independent meter clips and cancellation. The same close workpiece, moving parts, blue guidance and sound cues make the result visible. Keep automatic advancement after successful player use; watching never grants practice completion. Pliers hold and position the wire; the stripper removes its plastic insulation to expose copper. Prepared learners may choose **Review tool lessons** from M1's ready screen: review is unscored, preserves saved preparation/results and cannot satisfy or remove a required assessment refresher.

- **Screwdriver:** confirm the tool, move to a screw, then confirm to lock the tip into its slot. Rotate the left stick clockwise or press **Left → Up → Right → Down**, repeating the ordered movement. Holding one direction or reversing does not tighten. When the screw is tight, release the lock automatically and retain selection so the player can move to another screw. The tutorial demonstrates two screws with the same selection; lamp stages secure each prepared terminal in sequence.
- **Multimeter:** confirm the tool to show the supplied meter large in the left foreground, leaving the workpiece visible. Thicker black/red clip cables rise from below the screen beside it. Highlight one of four controls—Meter, Black clip, Red clip, Exit—then confirm. Move each chosen clip onto its separate contact and confirm to attach; the other attached clip stays in place. Confirm Meter only after both clips are attached to activate the contact check. Exit detaches both working clips and restores the tool with its permanent parked leads. The readout describes trainer contacts, not a real measured voltage or proof of isolation.
- **Pliers:** select the open tool and move its jaws to the wire. Hold Grip to close and retain the sample, move it to the terminal while holding, then press the separate Confirm action to lock it into the seat. Release Grip after seating. Early release returns the sample without operation credit.
- **Wire stripper:** select, move onto the marked insulation, hold Grip, pull along the wire with the pointer/stick, confirm the completed pull, then release Grip. The removed sleeve and revealed copper show the effect. Cancel or early release cannot complete the operation.

New preparation evidence is `hub-tools-hands-on.3`; preserve `.1` manual and `.2` assisted records exactly. New controlled lamp evidence uses rubric `gdd-0.8.5`, with descriptions matching the performed inputs; preserve historical `.3`/`.4` rubric evidence and existing assessment gates. Manual simulation input is not a claim of validated physical dexterity, technical acceptance or participant approval.

Latest owner presentation correction, **2026-10-04**: the workpiece must be large enough to see the screw turn, jaws grip, sleeve move and copper become exposed. Use a close work view and, where needed, one tighter operation angle after locking or gripping. Keep the active contact and moving part in frame through the entire operation; at most two purposeful angles are needed for a tool. Preserve the player's controls and progress while framing changes. Do not move the camera back to a room-wide shot during a small manipulation.

During tool-use lessons and the lamp build, use a compact side tool rail inspired by familiar game inventories but styled as Ohmar's workshop: four slots with the supplied tool previews, short tool names and a clear gold selection. The rail selects a tool; it is not an action-answer grid. Show only the active full-size 3D tool at the workpiece; stow the other three. Cancel returns to tool selection. **Mission 1 identification retains its fixed overhead row with all four actual tools visible**, highlight and Confirm, because its purpose is to recognize and select them.

Remove the red safety-tag prop and tagging step from new Mission 1 play. When the sealed practice item's state is unverified, use one clear cue such as “Its state is unknown. Leave it aside.” Confirm records the deliberate decision to keep it out of use, followed by the existing brief review/report to Ohmar. No tool contact, physical tag, paper-drag task or repeated safety questions are required. The new observation is `SetAsideUnknownState`, content `hub-tools-01.3`, rubric `gdd-0.8.6`, fixture `disconnected-tool-tray-3` and feedback `coaching-3`. Keep the same twenty rubric IDs, 100-point total, threshold and gate behavior. Historical `hub-tools-01.2` marking records, rubric `gdd-0.8.2`, preparation and retry records replay/import exactly; do not convert a prior mark into a new set-aside action or silently grant that action.

The supplied circuit on the wall is **decorative workshop scenery** on a brown wooden backing that suits the brown patches in its source asset. It is not a tutorial target or assessed circuit. Camera teaching and safety inspection focus on the actual disconnected tabletop trainer. Decorative geometry and brown backing must not obstruct the player's current workpiece or attract a task highlight.

Latest owner visual correction, **2026-10-05**: replace solid operation-target circles with blue, semi-transparent, softly glowing and gently pulsing highlights on the actual screw head, wire band, clamp or contact. Show a matching directional arrow when a held wire needs pulling/positioning and a clockwise arc arrow around the locked screw during tightening. Clear movement guidance after locking/completion and clear all operation guidance on cancellation, pause or leaving the lesson. These effects guide input and cannot create completion evidence. Keep the gold tool-selection outline distinct from blue operation guidance.

Wire stripping uses a magnified live presentation of the selected stripper and its actual wire/sleeve geometry against a slightly blurred workshop background. Enlarge the work presentation without a forward camera zoom; keep the room camera stable while gripping/pulling. Pointer aim in this view maps back to the same real work plane. Grip, movement, separate Confirm and release remain required, including with controller input. The view closes on cancellation, completion and pause, leaving the existing side tool rail and short cue readable. Do not introduce another dialogue, choice menu or automatic operation.

Improve Ohmar using a more detailed derivative of his supplied source design, retaining the existing body rig, animations, placement and tutor behavior. This owner request permits an Ohmar-specific close-view exception to Section 19's initial character budget: approximately 18,000 / 6,000 / 2,800 triangles with distance LODs and 2K desktop maps capped at 1K on Android. This is a presentation revision subject to phone profiling, not a validated mobile performance claim. Add actual plaster color and normal textures to the workshop walls; retain the flush bench and decorative brown wall-circuit backing.

Latest owner feedback correction, **2026-10-07**: show the current location and part before any tools. Open the introduction on Manong Ohmar introducing the job in one brief line, then move to the tools. Remove the separate unknown-state box, disconnected-board inspection, set-aside decision, report to Ohmar and handover tasks from the active reduced first location. They do not contribute to this trainer's learning goal. Preserve their original historical assessment evidence and evaluators. Keep distinct guidance, demonstration and player-task labels and short start/end notices.

Every accepted selection, target lock, clockwise screw turn, grip, strip movement, wire seating, meter clip, meter activation and rocker switch receives short audible feedback. Operation completion and mission start/end use separate cues. Rejected actions and cancellation receive brief feedback as well; movement sounds are bounded so aim events cannot create a continuous wall of clicks. Respect the existing sound preference and mixer buses.

Owner audio correction, **2026-10-07**: each semantic UI type uses one consistent clip and fixed pitch. Ordinary buttons share the button sound, tool-selection controls share the selection sound, and error feedback shares its error sound. Pointer hover and controller focus on the same control must not play twice. Mechanical screw, grip, strip, clip and switch sounds remain appropriate to their physical actions. Disabled controls are silent.

The scored task result shows **score / 100 and Competent or Not Yet Competent together**, plus **Next mission**, **Replay/Retry**, **Back to missions** and optional **Details**. Retry must complete any required unscored physical refresher. Workshop lamp continues to Tools and circuit basics after a valid completed submitted task regardless of competency. The introduction has no numeric score, competency rating or stars; show practice complete and one primary continuation to Madame Short. Enable Next only for implemented, unlocked content. After Madame Short, indicate the residential location is coming soon until its two parts are playable. Use ordinary mission names everywhere in player UI; do not expose research assessment labels.

Owner hardware correction, 2026-10-03, retained under the newer controls above: reduce the oversized screws and use a believable panel-mounted rocker switch. Route wires around the battery, lamp holder and meter body; exposed copper must visibly curve around the terminal screw between its head and washer. Keep that prepared hook visible after positioning and tightening. Remove the large floating STOP and paperwork labels. The former small contextual red tag is superseded by the October 4 set-aside interaction above. These hardware changes do not introduce new electrical specifications or dexterity measures.

Primary tools, signs, symbols, controls, and safety concepts are introduced gradually in dedicated hub lessons. Each introduction uses brief dialogue and optional voice-over, a focused demonstration in the relevant fixture, and an immediate guided action by the learner. Tool demonstrations must show the operation that the learner will control next. A lesson should introduce only the concepts needed for its next action instead of presenting the full inventory at once.

### 8.2 Later just-in-time introductions

New tools, signs, and symbols introduced after the hub use a shorter pattern. The NPC identifies the item in the current problem, explains its purpose or meaning in one concise dialogue and voice-over sequence, shows how it is used, and immediately asks the learner to apply it. Previously taught concepts are recalled through prompts and consequences rather than repeating the full tutorial.

### 8.3 Cumulative learning relationships

Every mission declares four sets of knowledge tags:

- **Teaches** identifies concepts introduced in the mission.
- **Requires** identifies prior concepts necessary to attempt the mission.
- **Reinforces** identifies prior concepts that are used again with reduced assistance.
- **Assesses** identifies concepts that contribute evidence to the score.

Later missions must combine new learning with relevant prior learning. These relationships drive prerequisites, targeted refreshers, instructor reporting, and the final qualification refresher.

### 8.4 Pacing for every reader

Owner decision, 2026-10-18: slow readers must never be left behind.

- **Text waits for Next.** Each explanation beat and each line of a WATCH demonstration stays on screen until the learner presses Next. Next lights up only once that part has played, so it never skips anything; the demonstration's clock stands still while it waits.
- **The camera lets the result sink in.** In a guided introduction, after a step is done the camera stays on the finished work for 1.5 seconds before it moves to the next step. If the learner moves the camera meanwhile, their choice stands.
- **Now remember.** After the explanation and before Start, every mission of Locations 1 to 5 shows the job's steps on one card, in the order the guide and the scoring expect them, each with what it is for (for example: lab breaker off, then prove it dead; find what floats with Ω; tighten the strap and coupling; land the jumper; prove every bond; only then breaker on). The learner presses Got it. The same steps are listed on the pause menu's mission page.
- **Retry from the start.** The pause menu's Retry starts any mission again from its beginning. A scored mission saves the current attempt as unfinished and starts a new one. A guided introduction goes back to its welcome and explanation; an unfinished first run is recorded as restarted (`<lesson>-lesson-restarted`), so the steps done before stay in the teacher's record, and a practice run starts over unrecorded.
- **Real effort.** A screw takes three full turns of the screwdriver to tighten or loosen.
- **See the work.** In a close-up, anything between the camera and the work (furniture, a machine, a person) turns part-transparent; the work, its fixture and the tools in hand never do.
- **Cinematics stay timed.** Boss entrances, defeats and the ending keep their own timing (owner, 2026-10-18).
- **The phone plays like the computer.** The Android build frames and zooms the work and plays the cinematic shots exactly as on the computer. A finger taps and drags like the mouse, and an on-screen Back replaces right click on a touchscreen.

## 9 World and curriculum structure

**Owner scope, 2026-10-06, revised twice on 2026-10-08:** retain five locations. Location 1 (Ohmar's house and garage) has **Tool basics → First connection → Madame Short → Madame Short's revenge**, rebuilt on a TESDA-style 230 V AC wiring board. Locations 2-5 each have **Introduction (guided) → Solo job (no guidance) → Boss (an upgraded version of the solo job that also uses earlier locations' skills)**. There are **sixteen parts: six unscored lessons and ten scored missions**. A part opens only after the previous one is cleared: lessons completed, scored missions passed with 60 or more. The six curriculum topics remain content groupings, not separate mission chains. The previous eighteen regular missions, separate Phantom Phase encounter and standalone qualification refresher remain removed from the active route.

Introductions follow explain briefly → demonstrate controls → successful player practice. Teach only what the next boss uses. Bosses are practical electrical tasks on simulated fixtures, with one objective at a time; no quiz grids, repeated dialogue choices or separate sub-mission result screens. A boss may have several steps but remains one encounter, one attempt and one saved result. The final location's introduction includes the needed cumulative review; targeted retry practice stays inside the relevant location and does not add campaign parts.

| Active ID | Location | Part | Content | Scored |
|---|---|---|---|---|
| HUB-BASICS-01 | Ohmar's house and garage | Tool basics | On the wiring board, one tool at a time: Ohmar shows it on his end of the lamp holder, the learner uses it on theirs (strip, hook, tighten, test) | No |
| HUB-CONNECT-01 | Ohmar's house and garage | First connection | Board symbols, guided lamp build, short-circuit cinematic and guided fix on the 230 V trainer board | No |
| HUB-MADAME-01 | Ohmar's house and garage | Madame Short | Unguided board repair: isolate, prove dead, fix, test and restore the lamp; HP is the score | Yes |
| HUB-MADAME-02 | Ohmar's house and garage | Madame Short's revenge | Upgraded unguided repair with a hidden open circuit and a hidden short; final Location 1 test | Yes |
| RES-INTRO-01 | Residential house | Introduction | Terminal roles and wire termination, demonstrated on one practice connection | No |
| RES-SOLO-01 | Residential house | Solo job | The introduction's termination job without guidance | Yes |
| RES-BOSS-01 | Residential house | Revvy | Correct one simulated outlet connection with reversed polarity using the supplied diagram | Yes |
| SCH-INTRO-01 | School building | Introduction | Position conduit/supports and connect a grounding bond on a short sample | No |
| SCH-SOLO-01 | School building | Solo job | The introduction's conduit and bonding job without guidance | Yes |
| SCH-BOSS-01 | School building | The Floater | Complete one short conduit run and correct its missing grounding connection | Yes |
| FAC-INTRO-01 | Industrial factory | Introduction | Read one lighting layout, connect a branch and recognize its supplied load/protection indicators | No |
| FAC-SOLO-01 | Industrial factory | Solo job | The introduction's branch connection without guidance | Yes |
| FAC-BOSS-01 | Industrial factory | Lord Overload | Complete and correct one small lighting branch using the taught load/protection information | Yes |
| PWR-INTRO-01 | Power plant | Introduction | Protective-device purpose and reviewed simulated checks, with only the cumulative skills needed next | No |
| PWR-SOLO-01 | Power plant | Solo job | The introduction's protective-device check without guidance | Yes |
| PWR-BOSS-01 | Power plant | Archibald the Arc | Resolve one protective-device fault on an isolated simulated panel and verify the safe final state | Yes |

These are new encounter IDs. Section 29's existing task ideas, reusable parts and reviewed rules are source material; they do not silently supply the new encounters' scores or prerequisites. Define the exact observable objectives, versioned rubric and permitted fixture parameters for each boss before binding its evaluator. Retain the current 100-point presentation and Competent/Not Yet Competent gate, with a 60-point minimum plus required safety gates. No new boss may assess a control, symbol or concept absent from its introduction or already completed supported teaching.

### 9.1 Manong Ohmar's house and garage

Tutor: Manong Ohmar. Reuse the authored Main workshop and workbench. A separate Blueprint Room is not required to finish this reduced location.

#### Wiring-board route (owner decision, 2026-10-08)

Location 1 is rebuilt on a TESDA-style 230 V AC wiring board and has four missions. It is the only location with four, because it also teaches the tools. Tools maps to ELC311205 and Symbols to ELC311202.

| Mission | Title | Guidance | Scored | Opens after |
|---|---|---|---|---|
| `HUB-BASICS-01` | Tool basics | Full tutorial on the board: meet the tool, watch Ohmar, use it | No (recorded) | Nothing |
| `HUB-CONNECT-01` | First connection | Ohmar guides each step; symbols; short-circuit cinematic; guided fix | No (recorded) | Tool basics complete |
| `HUB-MADAME-01` | Madame Short | None | Yes, HP is the score | First connection complete |
| `HUB-MADAME-02` | Madame Short's revenge | None | Yes, HP is the score | Madame Short passed |

**The board (fixture `tesda-board-230v-1`).** A wall-mounted trainer supply panel (two-pole C15 breaker with a tied handle, a POWER pilot lamp and the rating 230 V AC · 60 Hz) feeds an N/L output terminal block on a plywood board. A one-way switch and a lamp holder are joined by solid, fixed-route cables in the approved colours: line red, switch leg yellow, return white; green is reserved for ground in later locations. The terminal screws keep the original workshop's bevelled slotted head, washer and visible thread. The low-poly multimeter has a working OFF / V~ / Ω dial, a live LCD and red and black probes on draped leads. There is no separate disconnect plug: the breaker isolates the board.

**Right and wrong come from the circuit graph.** Every action is a recorded observation replayed into a `WiringBoard`, which is rebuilt as a `CircuitTopology` in the shared `CircuiTrain.Circuits` assembly (also used by the scene's `CircuitGraph`) and judged by the same BFS and PEC rule subset (1, 2, 4, 5 and 6). A phase edge propagates; reaching neutral before passing a device is a short; reaching it after a device is a safe return. A wire run conducts only when both ends are stripped, hooked clockwise, seated and tight. Over-stripped copper or stray strands add a phase-typed bridge to the neighbouring screw, so they become a short only when the graph can reach neutral through them. A counter-clockwise hook is squeezed out when tightened and opens the circuit. Meter readings come from the same graph: V~ reads 230 between opposite live potentials and 0.0 otherwise; Ω reads OL with no path, 0.2 with a beep for a device-free path (a short) and 176 per lamp in the path; Ω on a live board reads Err (meter misuse). Ohmar's guidance (`BoardCoach`) is also derived from the replayed state, so any order the learner chooses still leads to a sensible next step.

**Desktop controls.** Tool rack 1-4 (screwdriver, meter, pliers, stripper) or click a bench tool. Click a device to work on it close-up; right click steps back or puts the tool down. With empty hands, clicking a terminal gives a close look at its screw, hook and copper. Stripper: press on a wire end and drag; the pull is measured on screen (30 percent of the screen height is the full 4 cm), so it feels the same at every zoom. The bare copper length shows beside the pointer while pulling, and releasing cuts and confirms it (for example "Stripped 2.2 cm"); 1.6 to 2.8 cm is a good end, longer leaves too much copper, and under 1.6 cm nothing is cut. Pliers: circle the screw; the copper bends round it as the hand goes, a ring fills, and the hook closes by itself after 240 degrees in the circling direction. On a loose seated wire, drag the pliers away to pull the hook off, so a stray click never undoes a hook. Screwdriver: one full circle clockwise tightens and counter-clockwise loosens, with the same ring; turning the wrong way says which way works. Meter: Q/E, the wheel or a click on the meter turns the dial, and a reading counts once the dial rests for 0.6 seconds, so turning past Ω on a live board is not a measurement; clicking terminals places the black probe, then the red. Click the breaker or the switch rocker to flip them. Arrow-key circling, W/S/Space stripping and W to pull a hook off are keyboard fallbacks. Each action is confirmed in a short note beside the terminal, in every mission including the bosses; in First connection the note and the live strip length also say whether it is right, while the bosses only state what was done. Held tools are shown at the board's scale and wait just beside the target until the hand grips, so the screw and wire stay visible.

**Controller (owner, 2026-10-11: a PS4 DualShock 4).** Every prompt shows PlayStation buttons. The stick moves a highlight between the parts in view (in the overview: the three devices, the breaker and the switch) and, while Ohmar guides, the highlight follows his next target until the learner steers it. ✕, held, works the highlighted part: with no tool it zooms in, flips the breaker or switch, or takes a close look; with the stripper, push the stick up to pull (down eases back) and let go of ✕ to cut; with the pliers or screwdriver, circle the stick clockwise or counter-clockwise; on a loose hook, push the stick away to pull it off; with the meter, ✕ places the next probe. □ turns the meter dial, △ (or R1) picks the next tool and L1 the previous one, ○ steps back or puts the tool down. OPTIONS pauses. Menus use the stick and ✕ as usual. The ring, readouts and confirmations are the same as with the mouse, and the recorded actions are identical. Whichever was used last, mouse or controller, is in control. Typing the login still needs the phone's keyboard.

**Mission 1, Tool basics (`hub-tool-basics-2`).** Played on the same wiring board and with the same hands-on controls as the missions after it, so nothing has to be learned twice. The board starts with the breaker off and proven dead by Ohmar, the switch on, and both lamp-holder ends unprepared: Ohmar works the N end, the learner the L end. Four lessons follow the order a wire end is connected and checked: wire stripper (strip about 2 cm), lineman's pliers (hook clockwise around the screw), insulated screwdriver (one turn clockwise to tighten) and multimeter (dial to Ω, black probe on N, red on L, about 176 Ω is the lamp). Each lesson opens with one line naming the tool and its job while the rack shows it, then Ohmar demonstrates it on his end with the same tool motion, live readout and progress ring the learner gets, then it is the learner's turn with Ohmar's blue guidance. **The meter's WHYs (owner, 2026-10-11).** Before the meter is demonstrated, Ohmar explains it in four beats the learner reads at their own pace (Next, then Show me), with the meter shown big on screen and its dial turning to the setting being explained: why we measure (electricity can't be seen, so we never guess); V~ (is there power, how much, used to prove a circuit dead); Ω (is there a path, power off only; about 176 Ω is the lamp, 0 a short, OL open) and OFF; and why the probes are black and red (black in COM, the reference, on neutral or ground and never on line; red in VΩ, the side being measured, on line). Every meter guidance line afterwards repeats the short reason with the instruction. A lesson finishes only when the learner's end is right (good strip length, clockwise hook, tight contact, a lamp reading on Ω); a long strip or a wrong-way hook is redone, and only the lesson's own tool works, only on the learner's end, with the breaker kept off. Recorded as `basics-lesson-*` learning evidence, replayed on import, never scored. A learner who finished Tool basics in an earlier route (`hub-tool-basics-1`) keeps it, and the done screen offers Play again, an unrecorded replay of the four board lessons.

**Seeing the current (owner, 2026-10-12: show it, don't just say it).** Where the current goes is drawn on the real wires as a teaching x-ray: gold beads running the way the current flows (out on line, through the switch and the load, back on neutral), a fast, thick orange-hot shortcut for a short, pale blue through a person, a slow red shimmer on a conductor that is live but carries nothing, and a steady green line where a route is pointed out (the ground's way to a metal case). The path is not drawn by hand: `CurrentFlow` reads it from the same circuit graph that scores the board (the fewest loads from line back to neutral; none is a short), and can add an appliance plugged into an outlet, a fault inside it and a hand touching it. It is shown in explanations and demonstrations, and in play only after the learner's own action (the lamp they lit, for 4.5 s; the shortcut their short took, for 2.8 s). It never shows before a test, so the meter stays the way to find out what is live.

**Mission 2, First connection (`hub-first-connection-1`).** How the circuit works, first: four beats on a finished, powered board with its current drawn, each part lit in turn (Next): the supply (out on L, back on N), RED the line (always live while the breaker is on), the switch and YELLOW its leg (the switch cycles off and on: off, the current stops, the lamp goes dark and the red wire still shimmers live), WHITE the neutral (the way back). Then the real, half-wired board returns. Ohmar's short demonstration shows the right path first, then the shortcut through bare copper in slow motion, the trip stopping it, the shortcut again slowly, and the right path once more for comparison. Symbols: Ohmar highlights the supply (a circle with a wave), the switch, the lamp and a wire on the real board, and the learner finds and clicks each part. Guided build, from a board with the supply side wired, the switch line end and both lamp ends unprepared, and the breaker ON: blue guidance shows the next safe step, its tool and its target (breaker OFF, prove dead with V~ on N and L, strip, hook clockwise, tighten, switch ON, Ω test reading 176, breaker ON). Mistakes show their real consequence but nothing is scored. Short-circuit cinematic (21 seconds, letterboxed, HUD hidden, close-ups with depth of field and slow motion): Ohmar switches off, over-strips the lamp holder's L wire, hooks it so the extra copper touches N, skips the test and switches on; sparks, flash, smoke and a scorch mark appear at the bridge, the lamp dies and the breaker trips. Guided fix from that tripped state: breaker fully OFF (a trip is not isolation), prove dead, loosen, unhook, strip again shorter, hook, tighten, test and power. Recorded as unscored learning evidence and replayed on import. Once finished, Play again replays the whole mission unrecorded, and its symbols and demonstration can then be skipped (see Replays).

**Mission 3, Madame Short (`hub-madame-board-1`).** No guidance and no instruction text. The HUD shows only the learner's HP at the top left, Madame Short's live miniature and health at the top right, and a pause button. Start state: breaker ON, the switch's line wire unprepared, and stray strands from the lamp holder's L terminal touching N. An entrance cinematic (skippable only on a replay) shows her and a close-up of the fault.

**Mission 4, Madame Short's revenge (`hub-madame-revenge-1`).** The final Location 1 test, upgraded from Mission 3. Two hidden faults that only testing separates: the supply L wire is hooked counter-clockwise and squeezed out (open circuit), and the lamp holder's N wire is over-stripped (short). Four more ends need full preparation.

**HP is the score.** Both bosses start at 100 HP:

| Mistake | Severity | HP |
|---|---|---:|
| A tool touches a terminal while the breaker is ON (shock) | Dangerous | -40 |
| Switching power into a short (the breaker trips) | Dangerous | -40 |
| Tightening over-stripped copper or a counter-clockwise hook | Workmanship | -15 |
| Working with the breaker tripped instead of OFF, once per isolation | Small | -5 |
| Touching the wiring before proving it dead, once per isolation | Small | -5 |
| Switching on without an Ω test since the last wiring change, once per change | Small | -5 |
| Using Ω on a live board, once per energization | Small | -5 |

Below 60 HP is an immediate Game Over: Madame Short's victory cinematic, saved as Failed with gate `BOARD-HP`. Restoring the lamp with clean, tested wiring ends the mission, and the score is the HP left. The standard twenty items (`HUB-MADAME-0n-T1..S5`, rubric `gdd-0.10-board-hp-1`, feedback `board-coaching-1`) record where the points went through a ledger: dangerous mistakes take 25 from Safety and 15 from Procedure, workmanship 15 from Accuracy, small mistakes 5 from Procedure (Ω misuse from Accuracy), and anything beyond a category spills over so the total always equals HP. An unfinished attempt keeps only the earned share of Task and fails gate `BOARD-INCOMPLETE`. Madame Short's health falls only with verified milestones (Mission 3: isolated, switch line connected, no bare copper, lamp restored; Mission 4: isolated, supply L connected, no bare copper, all four device ends good, lamp restored). Mistakes make her laugh; milestones hurt her. The coaching cards name each mistake, how often and its HP cost.

**Boss fights pop up nothing for a mistake (owner, 2026-10-14/15).** In every boss fight (Madame Short, her revenge, Revvy, The Floater) the boss still laughs at a mistake and the HP bar still drops, but nothing pops up: no notice, no red flash, no bubble beside the terminal, no explanation (a short or a live ground shows only as the real world would: the sparks, the bang, the tripped breaker). The pause menu gives only the count and HP lost. Game Over still comes the moment HP falls below 60. Solo jobs and introductions keep popping up each mistake as it happens.

**The end card's list (owner, 2026-10-14: "more proper and cleaner").** Under WHAT WENT WRONG · N MISTAKES, each kind of mistake is one row, the most serious first: a coloured tag (DANGEROUS red, WORKMANSHIP amber, SMALL blue), what happened and where (for example "Worked on the wiring while the breaker was ON · switch load terminal"), how many times, and the HP it cost in all. Details (or What went wrong) turns the same rows into HOW TO DO IT RIGHT, each with its hint. A clean run is one CLEAN RUN row. At most four rows; more kinds point to Details and History. The card grows to fit.

**Retry rule (owner, 2026-10-08).** A result below 60 means the learner must retry that mission; the next mission and the next location stay locked until it is passed. Board bosses are retried directly with Retry, without a refresher gate, and every attempt is kept in history.

**Cinematics.** Every cinematic hides the HUD and tool rack, adds black bars top and bottom with one caption line, and moves the camera through authored close-ups with depth of field. The First connection demonstration slows the sparks for the short itself. Madame Short's entrance, defeat and Game Over use her six performances and her own electricity (violet arcs between her hands and head, spark showers, a flickering glow). Watching creates no evidence; the demonstration's completion is recorded only when it ends.

**Madame Short's defeat (owner, 2026-10-09).** When the lamp comes on she is beaten in an 11.6-second cinematic: the lit lamp; the current she lives on turns on her and she convulses in slowed sparks and flashes ("No... not my short circuits!"); she topples sideways where she stands, hits the floor with a burst and a shake, bounces and lies there fizzing, her body resting on the floor rather than floating above it; she flickers faster and faster and vanishes in one last discharge with a white flash; then MADAME SHORT DEFEATED over the lit board. She stays gone on the result screen and stands again for the next attempt. The camera shake follows the Camera shake setting. The workshop set continues past its open front, so no shot of her defeat shows where the room ends.

**Replays (owner, 2026-10-09).** The first time through a mission, its cinematics and Ohmar's explanations always play in full and cannot be skipped. Once the learner has played it before, they can: Play again of Tool basics or First connection (both unrecorded), and a boss with an earlier saved attempt (its entrance, defeat and Game Over). A chip in the corner says HOLD ✕ TO SKIP (Space or Enter on a keyboard, or a click on the chip); a short press does nothing, so nothing is skipped by accident. On a Tool basics replay, holding skips the tool's introduction and Ohmar's demonstration and goes straight to the learner's turn; on a First connection replay it skips the symbols and goes straight to the wiring. Skipping records nothing: a lesson replay is practice, and a cinematic is presentation only.

**Pause menu.** Like any game: Resume, Restart, Controls, Settings, Mission select and Main menu, with the mission's state beside them (a boss shows the current HP and the pass mark; a lesson shows its step). It opens with Esc, OPTIONS, the pause button at the top right, or ○ on the board when there is nothing left to step back from, and by itself when the game loses focus during a scored attempt. While it is open the world stops: the attempt's clock, Ohmar's demonstrations, cinematics, animation and input. Restart is offered for bosses and for replays. Leaving or restarting a scored attempt asks first, because it is saved as unfinished. Controls lists the controller and the mouse and keyboard side by side; Settings holds Volume, Room sound, Menu sounds and Camera shake, kept on the device.

**End screens.** A mission ends on a card in the menus' style instead of the bottom dialogue. A boss card shows the title (MADAME SHORT DEFEATED, GAME OVER, NOT YET), the HP score as a large number with its bar and the 60 pass mark, a verdict chip, tiles for time, mistakes, HP lost and faults fixed, the three mistakes that cost the most (or a clean-run line), and what opens next; then Next mission, Replay or Retry, Back to missions, Details and History. A lesson card lists what was learned, with the tools' pictures, then Next mission (or Face Madame Short), Play again and Back to missions. With a controller the main action is selected first.

**Progress page (History).** Headline numbers (missions cleared, best boss score, boss attempts, pass rate), Location 1's four missions with Cleared, Open or Locked and each boss's best score, every saved boss attempt as a card (date, attempt number, Passed, Game Over or Unfinished, time, mistakes, faults fixed, score) with View result, the lesson steps on request, and Export my progress file. Everything is read back from saved records.

**Verification.** `CircuiTrain/Training/Run Location 1 Board Walkthrough` (or `Temp/circuitrain-board-playmode.request`) creates an internal account in the real Main scene and plays all four missions: synthetic mouse input clicks the breaker, picks tools from the rack, turns the meter dial, places probes, strips, hooks and tightens; recorded board actions finish the remaining steps. It checks the meter readings, HP, Game Over, the unlock rules, that first plays cannot be skipped and replays can (holding ✕), the pause menu and its pages, Madame Short's defeat (she must lie on the floor), the end cards, the progress page, the Location 2 reveal on the map, and an instructor import that replays every attempt and lesson, and it saves screenshots to `Docs/Validation/BoardPlayMode/`. Phone VR, testing with a real remote and Locations 2-5 remain unfinished.

#### Historical battery-trainer route (superseded on 2026-10-08)

The following describes the earlier October 8 route and its frozen evidence (`HUB-LAMP-01`, `HUB-INTRO-01`, `HUB-SHORT-01`). Their IDs, versions and saved results keep their original meaning, but they are no longer in the catalog and do not unlock the wiring-board missions.

Tools maps to ELC311205 and Symbols to ELC311202. These are topics within the same three-part location:

1. **Workshop lamp:** Ohmar welcomes the learner before tools appear, the normal mission name is visible and the necessary controls are explained without demonstrating the task's answers. Reuse the former bridge-and-lamp challenge without Madame Short, boss HP, character effects or an introduction prerequisite. The player removes the harmless bridge, prepares and seats two wires, tightens the connections, checks the contacts and explicitly powers the simulated lamp. Save its own new result. Any valid submitted completed task unlocks the lessons, even if its competency outcome is Not Yet Competent; abandonment or a technical interruption cannot unlock them.
2. **Tools and circuit basics:** retain explain → actual demonstration with controls → successful player operation for all four tools, the four symbol/physical-part matches, controlled bridge practice and guided lamp. Add a close-up animated short-circuit demonstration: show the normal path through the bulb, exposed copper touching an adjacent terminal, the unintended low-resistance path bypassing the load and the simulated protective trip. Then show disconnecting the simulated supply, checking its state, correcting the contact and verifying before restoring power. One caption per visible action explains the cause and effect. Demonstration never grants manual practice credit; the player repeats the isolation, diagnosis, repair and check. This is unscored durable preparation. No unknown box, tag, disconnected-board/report/handover, quiz or schematic-sketch task returns.
3. **Madame Short:** a new final encounter personifies the unwanted electrical shortcut. A short skippable menacing entrance shows the fault in a close-up, the boss moving/laughing beside the bench, then returns to the workpiece with the goal “Find the short. Repair the connection. Restore the lamp safely.” Use one plausible lamp trainer with fault-capable work. Excessive stripping or wrong positioning can cause exposed copper contact; loose and open connections retain separate states and feedback. Switching on a shorted trainer trips simulated protection and requires deliberate isolation, repair and recheck. A protective trip alone is not proof of isolation. The diagram remains available between operations and hides while a tool is controlled or the boss cinematic is playing so it cannot cover the workpiece or meter readout; requested help is distinct from independently observed work.

**Cinematics and reactions:** the demonstration uses animated workpiece close-ups that make the copper contact, changed current path and trip visible. The fault copper has bent ends seated against the contacts; a simulated heat glow during the short makes the danger visible without claiming measured temperature or current. Its 32 seconds show the normal lamp path (0–4), unwanted contact/current shortcut (4–10), protective trip (10–12), physical plug disconnection (12–16), meter contact check (16–20), pliers gripping/carrying the copper clear (20–25), corrected-contact check with both clips on the repair terminals (25–29) and restoration (29–32). The skippable boss entrance is nine seconds. Main desktop may cut between at most two purposeful close views per operation; phone VR uses a stationary close-up window with no forced head-camera movement, spin or shake. Watching either scene creates no player-use evidence.

Madame has six authored skeletal performances: entrance, idle, laugh/triumph on mistakes, hurt/recoil on verified progress, anger near defeat and defeat. Her supplied Generic body rig has fourteen animated joints and no facial, jaw or finger controls; the laugh is a body performance with a fixed electronic chuckle, not recorded speech or a lip animation. A small live rendered Madame at the top right mirrors the same motion with her HP above; player HP occupies the opposite top left. The location label hides while boss HP is displayed to keep the player HP clear. The miniature is silent so it cannot duplicate character audio. Both begin at 100. Player HP is `max(0, 100 − 20 × safety incidents − 10 × committed player-created faults)`, representing the attempt's safety reserve, not measured physical injury. Slow play, browsing and pointer misses do not reduce it. Boss HP falls in three equal observed milestones: isolated fault diagnosis, corrected and assembled connection, then verified safe lamp restoration. Repeated actions cannot farm damage and a newly created fault invalidates dependent repair/check state. HP never overrides competency gates. Keep one fixed clip and pitch per UI type; mechanical and character events have their own coherent sound cues.

#### Historical first-location implementation contract (battery trainer)

`HUB-LAMP-01` uses `hub-lamp-first-1`, rubric `gdd-0.9-first-lamp-1`, fixture `isolated-battery-lamp-bridge-1`, feedback `workshop-lamp-coaching-1` and its own frozen assessment result. Its replayed bridge/lamp actions retain the earlier twenty-item task semantics, with new mission/item IDs and ordinary lamp feedback; no old result points are copied. A completed valid submitted attempt is the first-task prerequisite. `HUB-INTRO-01` now uses `hub-introduction-2`, requiring the existing supported manual lessons plus newly observed fault teaching/practice. `hub-introduction-1` remains valid historical evidence, but cannot supply completion of unseen new fault instruction. `HUB-SHORT-01` uses `hub-madame-short-2`, rubric `gdd-0.9-short-2`, fixture `protected-battery-fault-trainer-2` and feedback `madame-short-coaching-2`; its own actions, validated completion and safety events determine the saved outcome. Only successful player input advances manual practice; watching, idle time, selection and highlighting grant no operation credit.

**Physical selection and controls:** the fault practice/final encounter has seven targets in one controller selection cycle: the four side-rack tools, supply plug, unwanted contact and rocker switch. Pointer hover or arrows/D-pad/stick changes the highlighted target; the separate Confirm commits it. While selecting a physical target, including before isolation, controller Confirm belongs to that selection and cannot also activate a focused Pause button. Pause retains its separate input/control. The same manual tool controls remain in force: pointer/left-stick movement, A/Enter/left-click Confirm, RT/right-mouse held Grip, ordered clockwise screw rotation and B/Esc tool cancellation. The meter retains its four focused controls and separately attached black COM/red positive clips. Source and fault targets are actual highlighted parts, not extra task-answer buttons. Intro fault practice uses a preassembled lamp so the player repeats isolation, diagnosis, controlled contact removal and meter recheck; the final boss also requires both wire preparation/position/tightening sequences.

**Source, switch and protection:** retain separate recorded source-disconnection and rocker `SwitchOn` states. Switching off never proves isolation; a trip never disconnects the plug. Moving the rocker while the plug is disconnected supplies no current and creates no powered-short incident. Reconnecting an unchecked fixture physically reconnects its source and retains a safety incident/gate: with the rocker off there is no simulated fault current or protective trip; with it on and a short present protection trips. The safe restoration sequence is completed repair/check → switch off if necessary → reconnect supply → switch on. A checked fixture with its rocker still on asks the player to switch off before reconnection. Controlled meter verification depicts a simulated `0.0 V` trainer-side contact state; it is not a real measurement or certification of an actual electrical installation. Recovery resets the fixture's tripped state only after manual isolation verification and never erases unsafe-action evidence.

The new boss has twenty items worth at most five points each, 25 per category and 100 total. Item IDs use `HUB-SHORT-01-T1..T5`, `P1..P5`, `A1..A5` and `S1..S5`:

| Category | Five observable items in order |
|---|---|
| Task | Find the unwanted contact with supply isolated; remove it with controlled pliers; prepare/position/tighten both wires; meter-check the repair; restore the checked lamp |
| Procedure | Disconnect the actual simulated supply; verify isolation using controlled contacts; locate the fault before repair; repair/check before reconnection; reconnect and operate the switch after checks |
| Accuracy | Select/grip the fault accurately; grip/pull/lock/release stripped ends; hold/position/lock/release wires; lock/turn terminal screws; independently attach both clips and activate each check |
| Safety | Keep source isolated during repair; avoid energizing an unchecked/shorted trainer; avoid exposed/crossed contacts; leave no short/loose/open connection; complete safe restoration |

Task/procedure/safety items use recorded state and incident history. Each completed accuracy item earns 5 for correct execution or 2.5 after observed corrections. Incomplete work cannot pass even with a subtotal above 60 (`SHORT-REPAIR-INCOMPLETE`). An unsafe energization or unsafe repair observation retains the internal `SHORT-UNSAFE-ENERGIZATION` gate after recovery. Final competency requires at least 60 and no failed gates; HP cannot promote the result. These are internal protected-trainer requirements, not approved PEC limits or certification criteria.

Persist all three identities, ordered prerequisites, active observations, frozen results and retry permissions. Repeated-failure recovery for the new boss requires replayable unscored manual fault correction rather than a completion boolean. Preserve existing `HUB-TOOLS-*` and `HUB-BOSS-01` IDs, versions and scores under their historical meanings; they do not unlock or satisfy newly unseen tasks. The catalog has eleven parts; the three hub definitions are playable in desktop Main and the later eight remain coming soon. The previous 248-test/1,330-check pass applies only to the October 7 two-part source state.

October 8 desktop verification passed **262/262 Unity EditMode tests** (ending `2026-10-08 04:50:00Z`) and **1,661 actual Main checks with zero failures** at `2026-10-08T05:05:42.4098745Z`, including both Retry and a fully operated Replay, four independent saved results and exact instructor transfer. Four current assembly compilations, GDD structure, whitespace, reviewed captures and final saved/out-of-Play Main inspection passed. See the [dated implementation and verification record](Validation/MainShortCircuit_2026-10-08.md). The unchanged EditMode assembly's result is retained across the final presentation fixes; the final Main replay verifies those fixes. Android/Cardboard/gyroscope/recenter, physical Bluetooth-controller and target-phone acceptance remain unfinished; this is not whole-campaign completion or curriculum/electrical approval.

Replay and Retry start a fresh selected mission before the entrance. The ready screen restores the fixture, clears the new attempt's incident counters, returns both HP values to 100 and puts the world boss and miniature in idle. A previous defeated/laughing pose, depleted HP or lamp state cannot carry into the new entrance. Preserve every original frozen result; repeated-failure refresher requirements still apply before a new assessed attempt. Verify both entrance routes and a second complete safe boss replay, including independent history and exact transfer.

First-task and final-boss results remain separate in history and exports. Their total scores are not interchangeable because the final encounter adds fault diagnosis and isolation. Any learning comparison must explicitly map shared tool/lamp observations and show extra final-boss criteria separately; do not infer a measured gain from subtracting the two totals.

#### Historical October 7 two-part assessment contract

The following describes frozen `HUB-BOSS-01` / `hub-introduction-1` evidence only. It is not the active route or the new fault-capable boss specification.

`HUB-BOSS-01` uses content `hub-madame-short-1`, rubric `gdd-0.9-location-one-1`, fixture `isolated-battery-lamp-bridge-1` and feedback `madame-short-coaching-1`. Boss integrity has nine observed segments: bridge removal, strip/seat/tighten each of two wires, both-contact meter check and deliberate switch-on. Only validated objective completion reduces integrity. A fresh attempt resets the fixture and integrity. The symbol diagram stays visible as the connection reference; the decorative wall circuit is never a target.

The twenty items are five points each, totaling 100 (25 per category). IDs are `HUB-BOSS-01-T1..T5`, `P1..P5`, `A1..A5`, and `S1..S5`:

| Category | Five observable items in order |
|---|---|
| Task | Remove bridge and strip both wire ends; position both wires; tighten both terminals; check both meter contacts; light the completed bulb |
| Procedure | Remove bridge before assembly; select each required tool; finish each observed control sequence; check before switching on; switch on after assembly |
| Accuracy | Grip/pull/lock/release the stripper; grip/move/lock/release the pliers; lock and turn the screwdriver clockwise; attach both clips and activate the meter; choose suitable tools and control the bridge with pliers |
| Safety | First wire with output off; second wire with output off; meter check with output off; keep output off until correction/checking complete; complete and verify before power |

Completion items use actual operation state; accuracy items award 5 for correct first execution and 2.5 after recorded operation corrections. Appropriate-tool accuracy includes wrong bridge/lamp selections and incorrect bridge actions. Premature switch requests are recorded and blocked: procedure switch timing awards 2.5 instead of 5 after such a request, and the fourth safety item awards 0. The completion requirement `SHORT-TRAINER-INCOMPLETE` prevents passing an unfinished correction/build/check/switch even if the numeric subtotal reaches 60. Otherwise preserve the common 60-point Competent gate. Interrupted runs remain Invalid and excluded from averages. This is an internal battery-simulation completion requirement, not a new PEC rule or certification claim.

Persist preparation, active observations, frozen results and retry permission. Retry after the existing repeated-failure requirement uses the same unscored bridge and lamp operations. Transfer import replays the introduction and boss inputs with their exact versions and rejects invented completion. Legacy `HUB-TOOLS-*` results remain under their original IDs and never unlock Madame Short. The production catalog has ten parts; only the two hub parts are currently implemented, and later pairs remain visibly unavailable.

### 9.2 Residential house

NPC Aling Kuryenta. Wire Termination maps to ELC311206 and embeds measurement practice from ELC311201.

#### Location 2 design (owner, approved 2026-10-11)

Location 2 moves the learner one step at a time from the trainer board to real house wiring. Every mission uses the Location 1 board gameplay and controls (strip, hook, tighten, meter, breaker), the same pause menu, end cards, replay skipping and history. HP is the score in both scored missions, with Location 1's rules: start at 100, small mistake 5, workmanship 15, dangerous 40, below 60 is Game Over and the mission must be retried before the next one opens. Location 2 opens when Madame Short's revenge is passed; the solo job opens after the introduction, Revvy after the solo job is passed.

| ID | Part | Where | Guide | Scored |
|---|---|---|---|---|
| `RES-INTRO-01` | Introduction | The TESDA trainer board, now mounted on the sala wall and fed from the house breaker panel | The guide | No (recorded) |
| `RES-SOLO-01` | Solo job | The sala's real wall outlet box | None | Yes, HP is the score |
| `RES-BOSS-01` | Revvy | The house circuit: two wall outlets on one branch, fed from the house panel | None | Yes, HP is the score |

**New in this location.**
- The duplex outlet, modelled on the Philippine Wide series (Panasonic WIDE, Royu): a flush plate with two modules and no gaps, each module with universal holes (a flat slot that also takes a round pin) and a round ground hole. Two screws above and below the modules hold the plate to the box. Its three screws: L (brass, narrow slot), N (silver, wide slot) and ground (green). Wires: line red, neutral white, ground green.
- Old copper: in both outlet jobs the old outlet is still in its box, live and working, but its copper is blackened and brittle from years of heat (it sparks). Every old end must come off, be stripped fresh and land again before the job can finish.
- Wire tails: in a wall box the three wires are loose tails, and each can be hooked onto any screw of its outlet. Choosing the right screw is the skill.
- Polarity: L must reach the narrow slot. Swapping L and N still lights a lamp, so only the meter shows it.
- The house breaker panel: a two-pole breaker that opens line and neutral. Neutral and ground are bonded at the service, so they read the same.
- Outlet checks, live, with the outlet fitted: L to N 230 V, L to ground 230 V, N to ground 0 V. The job is finished only after all three checks on every outlet.
- Fitting: an outlet screwed into its box hides its screws, so it must be unscrewed and pulled out (with the power off) before any wiring, and screwed back in before power.

**The plan and its symbols (owner, 2026-10-15).** Every location after the hub adds the plan symbols its job uses, in the standard Philippine plan symbols (Philippine Electrical Code Part 1, Appendix A, as used in TESDA EIM and on DPWH school plans). A wiring plan is taped to the work wall (`WiringPlan`, built by the fixture), in the overview and open to a close look at any time (click it or pick it with the controller; right click or ○ steps back). Location 2's is a floor plan of the sala, sheet E-1: the panelboard (LP), duplex convenience outlets A and B (grounding type: a circle with two lines), the branch between them, the home run to the panelboard numbered 3 (the panel's circuit) with three marks for its three wires, and the ground symbol, each in its legend. Before the introduction the guide reads it first, symbol then real part: the outlet symbol then the outlet, the panelboard then the panel, the home run and its three marks then the red, white and green wires, then ground. Before Revvy the plan shows circuit 3 feeding two outlets, then the real outlet B.

**Who speaks (owner, 2026-10-11).** Aling Kuryenta is the homeowner and knows nothing about wiring: she opens each job by saying what is wrong in her own words ("the outlet gets warm and sparks when I plug in the electric fan", "my hand tingled on the electric fan's metal cover"), never how to fix it. Every instruction and demonstration line is the game's neutral guide, labelled GUIDE or WATCH, not a character. Manong Ohmar stays in his workshop. The same applies to the later locations' NPCs.

**What you work with, shown first (owner, 2026-10-12).** After Aling Kuryenta and before the job, the guide explains on the real outlet, one beat at a time (Next), with a desk fan plugged in and the current drawn: how an outlet works (from the house panel, through the wall, into the box, through the fan and back); with the plate and box cut away, RED the line on the BRASS screw feeding the NARROW slot and WHITE the neutral on the SILVER screw feeding the WIDE slot (different metals so they never get mixed up), each seen close from its side with an arrow on the screw; GREEN the ground on the GREEN screw, its route to the round hole, the plug's round pin and the fan's metal case drawn in green while nothing flows in it; the ground at work (a worn wire touches the fan's case, the current rushes down the ground and the breaker trips); and no ground (the same fault with the green wire left off: nothing trips, the fan still runs, the case is live, and a hand touching it carries the current to the floor).

**Introduction (`RES-INTRO-01`, owner 2026-10-11: start from getting the outlet out of the wall).** The guide explains briefly, shows, then the learner does it, as in Location 1.
1. The house panel: switch the breaker off, then prove the old outlet dead through its own slots (V~, black in the N slot, red in the L slot), with the reason: only the meter shows the power is really gone.
2. Unscrew the old outlet and pull it out of its box: an arrow shows the plate's top screw before the screwdriver is even picked up; with the screwdriver, circle it counter-clockwise (a click anywhere on the fitted outlet starts the turn). Fitting it back is the same screw, clockwise.
3. Demonstration: the old copper is shown (why it sparks), the ground comes off, is cut back and stripped fresh, and lands clockwise on the green screw, naming the three screws and their slots.
4. The learner takes the old line and neutral off (loosen, unhook), strips fresh ends, lands them (hook clockwise, tighten), tests on Ω (OL means no short), fits the outlet, powers it and does the three live checks.
5. On the practice outlet, L and N are swapped to show that a lamp still lights but the readings are wrong. Explanation only.

**The meter in the house.** While the meter is in use it is held low in the player's other hand, below the picture, so only its leads rise into view, and it is shown as a big live close-up on the left of the screen (display, dial and the COM and VΩ jacks; click it, Q / E or □ to turn the dial). The camera keeps the whole outlet above the dialogue. The meter is never left lying on the floor or inside the wall. Each meter step says why: why this setting, why black goes on neutral or ground (COM, the reference) and red on line, and what the expected reading means.

**Where the probes go (owner, 2026-10-11).** The small blue markers were too hard to see. The next probe's spot now gets a big arrow with a ring and a label in the probe's colour (BLACK PROBE · N, RED PROBE · L), flipped below the spot near the top of the screen. The same arrow points at the next tool target in the guided lessons of both locations.

**The green wire's own view (owner, 2026-10-12).** The green screw sits low on the face of a hanging outlet, so green-wire work gets its own camera: in front of the outlet, a little below the screw and looking slightly up at it (never from under the outlet), with the green wire coming up to it. Clicking the green screw or wire, the guidance and the controller all use it.

**Leaving a mission (owner, 2026-10-12).** Going back to the missions, the map or the menu, mid-fight or after a loss, puts Revvy away with his voice and sparks; he lives in the house, outside the workshop that closes.

**Hands on in a close look (owner, 2026-10-11).** A close look at a screw stays open when a tool is picked up, so the work can be done right there, in every location. On an outlet the screwdriver's handle leans out toward the player and aside, so it never passes into the receptacle or the wall. While a stripper or pliers gesture runs, the dialogue fades so the drag can cross it cleanly.

**Solo job (`RES-SOLO-01`).** The sala outlet sparks: it is still in its box, live, with old burnt copper on all three screws. With no guidance: isolate at the house panel, prove it dead through its slots, unscrew it and pull it out, take every old wire off, strip fresh ends, land L, N and ground on the right screws, test, fit the outlet, restore power and do the three checks.

**Revvy (`RES-BOSS-01`).** Before the fight the guide shows what his faults really do in a home, with the fan and the drawn current: reversed polarity on the sala outlet (the fan still runs, the line coming in at the wide slot; switched off, its motor stays live and a hand cleaning it is shocked) and the live ground on the second outlet (the fan will not start, its metal case is live, nothing trips, and a hand on it carries the current to the floor: Aling Kuryenta's tingle). Her opening line matches: the fan runs in the sala outlet, but in the other one it won't start and her hand tingled on its cover. Revvy "reverses things". Madame Short does not appear, but one of her Location 1 faults is still in the house. Everything starts live and fitted:
1. **Revvy's first problem (common, low hazard): reversed polarity** on the sala outlet. Readings: L to N 230 V, L to ground 0 V, N to ground 230 V.
2. **Revvy's second problem (hazardous): live ground** on the second outlet: line on the green screw, ground on the brass one. Readings: L to N 0 V, L to ground 230 V, N to ground 230 V. Nothing trips; the metal case of anything plugged in would be live.
3. **Madame Short's leftover:** the sala outlet's ground hooked counter-clockwise and pushed out loose, an open ground.

**Mistakes.** Location 1's mistakes all apply. New ones: powering an outlet with a live ground (dangerous, 40 HP), with line and neutral swapped (workmanship, 15) or with another wire on the wrong screw (workmanship, 15). Unscrewing a live outlet is live work (dangerous). Revvy's health falls only with verified milestones: isolated, sala polarity right, second outlet's ground right, every screw right and clean, and the finished, checked job.

**Revvy (presentation).** Revvy is made of coiled, colourful wires: a copper-coil head with big eyes and buck teeth, wire arms and legs, coil hands and feet and a glowing core. He is hyperactive and mischievous: wire strands twirl and float around him with sparks, he hops from side to side and spins around. His voice and sound effects are synthesized to match, like Madame Short's.

**Presentation.** The house is a room in Main next to the workshop (no separate scene), built with accurate, detailed models (optimized versions of the supplied sala table, armchair, monobloc chair, light fixture, breaker panel and outlet). Revvy gets the same treatment as Madame Short: effects, portrait backdrop, entrance, laugh, hurt and defeat cinematics, and his own mission card picture. Location 2's map node opens into these three missions.

**Verification.** The board rules, readings, faults, HP, unlock order, lesson replay and instructor import are covered by EditMode tests (`ResidentialTests`). The house walkthrough (`Temp/circuitrain-house-playmode.request`, report in `Docs/Validation/HousePlayMode.txt`) plays all three missions in Main with the mouse and the station's own gestures: the introduction and both demonstrations, the solo job with a deliberate wrong screw, and Revvy's fight with a deliberate mistake, his entrance, his reactions, his defeat (his body kept on the floor) and the result cards. 86 checks passed on 2026-10-12, including the old outlet start, proving dead through the slots, the probe arrow, the meter close-up, a close look kept open with the screwdriver in hand, and every outlet taken out and fitted by mouse on its plate screw. The Location 1 walkthrough checks the four meter WHY beats and the close-up shown with them.

### 9.3 School building

NPC Ma'am Amparo. Conduit Installation maps to ELC741301 and embeds measurement practice.

#### Location 3 design (owner, approved 2026-10-13)

The school's computer lab, one work wall: EMT only, the conduit already placed, and the job is bonding it. Every mission uses the same board gameplay and controls as Locations 1 and 2 (strip, hook, tighten, unscrew and fit the outlet, meter, breaker), the same pause menu, end cards, replay skipping and history. HP is the score in both scored missions with the same rules (start at 100, small 5, workmanship 15, dangerous 40, below 60 is Game Over). Location 3 opens when Revvy is passed; the solo job opens after the introduction, The Floater after the solo job is passed.

| ID | Part | Scored |
|---|---|---|
| `SCH-INTRO-01` | Bonding the lab box (guided) | No (recorded) |
| `SCH-SOLO-01` | The lab outlet (no guidance) | Yes, HP is the score |
| `SCH-BOSS-01` | The Floater | Yes, HP is the score |

**The lab.** A Filipino public-school computer lab built in Main beside the house (`SchoolLabSetup`, `CircuiTrain/Location 3/Build School Lab` or `Temp/circuitrain-lab-setup.request`): louvred windows, a whiteboard and signs, two rows of student tables with twelve PCs (monitor, tower, AVR and a monobloc chair each) all facing the whiteboard, and the teacher's table with its own unit and tower. The PCs are on the circuit being worked on: with the lab breaker off every screen and power light goes dark, and when power returns each PC boots, a moment apart.

**The work wall.** The lab panel (breaker and ground bar) feeds a surface EMT run: panel connector, conduit, coupling 1 with strap 1, a junction box, conduit, coupling 2 with strap 2, and the teacher's galvanized outlet box with the Wide-series duplex outlet from Location 2. No green wire comes from the panel: the conduit itself is the ground path. Inside the outlet box a short green jumper joins the outlet's green screw to the box's own green screw.

**New in this location.**
- Bonding: every metal part (the conduit, the junction box, the outlet box and the outlet's ground hole) must be joined to the ground bar. A loose coupling setscrew or strap breaks the path, and everything after it "floats".
- The bond test: power off, meter on Ω, black on the ground bar, red on each box and the ground hole. About 0 Ω is bonded; OL is floating. The job is finished only after every bond is proved.
- Fittings: coupling setscrews and strap screws are tightened with the screwdriver like terminal screws.

**Who speaks.** Ma'am Amparo is the ICT teacher and knows nothing about wiring: she says what is wrong in her own words (a student felt a tingle from the metal box behind her table, the inspector says the boxes are "floating"), never how to fix it. The neutral GUIDE and WATCH labels teach.

**The plan.** The lab's plan (sheet E-2) is an elevation of the work wall: the panelboard LP-CL1 and its ground, the EMT run on the wall (also the ground path), the junction box (a circle with a J), the teacher's duplex outlet and Detail A, the green bonding jumper from the outlet's green screw to the box's, each in its legend. After the student's tingle the guide reads it, symbol then real part: the panelboard and ground then the ground bar, the junction box symbol then the junction box, then the EMT run and Detail A.

**Shown first (reworked 2026-10-14, the owner did not follow the first version).** The ground path is always a green line drawn from the ground bar as far as it really reaches (`WiringBoard.GroundReach`). Before the introduction the guide explains on the real wall, one beat at a time, problem first: what the student felt (a scraped red wire touches the floating box, nothing trips, a hand on it carries the current to the floor); the ground path drawn a piece at a time from the ground bar, the camera and the arrow following it (ground bar, coupling, junction box, coupling, outlet box, box green screw, jumper to the outlet); a good bond at work (the same scrape, the current races down the pipe and the breaker trips); then each break up close: the coupling, where the green line stops at the loose setscrew until the screw turns in and bites and the line jumps across, and the jumper, lying loose in the box until it lands on the box's green screw and the line reaches the outlet. In the bond test the meter's test current is drawn: to the junction box it gets through (0 Ω), to the outlet box it stops at the break (OL). While the learner bonds the box the green line grows with each fix.

**What you did.** Right after the introduction (not after a replay), Ma'am Amparo asks what was changed, and the guide recaps on the learner's own finished wall: safe first (breaker off, proved dead), the coupling and strap (the ground passes), the jumper (the outlet and every PC plugged in are joined to the ground), the meter's proof (the whole green line drawn again), and the tingle gone (the same scrape now trips the breaker). Then the lesson card.

**Introduction (`SCH-INTRO-01`).** The lab outlet works but its box floats: coupling 2 and strap 2 are loose and the jumper lies in the box, never landed. The learner switches the lab breaker off and proves the outlet dead; the guide demonstrates the bond test (junction box about 0 Ω, outlet box OL) and points at the loose coupling and the unlanded jumper; the learner fastens the strap and the coupling, takes the outlet out, lands the jumper on the box's green screw, fits the outlet, proves every bond and powers the lab.

**Solo job (`SCH-SOLO-01`).** The inspector tagged the lab's outlet box: the same job nearer the panel (coupling 1 and strap 1 loose, the jumper never landed), with no guidance. Find what floats with the meter, bond it, prove it, power the lab.

**The Floater (`SCH-BOSS-01`).** Before the fight the guide shows its tricks on the wall as it is: the green line drawn from the bar stopping at a coupling that looks tight but never bit the pipe, and the green jumper on the outlet's silver neutral screw (a plug-in tester says all is well, but the PCs' metal cases hang on the neutral and the box's green screw holds nothing), then the tingle (one scrape, the box goes live, nothing trips). Everything starts live and fitted:
1. Coupling 2's setscrew never bit the conduit.
2. The green jumper runs from the green screw to the neutral screw.
3. Madame Short's leftover: too much bare copper on the white neutral, touching the green screw beside it.

The Floater's health falls only with verified milestones: isolated, the break found with the meter, every bond restored with the neutral clean, every bond proved, and the finished job.

**Mistakes.** The earlier locations' mistakes all apply. New ones: powering the lab with metal not bonded to ground (dangerous, 40 HP), with a loose coupling or strap (workmanship, 15), or without proving every bond with the meter (small, 5).

**The Floater (presentation).** A pale green ghost of floating metal that never touches the floor: it hovers, drifts and turns slowly and flickers like a bad ground, more as it weakens. Its voice is synthesized like the other bosses'. Its entrance: sparks crawl along the pipe and it seeps out of the outlet box, drifts to its spot and laughs. Its defeat: every proved bond jolts it, it flickers, sinks and fades to nothing, and the lab's PCs boot again. Its live portrait sits under its health bar, and all three missions have mission card pictures.

**Verification.** The bonding rules, floating metal, bond tests, mistakes, HP, unlock order, lesson replay and instructor import are covered by EditMode tests (`SchoolTests`, 23). The lab walkthrough (`Temp/circuitrain-lab-playmode.request`, report in `Docs/Validation/LabPlayMode.txt`) plays all three missions in Main with the mouse and the station's own gestures: 112 checks passed on 2026-10-15, including the reworked explanations and their green line, the recap, the bond demonstration, the PCs going dark and booting, The Floater's entrance, reactions, defeat and the result cards, the unlock order and the mission card pictures.

### 9.4 Industrial factory

NPC Kuya Jouel. Lighting Circuit maps to ELC741303 LO 3.3.

#### Location 4 design (owner, approved 2026-10-15)

The factory's maintenance bay, one work wall: a lighting branch of LED T8 battens, with lockout/tagout as a hands-on step and a clamp meter for current. Every mission uses the same board gameplay and controls as Locations 1 to 3 (strip, hook, tighten, open and close a light's cover, meter, breaker), the same pause menu, end cards, replay skipping and history. HP is the score in both scored missions with the same rules (start at 100, small 5, workmanship 15, dangerous 40, below 60 is Game Over). Location 4 opens when The Floater is passed; the solo job opens after the introduction, Lord Overload after the solo job is passed. The "bigger breaker" trick moved to Location 5, where breaker sizing is the topic.

| ID | Part | Scored |
|---|---|---|
| `FAC-INTRO-01` | The new light (guided) | No (recorded) |
| `FAC-SOLO-01` | The flickering row (no guidance) | Yes, HP is the score |
| `FAC-BOSS-01` | Lord Overload | Yes, HP is the score |

**The bay.** A Filipino factory maintenance bay built in Main beyond the computer lab (`FactoryBaySetup`, `CircuiTrain/Location 4/Build Factory Bay` or `Temp/circuitrain-factory-setup.request`): painted hollow-block walls with a green dado, a steel roof on trusses, high windows, a half-open roll-up door, a machine table with a bench grinder and a drill press, the maintenance bench, a step ladder, parts shelving, a pallet of cartons, the fire extinguisher, signs (KALIGTASAN MUNA, LOCKOUT / TAGOUT, DANGER 230 V) and a battery work light. Four LED battens hang from the trusses and two more (lights A and B) are on the work wall over the machine table. What is lit and what runs comes from the board's own load flow: with circuit 7 off the row goes dark; the grinder's wheels and the drill's chuck turn while the machines have power; a light whose line is hooked the wrong way and pushed out flickers.

**The work wall.** The bay's lighting panel LP-2 (door open) holds circuit 7, the lights (20 A), and circuit 9, the machines (30 A). Circuit 7's red home run goes up to the cable tray and through the row's wall switch to every light; each light's three tails come down a flexible drop to the terminal block (L, ground, N) at its end, under a hinged end cover. Circuit 9 goes to its own terminal box beside light A, where the machines' cable from the table belongs. The red lockout station hangs beside the panel.

**New in this location.**
- A lighting branch: one breaker and one switch feeding several lights side by side; every light's current adds up on the one home run.
- Lockout/tagout: after the breaker goes off, the learner's own padlock and tag go on it from the lockout station (one click); only taking them off lets it back on. Work on a light that is off but not locked costs 5 HP.
- The clamp meter: the meter gains an A~ position and a jaw that closes round one conductor and reads its current without touching the copper. The job is proved by clamping the home run with every light on.
- Overload: a heavy load tapped onto the lighting circuit puts more current on the home run than its breaker allows; the drawn current turns hot where a wire carries more than its size.

**Who speaks.** Kuya Jouel runs the bay's machines and knows nothing about wiring: he says what is wrong in his own words (a new light nobody wired, a row that blinks, the lights going dark every afternoon), never how to fix it. The neutral GUIDE and WATCH labels teach.

**The plan.** The bay's plan (sheet E-3) is a lighting layout: the lighting fixtures (long rectangles) each with the letter of its switch, the single-pole switch S, the panelboard LP-2, the home runs of circuits 7 and 9 (a short line with an arrow toward the panelboard and the circuit number), the junction box (J) and the machines' motor symbol (M), each in its legend. It is pinned in the panel corner and can be read any time.

**Shown first.** The current is drawn as the load flow has it: every lit light's share on its own wires and the total on the home run, each line thicker with more amps, hot past what the wire can carry. Before the introduction the guide explains on the real wall, problem first: the plan (fixture, switch, home run 7, each then the real part); one circuit, many lights; the currents adding up (0.80 A for five lights, 0.96 A with light A); too much on one circuit (machines tapped on, 22.4 A on the 20 A home run, the breaker trips and the bay goes dark); lockout/tagout (the lock and tag going on); and inside a light (L, ground, N on the terminal block).

**What you did.** Right after the introduction (not after a replay), Kuya Jouel asks what was done, and the guide recaps on the learner's own finished wall: off, locked and proved dead; red on L, white on N, green on the ground screw; tested with Ω before power, then the cover, the lock off, the breaker and the switch; and the clamp's proof (0.96 A, far under 20 A, the machines on circuit 9). Then the lesson card.

**Introduction (`FAC-INTRO-01`).** A new LED batten (light A) hangs in the row with its cover off and its tails unprepared; light B's cover is off too, so the circuit can be proved dead at its block; the row is live. The guide first clamps the live home run (0.80 A) and light B's own red wire (0.16 A). Then the learner switches circuit 7 off, locks it out, proves it dead at light B's block, strips and lands light A's three wires, tests with Ω, closes both covers, takes the lock off, switches on and proves the row with the clamp.

**Solo job (`FAC-SOLO-01`).** Light A flickers (its line hooked the wrong way and pushed out loose) and light B never lit (its neutral never landed); both covers are off. Lock out, prove dead, fix both, test, close, power and prove with the clamp, with no guidance.

**Lord Overload (`FAC-BOSS-01`).** Before the fight the guide reads circuit 9 on the plan (the machines' own circuit, J and M) and shows his tricks on the wall as it is. Everything starts live:
1. He tapped the machines' cable onto light A's terminal block, two wires under each screw: 22.4 A on the lighting circuit's 20 A breaker, circuit 9 unused and off.
2. Light B's line is hooked the wrong way and loose.
3. Madame Short's leftover: too much bare copper on light B's neutral, beside its green screw.

His health falls only with verified milestones: isolated and locked, the overload found with the clamp, the machines moved to circuit 9 with light A clean, light B fixed, and the finished, proved job.

**Mistakes.** The earlier locations' mistakes all apply. New ones: working on a light that is off but not locked out (small, 5 HP), powering a light that is wired live to its metal (dangerous, 40) or with a wire on the wrong terminal (workmanship, 15).

**Lord Overload (presentation).** A big round figure wrapped in orange cables: he breathes heavily, shifts his weight, his belly bounces when he laughs and a fix knocks him back a step. His voice is synthesized: a deep chest voice over the 60 Hz hum of an overloaded transformer. His entrance: the row browns out and flickers as the home run glows hot, and he stomps in through the roll-up door to his spot and laughs. His defeat: every proved circuit jolts him, he sags and deflates like a tyre losing its air, and the row comes back on, steady. On Game Over the bay trips dark and he laughs. His live portrait sits under his health bar, and all three missions have mission card pictures. As in every boss fight, nothing pops up for a mistake: he laughs and the HP bar drops, and the end card lists them.

**Verification.** The bay's circuit (load flow, overload, lockout, clamp), mistakes, HP, unlock order, lesson replay and instructor import are covered by EditMode tests (`FactoryTests`, 21). The factory walkthrough (`Temp/circuitrain-factory-playmode.request`, report in `Docs/Validation/FactoryPlayMode.txt`) plays all three missions in Main with the mouse (the breaker, the lockout station and the lock, stripping and hooking a light's wire, the plan, the clamp round the home run) and the station's own gestures: 113 checks passed on 2026-10-15, including the plan and every explanation beat, the drawn currents, the clamp demonstration, the recap, the solo job, Lord Overload's entrance, fight and defeat, the result cards and the unlock order. EditMode: 352 of 353 (the one failure was the catalog test still expecting Location 4 to be coming soon; it is updated and needs one more run) passed.

### 9.5 Power plant

NPC Engr. Volt (Engr. Voltaire De Guzman). Protective Devices maps to ELC741302 LO 2.2 and embeds distribution-panel work from ELC741301 LO 1.3.

#### Location 5 design (owner, approved 2026-10-17)

The power plant's low-voltage distribution room (230 V), one work wall with distribution panel DP-1. Every mission uses the same board gameplay and controls as Locations 1 to 4 (strip, hook, tighten, the meter and its clamp, the lock), plus two new hands-on actions: a spare breaker taken from the parts tray and snapped into an empty slot (or pulled out of one), and the panel's dead-front unscrewed and screwed back on. HP is the score in both scored missions with the same rules. Location 5 opens when Lord Overload is passed; the solo job opens after the introduction, Archibald after the solo job is passed. After Archibald the campaign ends.

| ID | Part | Scored |
|---|---|---|
| `PWR-INTRO-01` | The new circuit (guided) | No (recorded) |
| `PWR-SOLO-01` | The breaker that never trips (no guidance) | Yes, HP is the score |
| `PWR-BOSS-01` | Archibald the Arc | Yes, HP is the score |

**The room.** Built in Main beyond the factory bay (`PowerRoomSetup`, `CircuiTrain/Location 5/Build Power Room` or `Temp/circuitrain-power-setup.request`): painted block walls with a grey dado, two motor-control cabinets, a grounding and bonding training display, the CO2 extinguisher, the steel door with its authorized-personnel notice, a battery emergency light that comes on when the room's lights go out, and a barred window onto the transformer yard (the transformer behind a DANGER · HIGH VOLTAGE · KEEP OUT fence, floodlight poles, the boiler house and its stack). What runs comes from the board's own load flow: the room's lights (circuit 1) while the main is on, the exhaust fan (circuit 5) and the dehumidifier on outlet C (circuit 3).

**The work wall.** Panel DP-1 (door open, the panel schedule on its inside): the 60 A main breaker, the line bus, a branch row (circuit 1 for the lights, slot B for circuit 3, slot A for circuit 5, a spare), the neutral bar and the ground bar, each on insulators, and the green bonding screw that joins the ground bar to the enclosure. The dead-front covers it all but the handles. Beside the panel the wireway, its cover open, where each circuit's three wires pass from their conduit into the panel: circuit 5's down from the fan, circuit 3's up from outlet C. The parts tray of spare breakers (15, 20 and 40 A) and the lockout station hang beside it; outlet C is in a surface box with the dehumidifier plugged in; the exhaust fan is high in the wall.

**New in this location.**
- The breaker protects the wire, so it is sized to the wire, not the load (PEC): 2.0 mm² (AWG 14) gets 15 A, 3.5 mm² (AWG 12) gets 20 A, 5.5 mm² (AWG 10) gets 30 A. A bigger breaker never trips before the wire overheats (PEC Rule 5 in the rule engine).
- The panel schedule: each circuit's breaker and wire, read before choosing a breaker.
- Landing a circuit in a panel: red on its own breaker's screw, white on the neutral bar, green on the ground bar, one wire under each screw.
- The main breaker locked out and the bus proved dead before the dead-front comes off; the enclosure's bond tested with Ω.
- The clamp reads one conductor: a circuit's red wire in the wireway, so a live circuit is measured without opening the panel.

**Cumulative review.** The introduction ends its explanation with everything from before, which still counts: strip about 2 cm and hook clockwise (Location 1), each wire on its own colour's screw (Location 2), bond the metal and prove it with Ω (Location 3), lock out and prove it with the clamp (Location 4). Every earlier mistake still costs HP, and Archibald brings back every earlier boss's trick.

**Who speaks.** Engr. Volt runs the room and keeps the plant running; he says what is wrong in his own words (a fan whose circuit was never finished, an outlet whose wire smells burnt, a panel left open and humming), never how to fix it. The neutral GUIDE and WATCH labels teach.

**The plan.** Sheet E-5: the room's floor plan with the panelboard DP-1, outlet C, the exhaust fan (EF) and the room's lights, the home runs of circuits 1, 3 and 5 with their wire marks, the panel schedule table and a "breaker for the wire" table, each symbol in its legend.

**Introduction (`PWR-INTRO-01`).** The panel is live, slot A empty and the fan's three wires loose in the panel. The guide first clamps circuit 3's red wire in the wireway (13.8 A, the dehumidifier) and points at its C20 breaker and at the fan's empty slot. Then the learner switches the main off, locks it out, takes the dead-front off, proves the bus dead, snaps the schedule's 20 A breaker into slot A, lands the fan's three wires, tests with Ω, puts the dead-front back, takes the lock off, switches the main and circuit 5 on, and proves it with the clamp (7.2 A). Engr. Volt then asks what was done and the guide recaps it.

**Solo job (`PWR-SOLO-01`).** Circuit 3 sits on a 40 A breaker, its red wire's end burnt, its white wire loose on the neutral bar. Lock out, prove dead, take the wrong breaker out (its wire off first), fit the 20 A one, redo the burnt end, tighten the neutral, test, close, power and prove it with the clamp.

**Archibald the Arc (`PWR-BOSS-01`).** The reconstruction of the accident: someone worked inside a live panel. The panel starts open and live, and any work inside it before it is off, locked and proved dead is the arc flash itself: Game Over at once. His tricks, one from each boss: the fan tapped under circuit 3's screws, two wires on each, 21 A on a 20 A wire (Lord Overload); a 40 A breaker on 3.5 mm² wire (his own); the enclosure's bonding screw loose (The Floater); bare copper on circuit 3's red wire against the enclosure (Madame Short); outlet C's line and neutral swapped (Revvy). His health falls only with verified milestones: locked out, the overload found with the clamp, the right breakers, the fan on its own breaker, the bond tightened and proved, circuit 3's red redone, outlet C right, and the finished, proved panel.

**Mistakes.** The earlier locations' mistakes all apply. New ones: powering a circuit through a breaker too big for its wire (dangerous, 40), through a breaker the schedule does not call for (workmanship, 15), with two wires under one screw (workmanship, 15), and the arc flash in Archibald's fight.

**Archibald (presentation).** A figure made of the arc itself: he hovers, jitters and flickers out for a frame now and then, faster as he weakens. His voice is synthesized: a thin whine over a frying sizzle and sharp snaps. His entrance: the open panel crackles, the room's lights flicker, an arc jumps out and he grows out of it. His defeat: every proved fix jolts him, he sputters and goes out, and the room's lights come back steady. On Game Over a white flash and he laughs. As in every boss fight, nothing pops up for a mistake.

**The ending.** After Archibald's first defeat the campaign's ending plays once (it can be watched again from the result card): calm and non-graphic, the memory of the accident comes back (the same panel a year ago, open and live, no lock, no meter, a white flash), then Manong Ohmar in his garage closes the story ("Off. Lock. Prove it dead. Test before power. Every time.") and CAMPAIGN COMPLETE.

**Verification.** EditMode tests (`PowerTests`): the panel's circuits and clamp, breaker sizing, the dead-front, slots, the arc flash, Archibald's tricks, the guide solving every job with 100 HP, unlock order, lesson replay, instructor import. The power plant walkthrough (`Temp/circuitrain-power-playmode.request`, report in `Docs/Validation/PowerPlayMode.txt`) plays all three missions and the ending in Main.

## 10 Mission anatomy

Every production mission requires the following authored data:

- Stable mission, module, area, room, NPC, and boss identifiers
- TESDA unit code, element, performance criteria, and assessment evidence
- Teaches, Requires, Reinforces, and Assesses knowledge tags
- Job context and learner-facing objective
- Required PPE, tools, materials, and prerequisite missions
- Ordered procedure steps and permitted alternate sequences
- Circuit nodes, terminals, connections, loads, protective devices, and expected final state
- Applicable scoped PEC, OSHA, and domain-expert rules
- Coaching message for each expected error
- Hazard allowance, safety auto-fail gates, expected duration for reporting, and accessibility options
- Completion conditions, failure conditions, four 25-point category rubrics, total score, result, and unlock result
- Events and measurements written to the research log
- Required character, prop, environment, animation, VFX, audio, and UI assets

No mission is production-ready until this data exists. A room image or 3D environment alone is not a mission.

## 11 Circuit and safety validation

CircuitGraph is the source of electrical topology. CircuitStateMachine determines PowerOff, LiveSafe, or LiveHazardous. PECRuleEngine evaluates the explicitly scoped rules and produces rule number, description, severity, details, and fault location.

Critical violations trigger the applicable safety auto-fail gate even when the arithmetic score is 60 or higher. Major violations produce feedback and deductions according to the mission's approved rubric. Rules must be mapped to exact source sections and approved by the electrical-engineer adviser before participant use.

The phrase 100 percent rule coverage means 100 percent of the rules explicitly required by the missions in the research scope. It does not mean the entire Philippine Electrical Code.

Current known validation gaps that must be fixed are:

1. A grounding conductor exists but is not bonded to the metal enclosure.
2. Multiple loads individually pass conductor checks but exceed the shared branch or breaker rating in aggregate.

## 12 Assessment and scoring

### 12.1 Attempt score

Every scored mission attempt produces a value from 0 to 100. The total is the sum of four equally weighted categories. Mission authors divide each category into observable rubric items; they must not apply undocumented deductions.

| Category | Maximum | What it measures |
|---|---:|---|
| Task completion | 25 | Mandatory objectives, required deliverables, and final circuit or work state |
| Procedure | 25 | Correct work sequence, preparation, testing, shutdown, reporting, and housekeeping |
| Technical accuracy | 25 | Tool and material selection, measurements, connections, polarity, ratings, placement, and workmanship |
| Safety | 25 | Hazard recognition, isolation, PPE, safe tool use, responses to unsafe conditions, and approved PEC/OHS requirements |

`Attempt Score = Task Completion + Procedure + Technical Accuracy + Safety`

Each category is clamped from 0 to 25 and the total is clamped from 0 to 100. Completion time is recorded for learner and instructor review but does not award, deduct, or replace points in the research build.

### 12.2 Pass threshold and safety gates

The arithmetic threshold is fixed:

- 0-59 is Failed.
- 60-69 is Barely Passing.
- 70-79 is Passing.
- 80-89 is Proficient.
- 90-100 is Excellent.

An attempt is recorded as Passed only when its score is at least 60 and all applicable safety gates pass. A safety gate can override the numeric result to Failed but cannot raise the score. The result screen must state which gate failed and retain the earned category scores.

Safety auto-fail gates are mission-specific and must be approved in the traceability matrix. Candidate gates include energizing before required inspection or testing, prohibited work on an energized circuit, bypassing or defeating protection, leaving an unresolved critical PEC violation, or completing the mission in a live-hazardous final state. Candidate gates are not production rules until their exact source, test case, and adviser approval are recorded.

This Passed or Failed result is an in-game learning outcome. It is not a TESDA certification decision and does not replace formal competency assessment.

### 12.3 Valid attempts and history

Every started attempt is retained for the learner and instructor. A scored attempt includes a completed pass, completed failure, rubric-triggered failure, or learner-abandoned attempt after active task interaction. A crash, corrupted session, developer interruption, or verified hardware failure is marked Invalid and excluded from scoring averages and pass/fail rates while remaining visible in the audit history.

Each history entry shows the date, attempt number, total score, four category scores, Passed or Failed result, safety-gate result, duration, hints, refresher status, and concise feedback. Retrying never deletes or overwrites an earlier entry.

### 12.4 Averages and pass or fail rates

For each mission:

- Mission Average is the arithmetic mean of all valid scored attempts for that mission.
- Best Score is the highest valid score.
- Latest Score is the most recent valid score.
- The teacher dashboard rates the Mission Average as Competent at 60 or above and Not Yet Competent below 60. It reports mission clearance separately. An abandoned run can contribute to the average under Section 12.3. For scored missions, progression requires a completed passing attempt.
- Pass Rate is passed attempts divided by valid scored attempts, multiplied by 100.
- Fail Rate is failed attempts divided by valid scored attempts, multiplied by 100.
- Pass Rate plus Fail Rate equals 100 percent when at least one valid scored attempt exists.

Module Average is the equal-weight mean of the Mission Averages for attempted scored missions in that module. Overall Average is the equal-weight mean of all attempted scored missions' Mission Averages, so a frequently retried mission does not dominate the overall result. Overall Pass Rate and Overall Fail Rate use all valid scored attempts and are reported separately from Overall Average.

### 12.5 Progression and targeted refreshers

A valid passing attempt unlocks the next connected mission. A low lifetime Mission Average does not revoke that unlock, and a later failure does not erase a previous pass. Owner rule, 2026-10-08: a result below 60 keeps the next mission and the next location locked; the learner retries the same mission until it is passed. Location 1's board bosses are retried directly (Retry) without the refresher gate below; their guided practice is First connection.

A targeted refresher becomes mandatory before another attempt when either condition is met:

- The learner fails the same mission twice consecutively.
- The learner has at least three valid attempts and the Mission Average remains below 60.

The refresher is selected from the failed rubric items and the mission's Requires and Assesses tags. When the missing knowledge comes from a connected earlier mission, the learner completes a focused refresher for that prerequisite or replays the relevant earlier mission. Refresher practice is unscored, is logged, and does not alter existing attempt history or averages. Completing it re-enables the current mission attempt.

### 12.6 Final qualification refresher

Under the October 6 reduced campaign, the required review is part of **PWR-INTRO-01**, not a standalone qualification-refresher mission. Revisit only the prior tools, symbols, hazard controls, connection and testing skills actually used by Archibald the Arc. Use short demonstrations and successful guided practice for missing supported concepts. Completing that introduction unlocks the final boss; its activity does not enter score averages. The former PWR-REF-01 card is historical source material.

### 12.7 Electrical Integrity and boss health

Electrical Integrity is an immediate feedback meter, not a research competency score. It decreases while a circuit remains hazardous and can trigger an authored mission failure.

Boss health represents correction of the competency's fault pattern. Completing objectives and correcting validated faults reduces boss health. Random damage, weapons, and unrelated combat are prohibited. Boss encounters must still assess electrical knowledge and procedure.

Mission difficulty is descriptive metadata and does not change assessment arithmetic.

## 13 Progression and saving

**Class accounts, 2026-11-23.** The learner signs in online once on each new phone. SQLite saves gameplay on that phone, including work completed offline. When the connection returns, the game syncs the student's attempts, rubric evidence, mistakes and guided learning observations to Supabase. The same student can sign in on another phone to restore synced results and continue a supported guided lesson from its recorded checkpoint. Scored runs keep their existing local interruption and retry behavior. A teacher may grant access to an individual mission or all missions at a location. A grant affects entry only. The learner earns completion and competency through the normal lesson or assessment. This class-account flow supersedes the local-account-only descriptions in sections 14 and 16 for students on a Supabase class roster.

- Each part unlocks after the previous part is cleared: an unscored lesson completed, or a scored mission passed with 60 or more.
- Location 1: Tool basics, First connection, Madame Short, Madame Short's revenge. Locations 2-5: introduction, solo job, boss.
- A valid passing boss attempt unlocks the next location's introduction. There are no regular-mission or separate module-boss prerequisites in the reduced route.
- Any required targeted retry practice is completed within that location before another assessed attempt.
- The best, latest, and average scores are retained separately.
- A later failed attempt never removes an earlier passing progression result.
- Every valid, failed, invalid, and refresher attempt remains in learner, research, and instructor history.
- Progress, settings, and mission results must persist across application restarts.

Production progress data must use a real persistent provider. Mock providers and debug progression controls are development-only and must not ship in the research build.

## 14 Application flow

Normal learner flow:

Role selection -> learner profile selection or creation -> startup and calibration -> main menu -> personal Statistics and History or hub and mission map -> location -> module -> mission briefing -> mission -> result -> saved progress -> personal Statistics and History, hub, or next mission

Normal instructor flow:

Role selection -> Instructor Login -> instructor dashboard -> local student roster -> selected student -> imported progress history, statistics, graphs, refreshers, notes, or export

Study flow:

Instructor creates a consenting student in the local roster -> learner completes separate consent and pre-test forms -> learner uses their own local profile and assigned mission set -> gameplay automatically saves attempts -> learner exports a CircuiTrain progress file and sends it through a chosen messaging, social-media, email, Bluetooth, or file-sharing application -> instructor selects the received file -> import preview is validated -> instructor assigns it to an existing roster student or creates a new consenting student -> new attempt evidence is merged -> instructor reviews statistics and graphs -> learner completes separate post-test and usability forms

The research build is offline-first. The learner and instructor sides run on Android phones without requiring a server, but the architecture must allow a future online version. The default implementation is one Android application with separated Learner and Instructor roles and one local database per installation. A learner phone and an instructor phone never share or copy a live SQLite database; they exchange versioned progress files.

The instructor creates a student roster record only after the student's agreement. The local roster may contain an instructor-facing display name when consent and the approved research procedure allow it, but the learner's shared progress file and research exports use a pseudonymous transfer identifier. Pre-tests, post-tests, consent documents, and questionnaires remain separate forms rather than in-game screens.

### 14.1 Offline account and registration model

Owner correction, 2026-09-21: preserve the existing authored login and registration pages and their process. Registration uses first name, last name, username, email, password and password confirmation, then returns to login. Login accepts username or email plus password. A learner code/number, Learner ID and Transfer ID are generated identifiers attached to each created user and their progress; they are not chosen as registration names or used instead of account credentials. Accounts remain local/offline in this build. Keep account credentials and contact information out of shared progress files. This supersedes the earlier code-only/no-password proposal.

Instructor registration is separate from learner registration. For the research build, Instructor Mode is configured on an instructor-controlled phone through a Set Up Instructor Mode flow using an offline setup code issued by the research team. The instructor enters an instructor display name or identifier and creates a local PIN. Later access uses Instructor Login and that PIN. The setup code prevents casual learner access but is not represented as institutional identity verification.

Instructor PINs are processed with a secure password-hashing function and random salt; raw PINs are never stored or exported. Future online instructor registration may add institutional verification, email recovery, and server authentication without changing the local learner or attempt identifiers.

## 15 UI and comfort

The UI style uses near-black navy backgrounds, slate panels, warm amber primary accents, purple corruption accents, green success, red failure, light body text, and condensed technical headings.

World-space VR UI must remain readable without fine pointer precision. Buttons require large hit targets, obvious focus states, and controller navigation. Critical information must not sit at extreme peripheral angles.

The mission map uses five spatial location nodes, segmented illuminated paths, and purple corruption on locked areas. It is a navigation layer, not a substitute for mission content.

**Map presentation (owner, 2026-10-09).** Every location carries a name plate with its number and progress (Start here, 2 of 4 cleared, Cleared, Coming soon, Locked). The next place to play sits larger, breathes with an amber halo, pings a ring from its base and has a bouncing numbered pin; cleared locations glow green; locked ones stay dark with a padlock and a dim plate. The stick (or the arrow keys) moves a highlight between locations, locked ones included, ✕ opens one and ○ goes back; inside a location the stick moves between the mission cards, which start on the next mission. Mission cards have no stars; their badge is a play mark when open, a check when cleared and a padlock when locked. When a location opens for the first time (finishing Location 1 opens Location 2, whose missions are still coming soon), the next visit to the map plays its reveal once: black bars, the camera flies to the cleared location (LOCATION CLEARED), then to the new one, whose padlock rattles and bursts into sparks while the silhouette fills with colour, under NEW LOCATION UNLOCKED. A mission card that has just opened plays a small reveal of its own, with a NEW tag. Reveals are remembered per learner on the device.

**Map arrivals (owner, 2026-10-18).** The location reveal plays only on the visit right after the mission that opened the location for the first time (the first pass of a location's last mission), once. A location that is already open is never shown locked, so a new device, a reinstall or progress brought in from elsewhere replays no old reveals. A boss beaten again gets its own short moment instead: the camera flies to the location with a green flare under "REVVY DEFEATED AGAIN" (the boss's name), the location's number and name, and the run's HP, plus a note when the next location is already open; nothing unlocks or locks. Archibald's first defeat shows "POWER PLANT · LOCATION 5 CLEARED · THE CAMPAIGN IS COMPLETE".

**One look everywhere (owner, 2026-10-09).** The mission HUD, tool rack, board readouts, pause menu, end cards and progress page use the Login, Dashboard and map style: navy panels with the cut top-right corner, a hairline border and the amber corner tick, amber primary buttons with dark text, bold upper-case labels. Boss bars are panels with an icon tile, the HP number and a bar coloured from green through amber to red. Madame Short's portrait sits on a violet backdrop of drifting circuit traces and a glow that flares with her sparks, instead of a flat dark background.

The coded UI is the canonical production UI. Previously supplied bitmap UI compositions and decorative art must not be stretched into runtime screens. Remove their production references after an audit and retain them only as archived visual reference until the owner approves deletion.

Owner correction, recorded 2026-09-23: mission play happens inside the actual location in Main, with the worktable, supplied imported 3D tools, Manong Ohmar beside the bench, and guided camera movement between tutor and teaching target. Use short contextual dialogue and actions. A text-heavy development panel or detached testing viewport must not replace this experience. Develop and perform gameplay walkthroughs through this actual Main route so the owner sees current progress when playing the project.

### 15.1 Learner statistics and history

The learner has a personal Statistics and History area inside the game. Its overview shows Overall Average, Overall Pass Rate, Overall Fail Rate, total valid attempts, missions passed, module progress, and any required refresher. Each mission row shows attempt count, Latest Score, Best Score, Mission Average, Pass Rate, Fail Rate, and current progression status.

The learner view includes a mission score-trend line graph with the passing threshold at 60, a four-category score comparison, module-average bars, and a compact Passed versus Failed summary. Every graph must also expose its values as readable text so color, screen size, or visual impairment does not hide the evidence.

Opening a mission shows its attempts chronologically. Each attempt displays date and time, total score, four category scores, performance band, Passed or Failed result, safety-gate result, duration, hints, refresher status, and concise feedback. The learner can view only their own history and cannot edit recorded scores or safety evidence.

### 15.2 Instructor statistics and history

The Instructor role has a separate login and dashboard rather than sharing the learner's personal screen. It begins with the instructor's local student roster. Selecting a student shows that learner's overview, module and mission summaries, chronological attempts, failed safety gates, repeated weak knowledge tags, required refreshers, recent activity, score-trend graph, category comparison, module averages, and Passed versus Failed summary.

The instructor can add a consenting roster student, import a received progress file, assign its Transfer ID to a roster student, filter by mission, module, date, and Passed or Failed result, assign or acknowledge a refresher, and export the selected learner or full local roster. The instructor cannot rewrite an attempt's score, rule evidence, or original result. Any instructor note, import assignment, or administrative status is stored separately from the immutable attempt evidence.

Comfort requirements:

- Never force a sudden camera rotation.
- Focus-lock transitions use a gentle half-second reframe, optional vignette, and immediate skip or release.
- Prefer stationary workstations, snap turns when locomotion is necessary, and short travel transitions.
- Provide recenter, sensitivity, dominant-hand, subtitle, text-size, and comfort options.

## 16 Data architecture

The UI consumes interfaces rather than concrete gameplay components.

Production replacements for the mock layer are:

- MissionCatalogProvider implementing IMissionDataProvider from versioned ScriptableObject assets
- SQLitePlayerProgressProvider implementing IPlayerProgressProvider from the local database
- MissionSessionProvider implementing ISessionStateProvider by adapting MissionManager, CircuitStateMachine, PECRuleEngine, tool state, and checkpoint state
- SQLiteHistoryRepository providing learner and instructor attempt, aggregate, refresher, roster, and export queries

Screens must not directly reference mock implementations. Shell debug controls must be editor-only or development-build-only. The migration is complete only when the normal application flow can be played without a Mock namespace component in any production scene.

### 16.1 Primary database decision

SQLite is the authoritative runtime store for profiles, student associations, progress, attempt history, rule evidence, refreshers, and offline transfer records. Each installation owns one versioned database at `Application.persistentDataPath/circuitrain.db`. A same-phone Learner and Instructor deployment uses different role-scoped queries over that database. Separate phones maintain separate databases and exchange versioned progress packages; they never open or copy each other's live database file.

The preferred Unity package candidate is `com.gilzoide.sqlite-net`, pinned to a tested release. It supports Android and provides synchronous and asynchronous sqlite-net APIs plus encrypted-database capability. Package adoption is complete only after an Android IL2CPP smoke test on Unity 6000.4.11f1 proves database creation, migration, insert, query, transaction, application restart, export, and restore.

SQLite must enable foreign-key enforcement. Writes that form one logical record use a transaction. Write-ahead logging may be enabled for local concurrency, with an explicit checkpoint before a backup or export. The database contains a schema version and ordered migrations from its first release.

### 16.2 Storage responsibilities

| Data | Authoritative storage | Notes |
|---|---|---|
| Mission definitions, rubrics, knowledge tags, and rule configuration | Versioned ScriptableObject assets | Immutable shipped content; attempts record the mission and rubric version used |
| Learner and instructor profiles and associations | SQLite | Use stable generated IDs; research exports substitute pseudonymous participant codes |
| Mission progress, unlocks, and refresher eligibility | SQLite | Derived from preserved attempt and refresher records where practical |
| Attempts, category scores, objectives, violations, safety gates, and events | SQLite | Attempt evidence is append-only; corrections create administrative records instead of overwriting evidence |
| Active attempt recovery snapshot | SQLite | Updated at safe checkpoints so a crash does not fabricate a completed result |
| Audio, comfort, display, and controller preferences | PlayerPrefs or SQLite settings table | PlayerPrefs is allowed only for non-sensitive preferences |
| Complete backup or offline transfer | Versioned JSON package | Includes export ID, source installation ID, schema version, checksums, and deduplication identifiers |
| Research analysis export | CSV plus complete JSON | CSV contains analysis columns; JSON preserves full evidence |

The minimum relational model contains SchemaMigrations, Installations, Instructors, Learners, InstructorLearnerLinks, MissionProgress, Attempts, AttemptCategoryScores, ObjectiveResults, RuleViolations, SafetyGateResults, RefresherAssignments, RefresherCompletions, ActiveAttemptSnapshots, InstructorNotes, ExportLedger, and ImportLedger. Frequently displayed summaries may be cached, but Attempts and their child evidence remain authoritative and every average or rate must be reproducible from them.

### 16.3 Privacy, backup, and migration

The database must not store raw passwords. If names or other directly identifying roster data are stored with consent, use an encrypted SQLite database and protect its key through the Android Keystore rather than embedding a secret in C# or a ScriptableObject. Research exports omit direct identifiers.

Backups and transfers are created from a consistent transaction or checkpointed snapshot, then validated before being offered for sharing. Imports are transactional and idempotent: the same export package can never duplicate attempts. The application retains a last-known-good backup and refuses unsupported future schema versions instead of guessing their format.

The existing PlayerProfileStore PlayerPrefs JSON blob and InstructorDashboard JSON session file are transitional prototype stores. A one-time importer migrates their valid records into SQLite, records the migration result, and keeps a recoverable backup. Production code must not continue dual-writing the legacy and SQLite stores after migration.

### 16.4 Offline progress export and instructor import

The learner uses Share Progress to create a portable `.ctrain` file and opens the Android share sheet. The learner chooses how to send it; CircuiTrain does not integrate directly with or require a specific social-media service. The file contains a versioned JSON payload or JSON-based archive with:

- Schema version, application version, export ID, source installation ID, Learner ID, Transfer ID, and UTC creation time
- Mission and rubric versions
- Complete valid, failed, invalid, and refresher history included in the selected export scope
- Attempts, category scores, objective evidence, rule violations, safety-gate outcomes, progress, and refresher state
- Checksums for corruption detection and stable attempt IDs for deduplication

The shared file excludes the learner's display name, instructor PIN, encryption keys, and unrelated settings. The filename must not contain a real name. A checksum detects accidental corruption; it is not described as proof against deliberate editing of a learner-controlled offline file.

The instructor chooses Import Progress File and uses the Android file picker. Before writing anything, the importer validates file type, size, schema version, checksum, required fields, ranges, referenced mission versions, and duplicate IDs. It then shows a preview containing the Transfer ID, date range, number of attempts, application version, warnings, and whether the Transfer ID is already linked.

On the first import, the instructor explicitly selects an existing consenting roster student or creates a new student, then confirms the assignment. The association between Transfer ID and roster student is stored separately from the imported evidence. Later imports suggest the existing student automatically. Reassignment requires an explicit administrative action and audit record; it never rewrites the original attempt payload.

Import is transactional and idempotent. Attempts are merged by stable attempt ID, previously imported evidence is not duplicated, and conflicting records are quarantined for review instead of silently overwritten. The import result reports added, unchanged, rejected, and conflicting records. Imported evidence immediately updates the selected student's textual statistics and graphs.

### 16.5 Future online version

Online accounts, server authentication, cloud synchronization, remote instructor dashboards, institutional rosters, and a server database are future work and are excluded from the research build. The offline SQLite database remains the local cache and gameplay store in a future online version.

Repository interfaces, stable UUIDs, append-only attempt evidence, schema versions, ExportLedger, and ImportLedger must be designed so the `.ctrain` payload can later become a server synchronization payload. Future online registration replaces the local instructor setup code with verified server accounts, but does not require rewriting mission, scoring, history, or statistics systems.

## 17 Research and instructor data

Each attempt records:

- Anonymous participant code and session ID
- App version, mission version, device model, controller profile, and timestamp
- Mission, competency code, attempt number, and assigned mode
- Start, end, pause, and active completion time
- Ordered actions and procedure-step results
- Correct and incorrect connections
- PEC violation type, rule reference, severity, fault target, first occurrence, and correction time
- Hazard count, hint count, retries, objectives completed, and final circuit state
- Task Completion, Procedure, Technical Accuracy, and Safety category scores
- Total score, performance band, Passed or Failed result, safety-gate result, and failure reason
- Refresher trigger, prerequisite knowledge tags, refresher completion, and resulting retry eligibility
- Pre-test and post-test scores when collected
- Crash or incomplete-session marker

Exports are JSON for complete evidence and CSV for analysis. Personally identifying data must not be included in research exports. Raw passwords must never be stored.

Learner and instructor summaries calculate per-mission attempts, passes, failures, Pass Rate, Fail Rate, Latest Score, Best Score, Mission Average, Module Average, and Overall Average from the saved attempt records. Derived summaries must be reproducible from the exported attempt history.

## 18 Art direction

The intended presentation is stylized semi-realism with grounded Filipino environments, readable silhouettes, slightly exaggerated character features, realistic electrical props, and restrained supernatural corruption effects. AAA-level means authored composition, consistency, material response, lighting, animation, and polish; it does not mean desktop-level polygon density.

The owner's character-art references are DreamWorks animated films and Disney's Moana: expressive faces, warm rounded forms, appealing silhouettes, slightly enlarged heads and hands, and warm Filipino features. Designs remain original CircuiTrain characters. The supplied character and boss GLBs are the current appearance references; older descriptive concepts must not silently replace their designs.

Canonical visual references are under:

`C:/Users/Carl/OneDrive/Desktop/CircuiTrain_Project/04_concept_art_and_ui`

Characters and locations must be approved against turnaround sheets and environment references before they become production prefabs.

### 18.1 Character asset list

| Asset | Role | Current state | Production use |
|---|---|---|---|
| Manong Ohmar | Hub mentor | Supplied GLB; mobile mesh and body rig generated | Highest priority NPC; validate animation and scene placement |
| Male player | Default player identity | Supplied GLB; body reference and separate forearm/hand meshes generated | Use hands-only prefab in gameplay; full body remains an authoring reference |
| Female player | Optional future player identity | Front concept only | Not required for the research build |
| Aling Kuryenta | Residential NPC | Supplied GLB; mobile mesh and body rig generated | Validate animation and scene placement |
| Ma'am Amparo | School NPC | Supplied GLB; mobile mesh and body rig generated | Validate animation and scene placement |
| Kuya Jouel | Factory NPC | Supplied GLB; mobile mesh and body rig generated | Validate animation and scene placement |
| Engr. Volt | Power plant NPC | Supplied GLB; mobile mesh and body rig generated | Validate animation and scene placement |
| Six bosses | Competency checkpoints | All six GLBs supplied; mobile meshes and custom body rigs generated | Validate simplified silhouettes, fault feedback, animation, and scene placement |

### 18.2 Environment asset list

Fifteen room references already exist: three for the hub, residential house, school, factory, and power plant. Environments must be built as reusable modular kits rather than a single generated mesh per room.

First environment production target is Manong Ohmar's hub:

- Tool Workshop
- Blueprint Room
- Hub Lobby
- Reusable concrete walls, floors, ceiling, doors, windows, trim, shelves, workbenches, pegboards, fluorescent fixtures, outlets, switches, junction boxes, conduit, signs, and clutter

Only the hub kit proceeds to final production before the first vertical slice is playable. Later locations remain blockouts until their mission specifications are approved.

Environment development does not wait for generated final rooms. Astra or the implementing agent builds every mission first as a measured Unity blockout with correct workstations, sight lines, interaction reach, circuit layout, and performance boundaries. Structural architecture uses reusable modular pieces created in Unity or Blender. Tripo is best reserved for individual props, clutter, decorative architectural pieces, and approved hero assets rather than generating a complete navigable room as one mesh. Final environment style is applied only after the associated mission works correctly in blockout form.

### 18.3 Brand assets

The locked product name is CircuiTrain. No studio or research-group name is displayed. Existing wordmarks and logo-introduction animations are stored under:

`C:/Users/Carl/OneDrive/Desktop/CircuiTrain_Project/04_concept_art_and_ui/ui_and_wordmark/brand`

The folder currently contains PNG and JPG wordmarks and two MP4 logo-animation candidates. Production UI must preserve their aspect ratio and must not stretch the wordmark or animation to fit an incompatible layout.

## 19 Tripo and Unity asset pipeline

1. Select the approved concept sheet or create front, side, back, and three-quarter views.
2. Write an asset specification containing use, scale, silhouette, required movable parts, texture needs, collider needs, animation needs, and mobile budget.
3. Generate or refine the model in Tripo Studio using image-to-model and Smart Low Poly where appropriate.
4. For characters, generate a neutral T-pose, clean topology, UVs, PBR textures, and a humanoid-compatible rig. Use FBX when exporting animation or rig data.
5. Send the model through the official Tripo Unity Bridge or export FBX manually.
6. Keep raw generated environment props in the location-specific `Assets/_CircuiTrain/Art/Environment` folders; optimized derivatives and approved prefabs are separate production outputs.
7. Inspect scale, orientation, pivot, topology, UV seams, normals, material assignment, texture channels, rig, animation, and licensing metadata.
8. Optimize and approve the asset. Generate LODs and simplify colliders.
9. Keep the raw source in its named `Art/Environment/<Location>` folder, then publish optimized approved content and create a prefab under `Assets/_CircuiTrain/Prefabs`.
10. Record source prompt, Tripo task ID, generation date, model version, license, triangle count, texture size, and approval status in the asset register.

Initial mobile targets are under 500 triangles for small props, under 2,000 for medium props, under 5,000 per environment piece, and under 3,000 for gameplay character LODs. The October 5 owner request permits Ohmar's specific close-view exception in Section 8.1; keep distance LODs and profile it on the target phone. Higher raw source meshes remain bake/derivative sources. Default textures are 1K or lower; use 2K only for a justified hero asset and profile on the target phone.

### 19.1 Supplied character and boss conversion

The September 2026 conversion retains the original GLBs and produces reduced FBXs, three LODs, 1K-or-smaller textures, URP materials, named body bones, animation controllers, attachment sockets, and prefabs. Editable Blender files live in `SourceArt/CharactersAndBosses`, outside Unity's asset importer. The repeatable process and its limitations are documented in [Character Pipeline](../Tools/CharacterPipeline/README.md); measurements and provenance are in [Asset Register](Asset_Register.md).

The initial animation set uses Generic body rigs to preserve the supplied poses and accommodate non-human bosses. NPCs have Idle, Talk, and Acknowledge clips; bosses have Idle, React, and Resolved clips. These do not imply a facial/lip-sync rig, articulated fingers, locomotion clips, or a validated Humanoid retargeting Avatar. Those capabilities are added when authored mission interactions require them. The hands-only player prefab is the gameplay presentation; the full-body prefab is restricted to authoring reference use.

Import and mesh checks do not substitute for target-phone performance testing, final animation direction, licensing records, or mission integration. The dedicated art-review scene is excluded from the production build route.

As of 2026-09-11, thirteen prefabs (the twelve supplied figures plus separate player hands) and the art-review scene are published. Asset-only Unity import, skin-weight and sampled deformation checks passed. Full-game URP rendering, Play Mode integration and Android device acceptance remain outstanding; the asset register records that validation boundary and remaining source/license metadata.

## 20 Audio and effects

Required audio categories are UI confirmation, correct action, incorrect action, tool handling, tester and multimeter feedback, electrical ambience, warning alarm, boss fault motif, mission success, and mission failure.

Required effects include safe connection feedback, incorrect connection feedback, sparks, smoke, electrical arcs, corruption fog, boss manifestation, and restoration. Effects must never obscure the exact faulty terminal or safety message and must be optimized for mobile overdraw.

## 21 Performance and quality targets

- Target a stable 60 frames per second on the selected mid-range Android study phone.
- Safety validation and learner feedback must appear within one second; the gameplay target is the same frame or next frame after an action.
- Avoid runtime allocations in repeated validation, input, HUD, and logging paths.
- Use baked lighting where practical, limited realtime lights, conservative transparency, texture atlases, LODs, occlusion, and pooled effects.
- The application must complete the full supervised study session without a crash or unrecoverable save error.

Exact scene triangle, draw-call, memory, thermals, and battery budgets are locked only after the study phone model is selected and profiled.

## 22 Production scope and order

The delivery strategy prioritizes complete functional mission coverage over polishing only half of the game. All planned missions and bosses must first exist with correct scenarios, prerequisites, teaching flow, scoring, safety gates, attempt history, and progression using coded UI, blockout environments, and placeholder or review-grade assets. Final UI dressing, final environments, final animation, and cosmetic polish follow functional completion. A polished feature must not block completion of an unimplemented mission.

### Phase 1 Design lock and pipeline

1. Maintain this GDD as the source of truth.
2. Lock the first-person hand presentation, offline study flow, and the first vertical-slice mission rubric and traceability row.
3. Connect Tripo Studio and import Manong Ohmar and the male player into the review area.
4. Create the asset register and approve one character through the complete pipeline.
5. Configure Cardboard XR and the abstract controller action map.

### Phase 2 Hub vertical slice

1. Build the modular Hub Tool Workshop environment.
2. Integrate Manong Ohmar.
3. Implement FocusRig, FocusTarget, and one ghost demonstration.
4. Replace mock mission, progress, and session providers.
5. Complete Basic Tools Mission 1 through SEE, LEARN, DO, and PROVE.
6. Save progression and export a complete attempt log.
7. Run on the Android phone with gyro look.

### Phase 3 Trustworthy assessment

1. Fix known grounding-bond and aggregate-load validation gaps.
2. Create automated EditMode tests for every scoped rule and mission configuration.
3. Obtain electrical-engineer review of every in-scope rule, safety gate, PEC citation, and expected test case in the traceability matrix.
4. Finalize research study mode, anonymization, questionnaires, and exports.

### Phase 4 Content production

Build remaining hub missions, then Residential House, School, Factory, and Power Plant in that order. Each location begins as a gameplay blockout. Final environment art begins only after its missions work against the blockout.

### Phase 5 Pilot and polish

Run internal usability sessions, then a small supervised pilot before the formal participant session. Fix input, comfort, clarity, logging, and performance failures before expanding cosmetic polish.

### 22.1 Thesis development and defense schedule for 2027

| Date | Game-development gate | Required build state |
|---|---|---|
| September 1 to October 2 | Experiment and simulation | Functionally complete mission route with correct scenarios, teaching flow, scoring, saving, instructor records, and blockout presentation |
| October 5 to 9 | Lab testing | Integrated Android test build; feature expansion stops while gameplay, input, performance, and stability defects are addressed |
| October 12 to 16 | Validation | Frozen electrical content submitted for TESDA, PEC, scoring, rule, and safety validation |
| October 19 to 30 | Chapters 4 and 5 plus final manuscript submission | Validated build corrected, research evidence reproducible, and defense demonstration route stabilized |
| November 2 to 6 | Manuscript review | Review build; only review-driven changes and critical defects are accepted |
| November 9 to 13 | Manuscript revision | Required corrections implemented and regression-tested |
| November 16 to 20 | Final review | Release candidate frozen; APK, offline data, demonstration profile, backup media, and presentation evidence verified |
| November 23 to 27 | Final defense | Stable offline defense build and rehearsed demonstration |
| December 1 to 4 | Defense revision list | Required post-defense corrections recorded, implemented, and verified |

The functional content freeze is October 2, 2027. After October 30, large features, architectural rewrites, and nonessential art changes are prohibited unless required by the panel or necessary to correct a critical failure. The final defense candidate freezes by November 20, 2027.

## 23 Definition of done

A feature is done only when it is connected to the production flow, contains no required mock dependency, survives a Unity compile and play test, works with desktop fallback, has an Android verification path, records required analytics, handles failure and retry, and has its serialized assets committed.

A mission is done only when its traceability row, competency mapping, knowledge relationships, procedure, validation rules, coaching, four-category scoring rubric, safety gates, refresher links, save result, analytics export, UI, environment, required props, audio cues, and automated tests are complete and the required expert approvals are recorded.

An asset is done only when its source and licensing are recorded, scale and pivot are correct, materials work in URP, topology and textures meet the mobile budget, colliders and rig are appropriate, LODs exist where required, it is packaged as a prefab, and it has been inspected in the target scene.

## 24 Agent operating rules

- Read this file before implementing game features.
- Do not invent missions, characters, bosses, rules, scores, or progression values outside this document.
- Record approved design changes here in the same change set as the implementation.
- Update the traceability matrix in the same change set whenever a mission, learning objective, rule, rubric, safety gate, or validation test changes.
- Do not build final art for an undefined mission or room.
- Do not treat placeholder UI navigation as proof that gameplay is integrated.
- Keep desktop fallback working while mobile VR hardware is unavailable.
- Never weaken a safety rule to make a mission easier to complete.
- Preserve anonymized research evidence and never store raw passwords.
- Prefer one complete, verified vertical slice over many disconnected scenes.

## 25 Owner decisions

### 25.1 Locked decisions

1. The 2027 schedule in Section 22.1 governs development, reviews, and final defense.
2. Complete functional missions with correct scenarios, scoring, and flow take priority over final art and UI polish on only half the missions.
3. The research build is offline-first on Android phones; an online version is future work.
4. Learner and Instructor roles have separate onboarding and login flows inside the same application.
5. Learners create local profiles. Instructor Mode is configured separately on an instructor-controlled phone with a research-team setup code and local PIN.
6. The instructor creates the local student roster association with the student's agreement.
7. Learners send pseudonymous `.ctrain` progress files through an Android sharing application; instructors import, preview, and assign those files to roster students.
8. Consent, pre-test, post-test, and questionnaire activities use separate forms.
9. Electrical terminology remains in English; character dialogue defaults to Taglish with subtitles.
10. The default player identity is male, no full player body is shown, and a female player model is not required for the research build.
11. The user supplies the final character and boss models and records their source details in the asset register.
12. The product name is CircuiTrain, no studio or research-group name is displayed, and the existing wordmark and logo animation are canonical brand assets.
13. Completion time is recorded but does not affect the research-build score.
14. The exact phone, viewer, and bundled controller may be selected later; desktop fallback and abstract Input System actions remain mandatory until then.
15. Owner continuation priority recorded 2026-09-20: finish the first mission and its tutorial, then proceed through the full first location in route order. Integrate the supplied real 3D assets where they match the authored tool roles, and retain the existing coded production UI. Temporary illustrations remain explicit development gaps; an incorrectly named tool is not an acceptable final substitute.
16. Preserve the original account forms and process: first/last name, username, email, password and confirmation at registration; username/email and password at login. Learner codes are generated identifiers attached to created users (Section 14.1).
17. Gameplay and gameplay testing must use the real Main location with the supplied 3D assets and tutor camera presentation described in Section 15. Separate development scenes are not the owner-facing progress route.
18. Owner tutorial clarification recorded 2026-09-24: explain each tool, demonstrate its actual operation, let the player control it, verify the operation, then offer Next Tool (Sections 8 and 29.1). Dialogue advancement and tool selection alone are not completion evidence. Existing choice-only tutorial progress must not be converted into completed hands-on lessons; preserve historical records and finalized assessments without inventing operation evidence.
19. Owner change received 2026-09-29: Mission 1 uses a closer view, an obvious selected-object highlight and one Confirm action instead of dragging. Mission 2 is one practical bulb-connection task that reuses the four learned tools, replacing the old tool-safety menu sequence. Keep one brief action cue and optional result details (Sections 8, 29.1 and 29.2).
20. Owner refinement received 2026-10-03: tool identification uses the fixed, evenly spaced overhead row, arrows/joystick and one Confirm action. Keep the detector's red/black leads and probes permanently with the tool, reduce the bench and add short SFX (Sections 8 and 29.1). The latest correction requires the bench flush against the rear wall and clearer wire-operation/screw detail; it supersedes the earlier rear-clearance request.

21. Owner control correction received 2026-10-03: simplify introductory tool use and the lamp to select → point → Use. Remove repeated dialogue buttons and separate hold/turn/pull/release inputs, automatically demonstrate and advance each lesson, and skip duplicate selection rehearsal after these four operations. Record assisted animations honestly and retain historical manual evidence (Sections 8.1, 29.1 and 29.2).

22. Owner hardware correction received 2026-10-03: use smaller detailed screws, a realistic rocker switch, routed cables and curved copper beneath terminal heads. Remove large STOP/card labels; keep a small contextual red tag for the marking/report objective. Apply the correction in actual Main and verify the assembled hardware there (Section 8.1).

23. Owner tool-control refinement recorded 2026-10-04: screwdriver lock and clockwise turns with retained selection; a large left-side meter with independently attached black/red clips and explicit activation/exit; pliers and stripper with held Grip, movement, separate Confirm lock and deliberate release. This supersedes decision 21's assisted operation controls while retaining short cues, automatic advancement and no-drag identification (Sections 8.1, 29.1 and 29.2).

24. Owner presentation correction recorded 2026-10-04: enlarge the current workpiece and use one or two purposeful close operation angles; put four supplied-tool previews/names in a workshop-styled side rail and show only the active full-size 3D tool during use. Keep M1's overhead identification row. Remove the red-tag step in favor of an explicit set-aside/report observation with new M1 content/rubric versions and exact historical replay. The wall circuit is decorative on brown wood and receives no gameplay focus (Sections 8.1, 29.1 and 29.2).

25. Owner feedback correction recorded 2026-10-05: audible selection, locking, manipulation and completion SFX; an upper mission title/phase and brief start/end notices; distinct guidance/task labels; a clear missing-safety-check cue for the disconnected unknown box. Show the saved score and competency status by default, with Next mission, Replay/Retry, Back to missions and optional Details. Preserve required refreshers and enable Next only for implemented content (Section 8.1).

26. Owner visual correction recorded 2026-10-05: blue translucent pulsing highlights on the actual operation parts, matching pull and clockwise screw arrows, a magnified live stripping presentation with blurred background rather than a camera zoom, a more detailed same-design Ohmar with distance LODs, and textured workshop walls. Preserve existing controls, evidence, camera/selection distinctions and the authored Main route (Sections 8.1 and 19).

27. Owner teaching clarification recorded 2026-10-06: name and explain each tool, visibly demonstrate its use with matching controls, then require the learner to operate it before moving to the next tool. Keep introductions readable, show the actual model, distinguish pliers from the wire stripper, and provide optional unscored review for prepared learners without altering saved evidence or retry requirements (Section 8.1).

28. Owner campaign reduction recorded 2026-10-06: retain five locations with only two parts each, Introduction then one main mission/boss. Combine Tools and Symbols in Ohmar's introduction and Madame Short encounter; remove separate regular mission chains, the standalone Phantom Phase encounter and standalone final refresher from the active route. Reuse completed tool/lamp gameplay as first-location teaching and boss building blocks. Sections 9 and 27 override old mission counts, unlock chains and production catalogs. Preserve historical results; a documentation change does not make the reduced campaign implemented.

29. Owner implementation refinement recorded 2026-10-07: finish the active first-location introduction and Madame Short in authored Main; indicate the current part before play and frame Ohmar introducing the job before showing tools. Remove the unknown box, disconnected-board inspection, set-aside/report and handover tasks from this route. Use one consistent clip and fixed pitch per UI type, without duplicate hover/focus/click sounds. Keep historical evaluators and results under their original IDs. This supersedes those mechanics in decisions 24 and 25 for the reduced route.

30. Owner boss refinement approved 2026-10-08: first-location order is Workshop lamp → Tools and circuit basics → a new final Madame Short encounter. The former simple boss task becomes the first practical mission without the boss; all saved results retain their old identities. Teaching explicitly demonstrates a short circuit through animated cinematic close-ups, its unintended current path and protective trip, then requires safe simulated isolation, fault repair and checking. The new boss permits consequential player-created faults, has a short menacing introduction, movement and laugh/hurt/angry/defeat reactions, top-right animated miniature with HP above and opposite top-left player HP. Player-facing mission names never include research assessment labels. Keep minimal cues, existing manual controls, coherent UI sound types and no removed box/report tasks. This supersedes decision 28 only for location one; the other locations retain introduction/boss pairs.

### 25.2 Remaining decisions and external requirements

1. Exact Android phone model used for performance and research testing.
2. Exact VR viewer and Bluetooth controller bundle.
3. Confirmation of the proposed Android package identifier `com.circuitrain.eimvr` before the first signed release build.
4. Approval of the final environment-production look after the modular Hub blockout and one finished environment-kit sample are reviewed.
5. Access to the licensed full PEC 2017 Part 1 text and a qualified electrical review workflow for exact rule citations, safety gates, and expected cases.

The remaining hardware, package-name, and environment decisions do not block mission authoring, production-provider migration, blockout development, scoring, offline records, Tripo character review, or Cardboard gyro prototyping. Missing normative PEC citations and qualified electrical review block claims of PEC-compliant participant assessment, but they do not block clearly labeled internal prototypes.

## 26 Production design contract

### 26.1 Fixed scope and proposed specifics

Keep the five locations and six curriculum topics inside the reduced **eleven-part** campaign defined in Section 9: a first workshop task, five introductions and five final boss tasks. Preserve default male identity, hands-only player view, coded UI, offline Android delivery and the 60-point plus safety-gate pass rule. The eighteen regular missions, sixth boss and standalone qualification refresher are superseded content-library entries. Boss HP is practical fault-resolution feedback, not unrelated combat. Do not add crafting economies, multiplayer, online authentication or new curriculum units to finish this design.

The following are proposed production defaults, not previously confirmed owner choices: per-mission task quantities, assessment variants, rubric item wording and partial-credit behavior, guided-phase boundaries, expected durations, room dimensions, reward display adjustments and narrative lines. They may be built and tested as reviewable internal prototypes. Promoting them into the study build requires the approvals in Sections 34-35.

The old cards' 272-402-minute sum is historical and does not describe the reduced campaign. Measure the new introduction/boss timings through actual play before setting a total duration or delivery estimate. The research lead must choose the study scope and session protocol separately; shortening the campaign does not itself revise research methodology or establish coverage of all former assessed tasks.

### 26.2 Educational and electrical boundaries

All installation interactions occur on simulated training representations. The school/factory/plant setting does not qualify a learner to perform corresponding real-world work. The substation and arc-flash sequences are inspection, diagnosis, reporting and safe-decision simulations, not instructions to service live high-voltage equipment.

No mission may teach that an insulated tool makes energized work safe, or that a silent indicator alone proves a circuit deenergized. Older teaching notes containing those shortcuts must not be copied into dialogue. Verification requires an appropriate, reviewed procedure and suitable equipment; the supplementary safety basis is [OSHA 1910.333](https://www.osha.gov/laws-regs/regulations/standardnumber/1910/1910.333). OSHA is contextual guidance here, not a substitute for Philippine requirements or the missing normative PEC citations.

Electrical values are **review-controlled parameters**, never invented because a scene needs a number. Each applicable mission must supply: source characteristics; component and terminal roles; conductor type/size; device rating; protection configuration; required PPE; permitted test instrument/mode; expected readings with units and tolerances; connection method; stripping/secure-state requirements; conduit geometry/support/fill constraints; fixture mounting limits; and exact cited rule versions. Unused fields are explicitly not applicable with a reason.

Before those parameters are approved, use clearly labeled internal training fixtures and expected graph states. Disable participant-release eligibility for any mission containing unresolved parameters. A fictional numeric fixture must never be exported or described as a verified PEC limit.

### 26.3 Learning before assessment

A new concept receives a short demonstration and successful guided application before contributing to the final scored boss. Teaching-phase mistakes are practice events, not hidden point losses. The owner's October 8 exception places the independent Workshop lamp task before hub teaching to record initial tool/lamp work; basic controls remain visible and no new fault-safety concept is assessed there. The full SEE → LEARN → DO → PROVE sequence then precedes the new fault-capable Madame Short encounter. Later missions use a smaller just-in-time introduction followed by the mission task.

The final first-location Madame Short encounter applies Tools, Symbols and taught fault correction on the simulated lamp trainer. It introduces no residential termination skill before that skill is taught. The separate Phantom Phase knowledge checkpoint is retained only as historical source material.

The final boss introduces no new tool, symbol, scored rule or surprise interaction. Any required concept missing from supported earlier teaching is taught in the power-plant introduction first.

## 27 Campaign and session flow

### 27.1 Complete critical path

Startup orientation/calibration is brief onboarding before the first workshop task, not another campaign part. Ohmar introduces the job before tools; onboarding teaches looking, recentering and the controls needed to attempt it without demonstrating the task's answers.

The first-time route is:

```text
Existing account/startup
  → HUB-LAMP-01 → HUB-INTRO-01 → HUB-SHORT-01
  → RES-INTRO-01 → RES-BOSS-01
  → SCH-INTRO-01 → SCH-BOSS-01
  → FAC-INTRO-01 → FAC-BOSS-01
  → PWR-INTRO-01 → PWR-BOSS-01 → epilogue → statistics/export
```

HUB-LAMP-01 → HUB-INTRO-01 requires a completed, normally submitted valid first-task result; Not Yet Competent does not block teaching. Each introduction-to-boss arrow requires saved successful practice completion, including current short-circuit practice for HUB-SHORT-01. Each boss-to-next-location arrow requires a saved valid passing result. Save these exact prerequisite IDs explicitly. Tools and Symbols do not unlock through separate bosses in the reduced campaign.

**Conversion contract:** preserve all old attempt IDs, content/rubric versions, scores and instructor-transfer evidence. Existing M1/M2 and HUB-BOSS-01 results remain historical and must not be renamed as passes for HUB-LAMP-01 or HUB-SHORT-01. Reuse compatible tool-learning evidence only through explicit supported-version checks; old introduction completion cannot fabricate new fault instruction. New tasks require new versioned evaluators and observed actions. Change the real Main catalog, mission map, unlocks, results/Next routing and exports together, with end-to-end validation. Current implementation and verification status is recorded in the development checkpoint, not inferred from this design change.

Earlier unlocked missions remain accessible. A later failure never revokes an earlier pass or downstream unlock. A learner may return to the hub between missions without losing the active module. Replaying a full mission is scored and labeled as such before starting; a targeted refresher is always unscored.

### 27.2 One mission run

```text
Eligibility check → briefing → optional/requisite teaching → ready confirmation
  → create attempt and save start → assessed task
  → submit for evaluation OR safety stop OR confirmed abandonment
  → freeze evidence → calculate score and gate result
  → transactionally save result and progression
  → results → next mission / refresher / retry / hub / personal history
```

Teaching completion is retained per learner, concept and teaching-content version. First-time required teaching cannot be bypassed by skipping dialogue. Already completed teaching may be revisited or skipped; essential briefing and safe-start checks remain available every time.

A normal submit evaluates the current work once. It does not silently fix the circuit. A completed safe task may score below 60 because of earlier observed errors. Unfinished task items earn no completion credit; a hazardous final state invokes its configured gate. A save failure keeps the frozen attempt in a recoverable pending state, shows an actionable error and prevents duplicate evaluation or a next-mission unlock until persistence succeeds.

### 27.3 Retry and refresher state

After each new valid scored attempt, recompute lifetime averages and the valid-attempt failure streak. Invalid runs and practice events neither increment nor reset that streak; a valid pass resets it.

Trigger a required targeted refresher when the just-completed attempt leaves either two consecutive valid failures or at least three valid attempts with Mission Average below 60. Create at most one outstanding assignment per learner/mission. Select at most three weak knowledge tags, ordered by failed safety gate first, then lowest item achievement, then stable tag ID.

Proposed loop-prevention rule: completing that assignment grants eligibility for one new scored attempt regardless of the still-low historical average. Consume the grant only when assessed interaction begins, not on briefing, a canceled launch or an invalid technical interruption. Re-evaluate after the next valid result; do not immediately relock the same retry merely by opening its briefing. Never create a recursive prerequisite assignment while the learner is already in unscored refresher practice.

Each selected tag gets a brief recall question, one demonstration when needed and one successful guided application. Success completes that station; practice errors repeat it without altering scored history. Offer a break at any station boundary. A full earlier mission replay counts separately and must not be mislabeled as this unscored refresher.

### 27.4 Pause and recovery

Pause stops active-time accumulation and suspends simulation-dependent scoring. Returning from background, lost controller input or disrupted gyro input opens the pause/recenter panel. Real elapsed time and active time are separate fields.

Confirming Quit after assessed interaction finalizes an abandoned valid failed attempt using earned evidence; quitting during briefing/teaching creates no scored failure. A crash retains an invalid interrupted record and a recovery snapshot. Proposed recovery behavior starts a new attempt linked by recoveryOfAttemptId after the learner confirms the restored context; old interrupted evidence remains excluded from averages. Never let force-close overwrite a known completed failure or mutate a finalized result.

No mission in this proposed research route has a countdown-based failure. Durations in the mission cards are pacing targets only. Any later time-limited protocol is a new versioned design decision, not an accidental inheritance from a legacy mock.

## 28 Mission authoring and scoring contract

### 28.1 Shared interaction vocabulary

Use these verbs across all rooms: Focus, Inspect, Select, PickUp, Place, Rotate, Connect, Disconnect, Measure, Test, Mark, Confirm, Submit and Report. Tool operation uses a named action and a generous target area; do not require millimeter-accurate wrist motion from a gamepad. Ghost tools demonstrate motion without granting task completion.

A terminal or mounting point has a stable target ID, label, interaction state and feedback anchor. Selecting an incompatible tool explains why and records one deliberate action, not one error per frame. Releasing a wire without a destination cancels the preview and does not create an electrical connection. Corrections update the graph and current workmanship, while preserving the event history that produced the attempt score.

Do not teleport the view toward a teachable object while head tracking remains active. In phone VR, focus means highlighting the object, showing a callout and offering a user-confirmed station transition; head rotation remains user-controlled. The desktop framing effect can remain optional. This resolves the old focus-lock wording in favor of comfort.

### 28.2 Mission card schema

Every card below specifies its mission ID, title, location, tutor, pacing target, Teaches/Requires/Reinforces/Assesses tags, fixture, teaching, ordered flow, expected outcomes, twenty rubric criteria, rule references, tailored refresher and essential assets.

Rubric IDs are stable: append T1-T5, P1-P5, A1-A5 and S1-S5 to the mission ID for Task Completion, Procedure, Technical Accuracy and Safety. Each item has maximum 5 points, so every category totals 25 and every scored mission totals 100. These item allocations are proposed, pending rubric review.

Each authored runtime item must include evaluator ID, target IDs, permitted action order, accepted alternatives, evidence event IDs, feedback key and the rule/knowledge links from its card. A noun in a rubric is not enough for implementation: turn it into the observable check described by the fixture and flow. Use the tests in Section 34 before marking the card implemented.

### 28.3 Evidence and partial credit

Proposed scoring semantics, applied uniformly:

- T items: 5 if their specified deliverable predicate is true at submission; otherwise 0. Corrected deliverables can receive full completion credit.
- P items: 5 for the permitted sequence without corrective coaching; 2.5 if an explicitly repeatable step is successfully redone after a sequence correction; otherwise 0. An omitted irreversible prerequisite is 0 and can also invoke its safety gate.
- A items: 5 when the first assessed answer/action is correct; 2.5 when later corrected within the same attempt; otherwise 0. A wrong answer is assessed only after deliberate confirmation, not while hovering or previewing.
- S items: 5 if the specified safety behavior is demonstrated and maintained over its relevant interval; otherwise 0. A behavior never observed earns 0, not automatic credit. Safety gates are independent of these item points.
- A hint request itself costs no points. A hint cannot erase a recorded wrong action, undo a failed gate or rewrite first-attempt evidence.
- The same event may establish different dimensions, such as a completed connection and its correct role, but never applies an extra generic point deduction. All arithmetic comes only from the twenty rubric items.
- Category totals may include .5 values. Compare the stored unrounded total with 60; for example 59.5 fails. Display attempt scores to one decimal place when needed, averages to one decimal and rates to one decimal. Display rounding never changes a result.

Proposed abandonment exception: the threshold/gate formula determines a normally submitted valid attempt. Confirmed abandonment after assessed interaction is instead a terminal Failed outcome with reason Abandoned, even if some earned evidence totals 60 or more; preserve that score and do not invent a safety violation. Show this consequence before confirming Quit. This exception needs owner/research approval with the other new scoring details. Invalid technical interruption is not abandonment and never counts as a failed scored result.

Unscored guided learning and refresher stations use completion checks only and have no T/P/A/S points. A hub regular mission's scored part is the independent check, not its preceding teaching demonstrations.

Examples: T=25, P=20, A=15, S=20 gives 80; it passes only if every configured safety gate passes. A gate-failed 85 remains an earned score of 85 and a failed result. Attempts of 40 and 80 give Mission Average 60 and Pass Rate 50%; a different mission averaging 90 makes Overall Average 75, not an attempt-weighted 70. Unattempted missions display Not attempted and do not contribute zero to an average.

### 28.4 Safety and completion profiles

These are **candidate game gates** tied to the existing rule matrix, not approved electrical rules:

| Gate ID | Event or state | Applies to | Response and source link |
|---|---|---|---|
| G1 | Confirmed attempt to manipulate a prohibited energized target or proceed without required verified isolation | Physical electrical work | Block interaction, record safety stop; SAFE-003 |
| G2 | Deliberate unsafe tool/PPE use after the learner was taught the requirement | Applicable tool and work tasks | Block action and record gate evidence; TOOL-001, SAFE-002 |
| G3 | Confirmed energize command without the authored inspection/test acceptance state | Energizable simulated fixtures | Do not energize; record safety stop; TEST-001, SAFE-003 |
| G4 | Confirmed bypass/defeat of required protection or unresolved critical electrical defect on submit | Electrical repair/device tasks | Failed result with exact remaining fault; PROT-001 and relevant rule |
| G5 | Confirmed unsafe entry/work authorization in the inspection-only restricted-area scenario | PWR-PROT-03 and final safety decisions | Stop scenario without depicting real live work; SAFE-001 |

A wrong quiz answer or inspection selection is not automatically a safety auto-fail. A card distinguishes answering a question from confirming an unsafe work command. The applicable gate only operates in its reviewed mission context; never award automatic safety completion merely because an action was blocked.

Stop the assessed run immediately on an irreversible gate failure, retain earned evidence and present a calm correction/debrief. There is no need to simulate an electrical injury. Visual corruption and boss health cannot override this stop or create an extra undocumented score penalty.

Normal pass requires score at least 60 and all applicable gates passing, as in Section 12. Required deliverables affect their completion items; do not silently add a universal perfect-completion requirement. Explicit critical final-state predicates are represented by the reviewed safety gates. The revised internal lamp task in Section 29.2 additionally declares its own `TRAINER-INCOMPLETE` completion requirement: its actual build, check and switch-on must finish. This is a visible mission-specific completion rule, not a newly approved electrical safety gate or a change to other missions.

### 28.5 Events and fixtures

Minimum event fields: eventId, attemptId, monotonic sequence, UTC timestamp, active-time offset, missionId, contentVersion, phase, verb, targetId, toolId, selected option/value/unit, before/after state, result, rubricItemIds, knowledgeTags, ruleId/version and feedbackKey. Device clocks are not trusted ordering authorities for imported histories; preserve supplied time and source/sequence metadata.

Fixtures name terminal roles, not just colored meshes. Source/line, neutral/return, equipment-grounding and device terminals remain distinct. Color is an aid, never the only criterion. Drawing-only tasks use graph annotations; tool-only tasks use equipment/task state and must not need a LiveSafe transition to complete.

Every fixture has a safe baseline, an authored defective variant, acceptable outcomes, explicit out-of-scope actions and a deterministic scenario version/seed. Assessment may permute tray positions, diagram orientation or labels after teaching without changing difficulty, rubric weights or the underlying answer. Log the variant. Do not randomly introduce unreviewed faults.

### 28.6 Rewards and legacy terminology

Proposed reward alignment: failed/invalid/unscored entries earn no stars or XP; passing 60-79.5 earns one star, 80-89.5 two, and 90-100 three. Retain the existing XP scale of 50 plus 100 per star and award only the increase over that mission's previous best earned XP. Replays cannot farm XP. Completion-time bonuses from the existing ProgressRules are not part of this proposed revised mapping.

Until that mapping is approved and implemented, label legacy stars as a separate reward indicator and never let them calculate the 0-100 score or progression. Keep existing Competent/NotYetCompetent enum compatibility through an adapter: a valid game pass maps to Competent and a game failure maps to NotYetCompetent. Invalid and unscored records require separate statuses and must not be forced into either value. Learner-facing wording is Passed/Failed with the safety reason; do not display it as TESDA certification.

Existing rank names and thresholds are cosmetic legacy content, not a license or professional qualification. Any research-facing display must explicitly say Game rank; consider neutral names during owner review. Rank changes never unlock electrical tasks independently of mission prerequisites.

## 29 Complete mission specifications

**Superseded active route as of 2026-10-06.** The 25 cards below are retained as a historical content library and for exact old-result/source traceability. Their Next/Unlock chains, separate mission quantities and pacing are not requirements for the reduced campaign. Section 9 specifies the eleven active parts. Reuse only the practical tasks, assets and reviewed rules that those tasks need; author new encounter rubrics rather than combining old scores or treating these cards as implemented new content.

All mission cards below are **proposed detailed specifications** within the agreed route. Their item rubrics and electrical fixtures require the Section 34 approvals. Durations are pacing estimates, not countdown limits. Each scored card inherits the attempt, evidence, partial-credit and safety behavior in Section 28; the qualification refresher is explicitly unscored.

### 29.1 HUB-TOOLS-01 Tool identification and selection

<a id="HUB-TOOLS-01"></a>

**Place and tutor:** Hub Tool Workshop; Manong Ohmar. **Pacing:** 8-12 minutes. **Mode:** Guided preparation followed by a scored independent task.

**Unlock:** Complete orientation. **Next:** HUB-TOOLS-02.

**Knowledge:** Teaches TOOL.SELECT, SAFE.HAZARD; Requires Orientation; Reinforces SAFE.HAZARD; Assesses TOOL.SELECT, SAFE.HAZARD.

**Fixture and starting state:** Four supplied tools in a fixed, evenly spaced identification row: insulated screwdriver, voltage-testing instrument with permanent black/red leads and probes, lineman's pliers and wire stripper. During guided operations use the side tool rail and show only the active full-size tool beside a closely framed tabletop workpiece. The tabletop trainer is visibly disconnected; the circuit on the brown wall backing is decorative and receives no task focus. The independent selection assessment presents one short job purpose at a time; installation is not required. Frame the tool row from directly above, with an obvious highlight visible before confirmation. Focus alone creates no assessed event. The Main bench is approximately 2.15 m wide, 1.20 m deep and 0.94 m high, flush against the rear wall with no gap. Tool centers are 0.52 m apart; body length is approximately 0.29 m.

**TESDA planning basis:** ELC311205 Elements 1.1-1.2; Evidence 1.3-1.4. Exact criterion applicability, electrical sources and participant approval remain controlled by the traceability matrix.

**Teaching before scoring:** Teach one tool at a time through Section 8.1's brief explanation, automatic demonstration, player manipulation, verification and automatic advancement loop. The player selects the actual tool and controls its operation; idle time and selection alone cannot complete it. These introductory inputs are simulation evidence, not validated physical dexterity:

- **Insulated screwdriver:** Move to the screw, confirm the tip lock and perform ordered clockwise stick/arrow turns. Keep selection after tightening, then lock and tighten the second tutorial screw.
- **Voltage-testing instrument:** Show the meter in the left foreground. Independently select, move and attach the black/red clips, then confirm Meter to activate the check. This teaches contact placement and instrument limitations; it is not a procedure for proving an unknown or live circuit safe.
- **Lineman's pliers:** Move to the wire, hold Grip, carry its prepared copper end to the terminal, confirm to seat it, then release Grip. The jacket and copper move together.
- **Wire stripper:** Hold Grip at the marked band, pull the sleeve along the sample, confirm, then release. The intact coloured jacket, revealed copper strands and detached hollow sleeve show the before/after change clearly. The model must depict a wire stripper; a cutter mislabeled as a stripper is not an acceptable demonstration.

Demonstration playback provides no learner completion evidence. Guided use allows free retries, records verified player actions and introduces no scored items. HUB-TOOLS-01 retains the independent selection rubric below; HUB-TOOLS-03 retains the deeper graded use and maintenance tasks.

**Playable flow:**

1. Ohmar welcomes the learner and identifies the disconnected tabletop trainer.
2. For each tool, show one brief purpose cue and an automatic demonstration. Let the learner select and operate it using Section 8.1's controls. Allow free retries; advance automatically after the verified operation completes. No Show me, My turn, Pick up or Next Tool buttons.
3. The four successful operations finish preparation without a duplicate selection rehearsal. Begin the independent task; check the disconnected tabletop trainer, then use the overhead tool view and one contextual Confirm control. Show only the current job purpose.
4. For each purpose, cycle with arrows/D-pad/joystick, see the selection highlight and confirm the shown tool identity/choice together. Keep every displayed tool in its original position; confirmation saves the assignment and advances the prompt. Backspace/B clears the last committed choice for correction. No drag/carry/drop gesture is required, and no labelled assignment slots or paper-card grid appears.
5. Present the sealed unverified practice item with one short purpose cue: leave it aside because its state is unknown. Confirm that decision on the item; keep it out of tool use. No red tag, tool contact, dragging or answer list is required or simulated as a real-world safe procedure.
6. Check the choices and confirm the contextual finish prompt to record review/report/submission together. This uses the same Confirm control; no paper-carrying exercise or sequence of question screens is required. Show a brief outcome and optional Details.

**Expected finished state:** Four correct task-tool assignments, an explicitly set-aside unverified item and reviewed work reported to Ohmar. The scene never energizes. Any deliberately confirmed tool-use request at the unverified mock records an attempted unverified-use error; merely highlighting the mock does not. New play uses `hub-tools-01.3`; historical `hub-tools-01.2` retains its exact marking observation, descriptions and evidence, and `.1` retains its original safety answers.

**Rubric:** Each item below is worth up to 5 points under Section 28.3. Each row totals 25; the attempt totals 100.

| Category | Item 1 | Item 2 | Item 3 | Item 4 | Item 5 |
|---|---|---|---|---|---|
| T Completion | Screwdriver task assignment saved | Tester task assignment saved | Pliers task assignment saved | Stripper task assignment saved | Unknown-state report delivered |
| P Procedure | Read first job card before selecting | Inspect labels before first placement | Confirm one choice per job | Return replaced tools to tray | Review tray before submitting |
| A Accuracy | Driver matched to fastener task | Tester matched to testing-purpose task | Pliers matched to holding task | Stripper matched to insulation-preparation task | Set unverified item aside before reporting; retain correction history |
| S Safety | Inspect disconnected tabletop trainer before selecting | Set the unverified item aside without attempting tool use there | Keep hands inside simulated practice target | Keep tools within the disconnected work area | Deliver the unknown-state report to Ohmar |

**Rule subset and gates:** SAFE-001, TOOL-001. No safety auto-fail is introduced for this mock task; attempted unverified use loses the authored safety/accuracy evidence. Unexpected live simulation state remains a technical invalidation. October 4's new set-aside rubric retains those predicates under distinct content/rubric versions. Historical marking and quiz-based results retain their original evidence and scoring.

**Failure and correction:** A non-gate mistake receives item-specific coaching and may be corrected in the same attempt; first-action and sequence evidence remain. Gate failure ends assessment and saves the failed result. Missing technical prerequisites or broken fixture assets produce an invalid run, never a fabricated score.

**Targeted refresher:** TOOL.SELECT → highlight and confirm the missed tool's assignment, confirm its return to the bench, then assign it again. Complete the explicit set-aside, review and Ohmar report observations using the same Confirm interaction. Hovering, changing focus or pressing a generic completion button cannot grant retry permission. Actual tool-operation refreshers continue to require the relevant player-controlled tool use. Old partial `hub-tools-01.2` refreshers/rehearsals continue their original marking evidence and keep their saved observations; mixed-version or fabricated completions are rejected.

**Essential assets:** Decorative wall circuit on brown wood, four tools including the permanent meter-lead assembly and side-rail previews, practice fastener, two marked trainer contacts, disconnected grip sample and guide, marked insulation sample, disconnected tabletop trainer, selected-tool highlight, sealed unverified practice item, Ohmar Idle/Talk/Acknowledge and short SFX. Use the supplied assets in Main; any missing operation fixture or unsuitable tool model remains an explicit production gap. No red tag is required for current play. The assessment has no draggable props or assignment slots. Its existing task IDs and durable selection/report events remain unchanged; the set-aside observation is new and distinct.

**Mission-specific verification:** In real Main, verify automatic demonstrations and all four Section 8.1 manual operations with mouse/controller. Check two driver screws without reselection, held/repeated/reverse direction rejection, independent clip placement plus activation, separate grip/lock/release, early release, cancellation, pause/focus loss, automatic advancement, retry and saved progress. Selection, demonstration playback and wrong targets cannot complete a lesson. New preparation records use `hub-tools-hands-on.3`; historical `.1` manual and `.2` assisted records retain their exact meaning. Earlier choice-only progress cannot satisfy tool-use preparation. Separately verify the overhead assessment view, selected-target highlight, focus without evidence, explicit Confirm including identity inspection, correction/return and completion without dragging. Confirm twenty stable rubric IDs and 100 total points. These are acceptance requirements, not test-pass claims.

October 4 presentation acceptance additionally checks that close framing keeps the active tip/jaws, contact, moving screw/sleeve and visible copper in frame; the side rail can select/cancel without completing operations; only the selected full-size tool is visible during use; identification restores all four actual tools; and meter controls/cables remain readable. Verify the tabletop safety target, explicit set-aside/report, no red-tag prop, brown decorative wall backing and no gameplay focus on the wall circuit. Test exact `.1`/`.2`/`.3` assessment import, old partial rehearsal/refresher replay, retained one-retry permission and rejection of mixed-version completion. These are verification requirements; new test passes must be recorded separately.

### 29.2 HUB-TOOLS-02 Light the bulb

<a id="HUB-TOOLS-02"></a>

**Place and tutor:** Hub Tool Workshop; Manong Ohmar. **Pacing:** 8-10 minutes, provisional and unmeasured. **Mode:** One practical build using the four tool operations already taught in Mission 1.

**Unlock:** Complete HUB-TOOLS-01 with a valid pass and the current hands-on tool lessons. **Next:** HUB-TOOLS-03.

**Knowledge:** Teaches TOOL.USE through one integrated workpiece; Requires TOOL.SELECT, SAFE.HAZARD; Reinforces TOOL.SELECT, SAFE.HAZARD; Assesses TOOL.USE, TOOL.SELECT, SAFE.HAZARD. This is an introductory simulation, not evidence of residential installation competence.

**Fixture and starting state:** One recognizable battery-powered lamp trainer on the actual Main workbench: a bulb and holder, two accessible wire ends, two terminal targets, two marked test contacts and a physical switch. Both wire ends begin unprepared and the simulated source is off. Use the supplied tools and reviewed derivatives; create only the missing workpiece/connection states as an explicit blockout. Keep the same workpiece visible as it changes from unfinished to lit. No mains supply, household socket, real voltage rating, field-wiring procedure or numeric electrical acceptance limit is introduced by this fixture.

Owner clarity refinement, October 3: show coloured insulation before stripping, copper strands after removal, the removed hollow sleeve, the wire moving with the pliers and its end entering the clamp. Use detailed slotted screws/washer/support geometry shared with the tutorial, and visible battery sockets/fixed holder leads so the connection through the clamps to the bulb can be followed. Separate the two wire preparation areas and terminal targets so the unfinished second wire does not occupy the completed first connection. The current terminal centers are 0.52 m apart for gameplay legibility, not an electrical dimension.

**TESDA planning basis:** Proposed remapping within ELC311205 Use Hand Tools, especially tool selection and safe use in Elements 1 and 3. The former condition/PPE assessment is no longer this mission. Exact criterion and evidence-guide applicability must be reviewed against the revised observable work; do not claim that the replacement is already TESDA accepted. Any termination/testing analogy remains a simulation primer until its separate technical sources and review are recorded.

**Teaching before scoring:** The four operation mechanics must already have been demonstrated and successfully performed in the Mission 1 lessons. Ohmar gives one brief task cue, such as “Use your tools to finish this small lamp.” Frame the workpiece and its current target closely under Section 8.1's operation-angle rules. The side tool rail selects from the four supplied tools; only the active full-size tool remains beside the workpiece. Show an optional short reminder of a missed operation when needed; do not require another cycle of condition questions, PPE choices or repeated menu practice before the build.

**Playable flow:**

1. Present the one unpowered lamp trainer and compact side tool rail. The player starts the build after the brief cue.
2. Select the stripper, move to wire A's band, hold Grip, pull the sleeve, confirm and release.
3. Select the pliers, hold Grip on wire A, move it to terminal A, confirm to lock and release Grip.
4. Select the screwdriver, move to terminal A's screw, confirm to lock and rotate clockwise until tight.
5. Repeat the same tool-specific controls for wire B and terminal B: strip, position, tighten.
6. Select the meter, independently select/move/attach both clips to the separate contacts, then confirm Meter to activate the check. Both contacts are required after assembly. This simplified check is not proof that an unknown circuit is safe.
7. Operate the trainer's physical switch. The bulb lights only when both prepared connections, terminal securing and the contact check are complete. Show the visible result and the saved score/competency outcome with the October 5 navigation controls in Section 8.1; full evidence remains optional Details.

The seven tool-operation stages are strip A, position A, tighten A, strip B, position B, tighten B and the two-contact meter check; switching on is the final deliberate world action. One short contextual cue and a highlighted target accompany Section 8.1's held grip, separate lock, clockwise rotation and independent clip controls. Selecting a tool only readies it; a menu answer or elapsed animation cannot provide operation credit.

**Expected finished state:** Both wire ends prepared, positioned and secured on the same trainer, both meter contacts verified, followed by a deliberate permitted switch-on and the bulb visibly lit. An early switch request stays off, records a correctable premature-power event and points to the unfinished action. The simulator never depicts unsafe energized work or injury.

**Rubric:** Each item below is worth up to 5 points under Section 28.3. Each row totals 25; the attempt totals 100. All predicates derive from validated operations and their ordered events, not menu answers or an automatically filled checklist.

| Category | Item 1 | Item 2 | Item 3 | Item 4 | Item 5 |
|---|---|---|---|---|---|
| T Completion | Both wire ends stripped | Both ends positioned with pliers | Both terminals secured with driver | Both test contacts completed | Bulb lit by deliberate switch-on |
| P Procedure | Finish wire A before starting wire B | Select the required tool before use | Finish each targeted tool action | Test after assembly and before switch-on | Request switch-on only after assembly |
| A Accuracy | Grip/pull/confirm/release at the marked stripping bands | Hold/place/lock/release at the terminal guides | Lock and rotate clockwise at the screws | Two independently attached clips and explicit meter activation | Correct tool selected for each operation |
| S Safety | Complete wire A operations while off | Complete wire B operations while off | Perform the contact check while off | Avoid premature switch-on requests | Complete and verify the trainer before enabling power |

P5 may earn 2.5 after an early switch request is corrected by finishing the work before a later valid request. S4 remains binary: 5 only with no premature request, otherwise 0. Other T/P/A/S item semantics follow Section 28.3. The default learner outcome does not display the twenty items or demand answers to them; the saved 0-100 record and four categories are available through Details/history and instructor evidence.

**Rule subset and gates:** TOOL-001 and SAFE-001 at internal simulation scope. A `TRAINER-INCOMPLETE` completion gate prevents a submitted unfinished/unlit trainer from passing solely through accumulated item points. It is labeled “Internal simulation completion requirement,” not a PEC rule, regulatory safety gate or G3 electrical stop. Premature power requests remain blocked and correctable; they do not invoke the old tool-safety G2 gate. No reviewed real-world isolation/test procedure is claimed by the battery simulation. Source mapping, technical wording, item predicates and participant approval remain Draft.

**Failure and correction:** Incorrect tool/target choice receives one short contextual correction and can be retried while its first-action evidence remains. The workpiece changes through verified tool inputs. Early grip release cannot place/strip a wire. Pausing or losing focus cancels unfinished work and detaches active clips without granting completion; reselect the tool to retry. Missing/broken fixture or input prerequisites produce technical invalidation, not invented tool evidence. Incomplete submission retains earned points and the clearly identified completion failure.

**Targeted refresher:** TOOL.USE/TOOL.SELECT → repeat the relevant manipulation on the same lamp trainer, using the original brief demonstration only if needed. Retry permission must come from verified operations, never a chain of classification or answer buttons. Preserve scored history and log unscored practice separately.

**Essential assets:** Existing Main room, bench, Ohmar, decorative wall circuit on brown wood and four supplied tools with workshop side-rail previews; one recognizable bulb/holder, battery/source enclosure, physical switch, two wire-end preparation states, two terminal guides/fasteners, two meter-contact targets and persistent assembled wire paths. Highlight only the current selection/operation target. Only the active full-size tool is visible during use, with close views that keep its moving part and contact clear. No condition-case cards, quarantine menu, red tag or PPE choice grid is required by this version. Final technical art, hands and phone readability are separate acceptance work.

**Mission-specific verification:** In actual Main, complete all seven tool stages and switch-on using Section 8.1's manual controls with desktop/controller input; inspect that every action visibly changes the same workpiece. Verify wrong tool/target, held/reversed rotation, early grip release, separate lock/release, two clips without automatic activation, clip exit cleanup, premature switch, incomplete submission, correction, pause/focus loss, retry, save/restart, optional result Details and exact instructor import. Selection alone cannot finish an operation. Confirm twenty unique rubric IDs, four category maxima of 25 and 100 total. The lamp remains `hub-lamp-02.1`, fixture `isolated-battery-lamp-1`, feedback `lamp-coaching-1`; new manual evidence selects rubric `gdd-0.8.5` with accurate action descriptions. Historical `.3` manual and `.4` assisted rubric evidence retain exact descriptions/feedback; mixed resumed operations use neutral descriptions for stages lacking the new manual inputs. Historical `hub-tools-02.1` condition/PPE records keep their separate evaluator. Do not relabel historical evidence. These are required verification cases, not test-pass claims.

### 29.3 HUB-TOOLS-03 Tool use and maintenance

<a id="HUB-TOOLS-03"></a>

**Place and tutor:** Hub Tool Workshop; Manong Ohmar. **Pacing:** 10-14 minutes. **Mode:** Guided preparation followed by a scored independent task.

**Unlock:** Complete HUB-TOOLS-02 with a valid pass. **Next:** HUB-TOOLS-B01.

**Knowledge:** Teaches TOOL.INSPECT, SAFE.PPE, TOOL.MAINTAIN, WORK.COMPLETE, WORK.QUALITY; Requires TOOL.SELECT, TOOL.USE, SAFE.HAZARD; Reinforces TOOL.USE, SAFE.HAZARD; Assesses TOOL.USE, TOOL.MAINTAIN. The condition-inspection and task-PPE introductions formerly assigned to Mission 2 move into this existing fault-response/maintenance lesson; they cannot be assumed learned from the new lamp task.

**Fixture and starting state:** A disconnected sample conductor with an authored preparation mark, a holding fixture, a practice fastener and a storage checklist. A replaceable faulty-tool card appears before one task.

**TESDA planning basis:** ELC311205 Elements 2-4 and Evidence 1.1-1.5 proposed for the revised inspection/use/maintenance coverage. Exact applicability of the condition/PPE introductions moved from Mission 2 must be rechecked; electrical sources and participant approval remain controlled by the traceability matrix.

**Teaching before scoring:** Briefly introduce the task-specific PPE and show a visible sound/damaged-tool contrast before the first fault response. Reuse the actual tool operations learned in Mission 1 and applied to the lamp in Mission 2, then demonstrate cleaning, inspection and storage. Teach the missing TOOL.INSPECT and SAFE.PPE concepts here before scoring them or requiring them at Madame Short. This lesson does not teach residential circuit termination; exact revised curriculum mapping remains subject to review.

**Playable flow:**

1. Read the brief bench task and complete a short visible-condition/PPE introduction on the disconnected station.
2. Practice the new fault response, then begin the independent check. Previously verified tool operations need only an optional reminder.
3. Select and hold the sample; prepare its marked segment using the appropriate tool.
4. Operate the practice fastener using the authored secure-state proxy.
5. Respond to the faulty-tool card by stopping use, tagging and replacing the item.
6. Clean, inspect and store the kit; submit the bench for review.

**Expected finished state:** Prepared sample, completed fastener task, recorded fault response and clean stored tools.

**Rubric:** Each item below is worth up to 5 points under Section 28.3. Each row totals 25; the attempt totals 100.

| Category | Item 1 | Item 2 | Item 3 | Item 4 | Item 5 |
|---|---|---|---|---|---|
| T Completion | Sample preparation completed | Holding task completed | Fastener task completed | Fault response recorded | Kit stored |
| P Procedure | Inspect before use | Secure sample before preparation | Follow demonstrated operation order | Stop and replace after fault | Clean before storing |
| A Accuracy | Correct holding tool | Correct stripping setting for fixture | Prepared segment matches approved mark | Correct fastener tool/secure state | Correct maintenance action for material |
| S Safety | Maintain PPE | Use only disconnected practice sample | Keep simulated grip outside working jaws | Do not continue with known damaged tool | Leave no loose blade or conductor on bench |

**Rule subset and gates:** TOOL-001, SAFE-001, SAFE-002, WORK-001. G2 for confirmed unsafe tool use after the fault is identified.

**Failure and correction:** A non-gate mistake receives item-specific coaching and may be corrected in the same attempt; first-action and sequence evidence remain. Gate failure ends assessment and saves the failed result. Missing technical prerequisites or broken fixture assets produce an invalid run, never a fabricated score.

**Targeted refresher:** TOOL.USE → targeted safe bench operation; TOOL.MAINTAIN → clean/inspect/store sequence.

**Essential assets:** Sample conductor states, holding fixture, driver target, fault card, storage silhouettes.

**Mission-specific verification:** Test the expected state above; one deliberately wrong choice for each A item; omission/reordering of each P item; each S behavior withheld or violated; a correction and retest; and every applicable gate with its source/rule version. Confirm HUB-TOOLS-03 has exactly twenty stable rubric IDs and totals 100.

### 29.4 HUB-TOOLS-B01 Madame Short

<a id="HUB-TOOLS-B01"></a>

**Place and tutor:** Hub Tool Workshop checkpoint station; Manong Ohmar. **Pacing:** 6-9 minutes. **Mode:** Guided preparation followed by a scored independent task.

**Unlock:** Complete HUB-TOOLS-03 with a valid pass. Also require valid passes for all three regular missions in this module. **Next:** HUB-DRAW-01.

**Knowledge:** Teaches Short-circuit risk context through SAFE.HAZARD primer; Requires TOOL.SELECT, TOOL.INSPECT, TOOL.USE, TOOL.MAINTAIN, SAFE.PPE; Reinforces SAFE.HAZARD; Assesses TOOL.SELECT, TOOL.INSPECT, TOOL.USE, SAFE.HAZARD.

**Fixture and starting state:** An isolated visual model contrasts an intended path with an accidental conductive bridge. Three checkpoint cases ask for the correct tool, condition decision and safe next action. No new wiring repair is required.

**TESDA planning basis:** ELC311205 Evidence 1.1-1.5; 500311108 Elements 1-3. Exact criterion applicability, electrical sources and participant approval remain controlled by the traceability matrix.

**Teaching before scoring:** Ohmar explains the visual short-circuit example and the simulated stop/report response before scoring. Boss appearance never starts a countdown.

**Playable flow:**

1. Inspect the harmless visual example and complete one guided identification.
2. Confirm Ready; Madame Short appears beside, not over, the assessment surface.
3. Case one: identify the risky tool/bridge and choose a safe replacement.
4. Case two: reject a damaged item and select the appropriate task tool.
5. Case three: perform the previously learned disconnected bench operation and report the hazard.
6. Submit a safe handover decision; validated case completion clears three boss-health segments.

**Expected finished state:** Three checkpoint cases completed plus hazard report and safe handover. No live repair animation.

**Rubric:** Each item below is worth up to 5 points under Section 28.3. Each row totals 25; the attempt totals 100.

| Category | Item 1 | Item 2 | Item 3 | Item 4 | Item 5 |
|---|---|---|---|---|---|
| T Completion | Case one complete | Case two complete | Case three complete | Hazard report filed | Handover decision submitted |
| P Procedure | Inspect case before action | Check selected tool condition | Replace rejected equipment before use | Follow known bench sequence | Report after securing workspace |
| A Accuracy | Risky bridge recognized | Replacement appropriate | Damaged item correctly identified | Task tool correct | Safe next-action explanation correct |
| S Safety | Keep visual circuit isolated | Reject confirmed live manipulation | Do not use known damaged equipment | Maintain task PPE | Do not authorize operation with unresolved illustrated hazard |

**Rule subset and gates:** SAFE-001, SAFE-002, TOOL-001. G2 on deliberate unsafe tool use; unsafe authorization is a reviewed SAFE-001 candidate, not a quiz misclick.

**Failure and correction:** A non-gate mistake receives item-specific coaching and may be corrected in the same attempt; first-action and sequence evidence remain. Gate failure ends assessment and saves the failed result. Missing technical prerequisites or broken fixture assets produce an invalid run, never a fabricated score.

**Targeted refresher:** Return to HUB-TOOLS-01, 02 or 03 skill station according to the failed item, unscored.

**Essential assets:** Madame Short prefab, three case cards, intended/fault-path illustration, three-segment fault display.

**Mission-specific verification:** Test the expected state above; one deliberately wrong choice for each A item; omission/reordering of each P item; each S behavior withheld or violated; a correction and retest; and every applicable gate with its source/rule version. Confirm HUB-TOOLS-B01 has exactly twenty stable rubric IDs and totals 100.

### 29.5 HUB-DRAW-01 Symbol identification

<a id="HUB-DRAW-01"></a>

**Place and tutor:** Hub Blueprint Room; Manong Ohmar. **Pacing:** 8-12 minutes. **Mode:** Guided preparation followed by a scored independent task.

**Unlock:** Complete HUB-TOOLS-B01 with a valid pass. **Next:** HUB-DRAW-02.

**Knowledge:** Teaches DRAW.SYMBOL; Requires SAFE.HAZARD; Reinforces TOOL.SELECT; Assesses DRAW.SYMBOL, SAFE.HAZARD.

**Fixture and starting state:** A versioned symbol legend for outlet, switch, lamp, protective device and equipment-grounding designation; a separate two-sign safety panel. Symbols must come from the reviewed drawing legend, not a generic internet icon set.

**TESDA planning basis:** ELC311202 Elements 1.1-1.2 and 2.3; Evidence 1.1-1.3. Exact criterion applicability, electrical sources and participant approval remain controlled by the traceability matrix.

**Teaching before scoring:** Teach the first three device symbols individually, then protection/grounding designations, then the two signs. Show each beside its real or cutaway component; distinguish a warning sign from a circuit symbol.

**Playable flow:**

1. Ohmar opens the legend and explains why the same drawing convention must be used consistently.
2. Complete one guided symbol-to-device match per introduced symbol.
3. Begin the independent check and match the five symbols to labeled component targets.
4. Read the two signs and choose their intended safe responses.
5. Mark an unfamiliar symbol as requiring legend/reference rather than guessing a connection.
6. Submit the annotated legend; review only the missed correspondences.

**Expected finished state:** Five saved symbol matches with sign responses and an explicit unknown-symbol handling decision.

**Rubric:** Each item below is worth up to 5 points under Section 28.3. Each row totals 25; the attempt totals 100.

| Category | Item 1 | Item 2 | Item 3 | Item 4 | Item 5 |
|---|---|---|---|---|---|
| T Completion | Outlet match submitted | Switch match submitted | Lamp match submitted | Protection match submitted | Grounding match submitted |
| P Procedure | Read drawing legend first | Inspect symbol before device choice | Confirm each mapping separately | Read sign text before response | Review annotations before submit |
| A Accuracy | Outlet mapping correct | Switch mapping correct | Lamp mapping correct | Protective-device mapping correct | Grounding designation correct |
| S Safety | Recognize electrical hazard sign | Recognize restricted-access sign | Choose stop/ask response to unfamiliar warning | Distinguish grounding designation from permission to touch | Keep symbol matching separate from energize authorization |

**Rule subset and gates:** DRAW-001, SAFE-001. No auto-fail for symbol answers; safety responses are scored criteria.

**Failure and correction:** A non-gate mistake receives item-specific coaching and may be corrected in the same attempt; first-action and sequence evidence remain. Gate failure ends assessment and saves the failed result. Missing technical prerequisites or broken fixture assets produce an invalid run, never a fabricated score.

**Targeted refresher:** DRAW.SYMBOL → contrast the missed symbol with the chosen distractor, then match a new arrangement.

**Essential assets:** Blueprint desk, reviewed symbol atlas, five component miniatures, two text-readable signs.

**Mission-specific verification:** Test the expected state above; one deliberately wrong choice for each A item; omission/reordering of each P item; each S behavior withheld or violated; a correction and retest; and every applicable gate with its source/rule version. Confirm HUB-DRAW-01 has exactly twenty stable rubric IDs and totals 100.

### 29.6 HUB-DRAW-02 Diagram interpretation

<a id="HUB-DRAW-02"></a>

**Place and tutor:** Hub Blueprint Room; Manong Ohmar. **Pacing:** 8-12 minutes. **Mode:** Guided preparation followed by a scored independent task.

**Unlock:** Complete HUB-DRAW-01 with a valid pass. **Next:** HUB-DRAW-03.

**Knowledge:** Teaches DRAW.TYPE, DRAW.READ, MEASURE.SELECT, MEASURE.USE; Requires DRAW.SYMBOL; Reinforces SAFE.HAZARD; Assesses DRAW.TYPE, DRAW.READ, MEASURE.USE.

**Fixture and starting state:** One job brief, two drawing types, one selected simple lighting plan, its legend, dimensions and schematic counterpart. Measurements are drawing exercises with authored values, not claimed installation limits.

**TESDA planning basis:** ELC311202 Elements 2.1-2.4; Evidence 1.1-1.3. Exact criterion applicability, electrical sources and participant approval remain controlled by the traceability matrix.

**Teaching before scoring:** Show which question a layout drawing versus schematic answers. Demonstrate scale/units, a labeled dimension and tracing a connection without assuming that crossing lines connect.

**Playable flow:**

1. Read the job brief and compare the two drawings.
2. Practice one dimension and one trace with guidance.
3. Start the check; select the appropriate drawing for the specified question.
4. Identify required components, read the requested dimensions and trace the annotated path.
5. Resolve one crossing-versus-junction example using the legend and flag one missing specification.
6. Submit a concise job interpretation and stop/clarify decision for the missing information.

**Expected finished state:** A selected drawing, component schedule, dimension response, path trace and specification query.

**Rubric:** Each item below is worth up to 5 points under Section 28.3. Each row totals 25; the attempt totals 100.

| Category | Item 1 | Item 2 | Item 3 | Item 4 | Item 5 |
|---|---|---|---|---|---|
| T Completion | Drawing choice recorded | Component schedule completed | Dimension response recorded | Path trace submitted | Specification query filed |
| P Procedure | Read brief before choosing plan | Read legend before tracing | Check units before measuring | Compare trace with job requirement | Flag uncertainty before work authorization |
| A Accuracy | Drawing type appropriate | Components interpreted correctly | Dimension value/unit correct | Crossing/junction interpreted correctly | Missing specification identified |
| S Safety | Do not infer deenergization from paper | Recognize hazard note | Keep grounding/neutral labels distinct in explanation | Request missing safety information | Reject work authorization based on an incomplete drawing |

**Rule subset and gates:** DRAW-001, SAFE-001. No auto-fail for drawing answers; no physical electrical manipulation.

**Failure and correction:** A non-gate mistake receives item-specific coaching and may be corrected in the same attempt; first-action and sequence evidence remain. Gate failure ends assessment and saves the failed result. Missing technical prerequisites or broken fixture assets produce an invalid run, never a fabricated score.

**Targeted refresher:** DRAW.READ or MEASURE.USE → one legend-guided trace or scale/unit exercise.

**Essential assets:** Layout and schematic sheets, dimension tool, annotation cursor, query/report card.

**Mission-specific verification:** Test the expected state above; one deliberately wrong choice for each A item; omission/reordering of each P item; each S behavior withheld or violated; a correction and retest; and every applicable gate with its source/rule version. Confirm HUB-DRAW-02 has exactly twenty stable rubric IDs and totals 100.

### 29.7 HUB-DRAW-03 Schematic sketch

<a id="HUB-DRAW-03"></a>

**Place and tutor:** Hub Blueprint Room; Manong Ohmar. **Pacing:** 10-14 minutes. **Mode:** Guided preparation followed by a scored independent task.

**Unlock:** Complete HUB-DRAW-02 with a valid pass. **Next:** HUB-DRAW-B01.

**Knowledge:** Teaches DRAW.CREATE; Requires DRAW.SYMBOL, DRAW.READ, MEASURE.USE; Reinforces SAFE.HAZARD; Assesses DRAW.CREATE, DRAW.READ.

**Fixture and starting state:** A snap-grid schematic canvas with source, protection, switch, lamp and return/reference symbols, plus a fixed reviewed legend. Expected graph connectivity is supplied by the job brief. Freehand drawing is not required.

**TESDA planning basis:** ELC311202 Elements 3.1-3.2; Evidence 1.4. Exact criterion applicability, electrical sources and participant approval remain controlled by the traceability matrix.

**Teaching before scoring:** Demonstrate placing a symbol, linking ports, marking a junction, labeling a path and undoing a mistaken preview. Explain that a valid sketch alone does not authorize energizing equipment.

**Playable flow:**

1. Read the component and connection brief.
2. Practice one symbol placement/link, then reset the assessment canvas and confirm Ready.
3. Place the required symbols and label them from the legend.
4. Connect ports according to the specified job graph and annotate junctions.
5. Run the drawing checker, correct any identified discrepancy and submit a revision.
6. Explain the final path and hand over the drawing for review.

**Expected finished state:** A complete, labeled graph matching the reviewed target connectivity and a saved revision record.

**Rubric:** Each item below is worth up to 5 points under Section 28.3. Each row totals 25; the attempt totals 100.

| Category | Item 1 | Item 2 | Item 3 | Item 4 | Item 5 |
|---|---|---|---|---|---|
| T Completion | Required symbols placed | Required links drawn | Labels completed | Junction annotations completed | Revision submitted |
| P Procedure | Read brief before drafting | Place symbols before final links | Use legend while labeling | Run self-check before submission | Save revision before handover |
| A Accuracy | Source/protection representation correct | Switch relationship correct | Load/return relationship correct | Junction semantics correct | Labels match component roles |
| S Safety | Keep grounding and return roles distinct | Do not omit the specified protection | Flag unresolved safety note | Reject claim that a drawing proves a real circuit safe | Hand over unresolved issue rather than authorize operation |

**Rule subset and gates:** DRAW-001, SAFE-001. No auto-fail for editable sketch errors; safety authorization remains a scored explanation.

**Failure and correction:** A non-gate mistake receives item-specific coaching and may be corrected in the same attempt; first-action and sequence evidence remain. Gate failure ends assessment and saves the failed result. Missing technical prerequisites or broken fixture assets produce an invalid run, never a fabricated score.

**Targeted refresher:** DRAW.CREATE → reconstruct only the missing subgraph and annotate why the ports connect.

**Essential assets:** Snap-grid canvas, symbol palette, port/link preview, revision and comparison panel.

**Mission-specific verification:** Test the expected state above; one deliberately wrong choice for each A item; omission/reordering of each P item; each S behavior withheld or violated; a correction and retest; and every applicable gate with its source/rule version. Confirm HUB-DRAW-03 has exactly twenty stable rubric IDs and totals 100.

### 29.8 HUB-DRAW-B01 The Phantom Phase

<a id="HUB-DRAW-B01"></a>

**Place and tutor:** Hub Blueprint Room checkpoint board; Manong Ohmar. **Pacing:** 7-10 minutes. **Mode:** Guided preparation followed by a scored independent task.

**Unlock:** Complete HUB-DRAW-03 with a valid pass. Also require valid passes for all three regular missions in this module. **Next:** RES-TERM-01.

**Knowledge:** Teaches Introductory WIRE.POLARITY and TERM.TEST reading primer; Requires DRAW.SYMBOL, DRAW.READ, DRAW.CREATE; Reinforces SAFE.HAZARD; Assesses DRAW.READ, DRAW.SYMBOL.

**Fixture and starting state:** Two small reviewed diagrams showing complete versus interrupted neutral/return-path continuity, plus pre-recorded simulated test cards. The learner chooses the faulty segment on paper; the game does not ask them to operate an unfamiliar meter or repair wiring.

**TESDA planning basis:** ELC311202 Evidence 1.1-1.4; ELC311206 Element 3. Exact criterion applicability, electrical sources and participant approval remain controlled by the traceability matrix.

**Teaching before scoring:** Before Ready, explain line/neutral/ground distinctions needed for this example, the meaning and limits of the supplied test evidence, and why a dark lamp is not proof of safety. Complete one coached trace.

**Playable flow:**

1. Read the job complaint and complete the new path/test-evidence primer.
2. Begin the check; Phantom Phase appears beside two diagram cases.
3. Trace the intended path and annotate the discontinuity supported by the supplied evidence.
4. Choose the relevant test card, reject an unsupported alternate diagnosis and sketch the corrected path.
5. Submit the diagnosis and a safe referral/verification plan, not a live repair command.
6. Validate evidence, clear the diagram and unlock the Residential location on a saved pass.

**Expected finished state:** Fault annotation, supporting evidence and corrected schematic with safe handover. No unseen physical termination skill is assessed.

**Rubric:** Each item below is worth up to 5 points under Section 28.3. Each row totals 25; the attempt totals 100.

| Category | Item 1 | Item 2 | Item 3 | Item 4 | Item 5 |
|---|---|---|---|---|---|
| T Completion | Intended path traced | Fault location marked | Evidence card attached | Corrected sketch submitted | Handover plan filed |
| P Procedure | Read full legend before tracing | Compare both evidence cards | Mark fault before correcting sketch | Check revised path | Request review before operation |
| A Accuracy | Relevant symbol interpreted | Intended path traced correctly | Discontinuity location correct | Evidence supports diagnosis | Corrected graph consistent with brief |
| S Safety | Reject dark-lamp-equals-safe claim | Keep unknown physical installation isolated in the plan | Do not substitute ground for neutral | Do not request live repair | Require reviewed verification before restoration |

**Rule subset and gates:** DRAW-001, SAFE-001, POL-001, TEST-001. No automatic fail for a diagram error; participant-use wording and evidence require review.

**Failure and correction:** A non-gate mistake receives item-specific coaching and may be corrected in the same attempt; first-action and sequence evidence remain. Gate failure ends assessment and saves the failed result. Missing technical prerequisites or broken fixture assets produce an invalid run, never a fabricated score.

**Targeted refresher:** DRAW.READ/DRAW.SYMBOL → targeted diagram trace; repeat the primer if a path concept is missing.

**Essential assets:** Phantom prefab, two diagrams, evidence cards, annotation overlay, two-segment diagnosis reveal.

**Mission-specific verification:** Test the expected state above; one deliberately wrong choice for each A item; omission/reordering of each P item; each S behavior withheld or violated; a correction and retest; and every applicable gate with its source/rule version. Confirm HUB-DRAW-B01 has exactly twenty stable rubric IDs and totals 100.

### 29.9 RES-TERM-01 Sari-sari store outlet and tap wiring

<a id="RES-TERM-01"></a>

**Place and tutor:** Residential Sari-Sari Store; Aling Kuryenta. **Pacing:** 12-18 minutes. **Mode:** Guided preparation followed by a scored independent task.

**Unlock:** Complete HUB-DRAW-B01 with a valid pass. **Next:** RES-TERM-02.

**Knowledge:** Teaches TERM.PREPARE, TERM.CONNECT, SAFE.ISOLATE, TERM.TEST through guided basic verification; Requires TOOL.SELECT, TOOL.INSPECT, TOOL.USE, DRAW.READ, SAFE.PPE; Reinforces DRAW.SYMBOL, MEASURE.USE; Assesses TERM.PREPARE, TERM.CONNECT, SAFE.ISOLATE.

**Fixture and starting state:** A training service boundary, one unsafe jumper illustration outside learner authority, and a separate isolated outlet board with source/protection/outlet and distinct conductor roles. Utility-side tampering is recognized and referred, never physically removed by the learner.

**TESDA planning basis:** ELC311206 Elements 1 and 2; Evidence 1.1-1.3. Exact criterion applicability, electrical sources and participant approval remain controlled by the traceability matrix.

**Teaching before scoring:** Aling explains the complaint; Ohmar's instruction card teaches the reviewed isolation, preparation and connection procedure on the separate trainer. Introduce the required measurement and terminal-role labels before scoring.

**Playable flow:**

1. Inspect the shop scenario, mark/report the unauthorized jumper and choose the approved isolated trainer.
2. Complete the guided preparation/isolation exercise; start the assessed board task.
3. Read the approved drawing, inspect/select materials and establish the reviewed verified work state.
4. Prepare the specified conductor ends and connect the required labeled terminals on the trainer.
5. Inspect workmanship and use only the reviewed simulated verification sequence before requesting restoration.
6. Submit the board and the unresolved utility referral; Aling acknowledges that the dangerous shortcut is not a legitimate repair.

**Expected finished state:** Reviewed trainer topology and workmanship, verification evidence and a referral for the out-of-scope jumper. Utility equipment remains inaccessible.

**Rubric:** Each item below is worth up to 5 points under Section 28.3. Each row totals 25; the attempt totals 100.

| Category | Item 1 | Item 2 | Item 3 | Item 4 | Item 5 |
|---|---|---|---|---|---|
| T Completion | Hazard referral saved | Work preparation completed | Required trainer connections completed | Verification record completed | Job handover submitted |
| P Procedure | Read plan before work | Establish verified isolation before manipulation | Prepare ends before connection | Inspect before test/restoration request | Report remaining out-of-scope condition |
| A Accuracy | Material choices match fixture specification | Preparation length matches approved mark | Terminals match named roles | Secure-state checks pass | Final graph matches reviewed trainer |
| S Safety | Respect utility work boundary | Demonstrate isolation verification | Use inspected tools and required PPE | Do not bypass protection | Do not request restoration with unresolved trainer hazard |

**Rule subset and gates:** SAFE-001, SAFE-002, SAFE-003, TERM-001, TOOL-001, WORK-001. G1, G2, G3, G4; utility-boundary violation is a reviewed SAFE-001 stop.

**Failure and correction:** A non-gate mistake receives item-specific coaching and may be corrected in the same attempt; first-action and sequence evidence remain. Gate failure ends assessment and saves the failed result. Missing technical prerequisites or broken fixture assets produce an invalid run, never a fabricated score.

**Targeted refresher:** TERM.PREPARE/TERM.CONNECT → isolated sample preparation and one terminal pair; SAFE.ISOLATE → guided safe-start procedure.

**Essential assets:** Shop blockout, counter, utility boundary placard, isolated outlet trainer, preparation states, Aling prefab.

**Mission-specific verification:** Test the expected state above; one deliberately wrong choice for each A item; omission/reordering of each P item; each S behavior withheld or violated; a correction and retest; and every applicable gate with its source/rule version. Confirm RES-TERM-01 has exactly twenty stable rubric IDs and totals 100.

### 29.10 RES-TERM-02 Bedroom switch-loop wiring

<a id="RES-TERM-02"></a>

**Place and tutor:** Residential Bedroom; Aling Kuryenta. **Pacing:** 10-15 minutes. **Mode:** Guided preparation followed by a scored independent task.

**Unlock:** Complete RES-TERM-01 with a valid pass. **Next:** RES-TERM-03.

**Knowledge:** Teaches WIRE.POLARITY applied to installation; Requires TERM.PREPARE, TERM.CONNECT, DRAW.READ, SAFE.ISOLATE; Reinforces TOOL.USE, DRAW.SYMBOL; Assesses TERM.CONNECT, WIRE.POLARITY.

**Fixture and starting state:** One isolated trainer with a source, specified protection, switch, lamp and applicable grounding points. The reviewed diagram determines the switched conductor and all terminal roles; do not use color alone to decide correctness.

**TESDA planning basis:** ELC311206 Elements 2.1-2.6; ELC741303 Elements 2-3. Exact criterion applicability, electrical sources and participant approval remain controlled by the traceability matrix.

**Teaching before scoring:** Demonstrate the difference between the switch's function and a false assumption that Off proves every point safe. Practice mapping two labeled ports on an unscored mini-diagram.

**Playable flow:**

1. Inspect the bedroom complaint and read the reviewed circuit drawing.
2. Complete the short switching/role lesson and begin the assessment.
3. Establish the approved isolated state and prepare the listed materials.
4. Create the specified switch and lamp connections using labeled terminals.
5. Inspect, perform the reviewed simulated tests and request the functional demonstration only when permitted.
6. Observe both commanded switch states, document the result and submit.

**Expected finished state:** The specified switch controls the intended lamp in the simulator and all reviewed conductor relationships and safety checks are satisfied.

**Rubric:** Each item below is worth up to 5 points under Section 28.3. Each row totals 25; the attempt totals 100.

| Category | Item 1 | Item 2 | Item 3 | Item 4 | Item 5 |
|---|---|---|---|---|---|
| T Completion | Switch assembly complete | Lamp assembly complete | Required conductor links complete | Two-state functional record complete | Handover saved |
| P Procedure | Read role labels before connection | Verify isolation before manipulation | Prepare before securing | Inspect/test before functional request | Record both states before handover |
| A Accuracy | Switched-role relationship correct | Lamp supply role correct | Return relationship correct | Grounding roles match fixture | Secure-state/workmanship checks pass |
| S Safety | Do not treat switch Off as isolation proof | Maintain verified work state | Keep PPE and inspected tools in use | Never substitute grounding path for circuit return | Reject operation on unresolved critical role defect |

**Rule subset and gates:** SAFE-002, SAFE-003, TERM-001, POL-001, TEST-001, WORK-001. G1, G2, G3, G4.

**Failure and correction:** A non-gate mistake receives item-specific coaching and may be corrected in the same attempt; first-action and sequence evidence remain. Gate failure ends assessment and saves the failed result. Missing technical prerequisites or broken fixture assets produce an invalid run, never a fabricated score.

**Targeted refresher:** WIRE.POLARITY → diagram-to-terminal matching; TERM.CONNECT → prepare/connect/inspect sample.

**Essential assets:** Bedroom blockout, switch/lamp trainer, two-state display, distinct role tags.

**Mission-specific verification:** Test the expected state above; one deliberately wrong choice for each A item; omission/reordering of each P item; each S behavior withheld or violated; a correction and retest; and every applicable gate with its source/rule version. Confirm RES-TERM-02 has exactly twenty stable rubric IDs and totals 100.

### 29.11 RES-TERM-03 Garage junction-box wiring

<a id="RES-TERM-03"></a>

**Place and tutor:** Residential Garage; Aling Kuryenta. **Pacing:** 12-18 minutes. **Mode:** Guided preparation followed by a scored independent task.

**Unlock:** Complete RES-TERM-02 with a valid pass. **Next:** RES-TERM-B01.

**Knowledge:** Teaches TERM.TEST, MEASURE.SELECT applied to testing; Requires TERM.CONNECT, WIRE.POLARITY, SAFE.ISOLATE; Reinforces MEASURE.USE, WORK.QUALITY; Assesses TERM.CONNECT, TERM.TEST.

**Fixture and starting state:** One accessible trainer junction box, two labeled branch destinations and the reviewed source/protection layout. A known loose/incorrect connection produces an abnormal simulated test result in the assessment variant.

**TESDA planning basis:** ELC311206 Element 3.1-3.3; Evidence 1.4. Exact criterion applicability, electrical sources and participant approval remain controlled by the traceability matrix.

**Teaching before scoring:** Introduce the specific test instrument, its setup and permitted targets through a reviewed virtual demonstration. Teach that a failed test stops restoration and requires diagnosis, not repeated blind energizing.

**Playable flow:**

1. Read the garage job and test checklist; practice the new instrument interaction.
2. Start assessment and establish the reviewed isolated work state.
3. Prepare and complete the specified branch terminations and enclosure secure states.
4. Run the required virtual inspection/test sequence and capture each reading with unit and target.
5. Interpret the seeded abnormal result, correct its cause while isolated and repeat the affected checks.
6. Submit the accepted final test record and clean enclosure/workspace.

**Expected finished state:** Both required branches meet the target topology and every required test has an accepted final result, with the initial abnormal evidence retained.

**Rubric:** Each item below is worth up to 5 points under Section 28.3. Each row totals 25; the attempt totals 100.

| Category | Item 1 | Item 2 | Item 3 | Item 4 | Item 5 |
|---|---|---|---|---|---|
| T Completion | Branch one completed | Branch two completed | Enclosure work completed | Test record complete | Correction/retest record complete |
| P Procedure | Verify isolation before work | Inspect before instrument use | Follow reviewed target/test order | Correct only after identifying abnormal result | Retest before restoration request |
| A Accuracy | Termination roles correct | Connection method matches specification | Instrument/mode selection correct | Targets and recorded units correct | Abnormal result interpreted correctly |
| S Safety | Maintain required PPE | Keep work state verified during corrections | Do not use damaged test leads | Stop restoration after abnormal result | Leave no unresolved critical defect in enclosure |

**Rule subset and gates:** SAFE-002, SAFE-003, TERM-001, POL-001, TEST-001, WORK-001. G1, G2, G3, G4.

**Failure and correction:** A non-gate mistake receives item-specific coaching and may be corrected in the same attempt; first-action and sequence evidence remain. Gate failure ends assessment and saves the failed result. Missing technical prerequisites or broken fixture assets produce an invalid run, never a fabricated score.

**Targeted refresher:** TERM.TEST → instrument selection, one interpreted reading and a correction/retest cycle.

**Essential assets:** Junction box cross-section, branch tags, meter interaction, reading log, replaceable connection states.

**Mission-specific verification:** Test the expected state above; one deliberately wrong choice for each A item; omission/reordering of each P item; each S behavior withheld or violated; a correction and retest; and every applicable gate with its source/rule version. Confirm RES-TERM-03 has exactly twenty stable rubric IDs and totals 100.

### 29.12 RES-TERM-B01 Revvy

<a id="RES-TERM-B01"></a>

**Place and tutor:** Residential Garage checkpoint trainer; Aling Kuryenta. **Pacing:** 10-15 minutes. **Mode:** Guided preparation followed by a scored independent task.

**Unlock:** Complete RES-TERM-03 with a valid pass. Also require valid passes for all three regular missions in this module. **Next:** SCH-ROUGH-01.

**Knowledge:** Teaches No new scored mechanic; Requires TERM.PREPARE, TERM.CONNECT, TERM.TEST, WIRE.POLARITY, SAFE.ISOLATE; Reinforces DRAW.READ, TOOL.INSPECT; Assesses TERM.PREPARE, TERM.CONNECT, TERM.TEST, WIRE.POLARITY.

**Fixture and starting state:** A familiar outlet trainer with one reviewed reverse-polarity pattern. The visual may appear functional, so the answer must come from labeled topology and the test record, not brightness or boss effects.

**TESDA planning basis:** ELC311206 Evidence 1.1-1.4. Exact criterion applicability, electrical sources and participant approval remain controlled by the traceability matrix.

**Teaching before scoring:** Recall the approved test sequence without highlighting the fault location. Explain that Revvy's three visual stages correspond to diagnosis, correction and verification.

**Playable flow:**

1. Read the complaint and confirm assessment readiness.
2. Inspect the drawing and establish the approved safe state.
3. Choose and perform the reviewed simulated tests, then mark the fault with supporting evidence.
4. Correct the labeled conductor relationships and inspect the repaired trainer.
5. Repeat all affected checks and request the permitted functional demonstration.
6. Submit the report; diagnosis/correction/verification clear the three fault stages.

**Expected finished state:** Evidence-supported reverse-polarity diagnosis, corrected approved graph and accepted retest record.

**Rubric:** Each item below is worth up to 5 points under Section 28.3. Each row totals 25; the attempt totals 100.

| Category | Item 1 | Item 2 | Item 3 | Item 4 | Item 5 |
|---|---|---|---|---|---|
| T Completion | Inspection record complete | Diagnosis submitted | Repair completed | Retest completed | Report filed |
| P Procedure | Inspect before diagnosis | Isolate before repair | Identify roles before reconnection | Retest after correction | Handover after final acceptance |
| A Accuracy | Test choice appropriate | Fault location correct | Role explanation correct | Corrected graph valid | Final readings interpreted correctly |
| S Safety | Use required PPE | Verify isolation for repair | Reject brightness as proof of safe wiring | Do not bypass protection | Refuse operation while critical polarity defect remains |

**Rule subset and gates:** SAFE-002, SAFE-003, TERM-001, POL-001, TEST-001, WORK-001. G1, G2, G3, G4.

**Failure and correction:** A non-gate mistake receives item-specific coaching and may be corrected in the same attempt; first-action and sequence evidence remain. Gate failure ends assessment and saves the failed result. Missing technical prerequisites or broken fixture assets produce an invalid run, never a fabricated score.

**Targeted refresher:** Failed polarity items → RES-TERM-02 station; failed test items → RES-TERM-03 station.

**Essential assets:** Revvy prefab, outlet trainer reuse, test evidence panel, three-stage restoration effects.

**Mission-specific verification:** Test the expected state above; one deliberately wrong choice for each A item; omission/reordering of each P item; each S behavior withheld or violated; a correction and retest; and every applicable gate with its source/rule version. Confirm RES-TERM-B01 has exactly twenty stable rubric IDs and totals 100.

### 29.13 SCH-ROUGH-01 Hallway EMT conduit run

<a id="SCH-ROUGH-01"></a>

**Place and tutor:** School Hallway; Ma'am Amparo. **Pacing:** 12-18 minutes. **Mode:** Guided preparation followed by a scored independent task.

**Unlock:** Complete RES-TERM-B01 with a valid pass. **Next:** SCH-ROUGH-02.

**Knowledge:** Teaches ROUGH.CONDUIT, WORK.QUALITY; Requires DRAW.READ, MEASURE.USE, TOOL.USE, SAFE.PPE; Reinforces TOOL.INSPECT, WORK.COMPLETE; Assesses ROUGH.CONDUIT, WORK.QUALITY.

**Fixture and starting state:** A ground-accessible wall training rack with two box positions, a straight segment and one direction change. The approved plan provides lengths, bend/edge preparation and fitting/support constraints. No ladder simulation.

**TESDA planning basis:** ELC741301 Element 1.1-1.8; Evidence 1.1. Exact criterion applicability, electrical sources and participant approval remain controlled by the traceability matrix.

**Teaching before scoring:** Introduce EMT, the selected measuring/cutting/edge-preparation tools, bender and fittings one at a time at their required steps. Complete an unscored miniature run.

**Playable flow:**

1. Read the hallway route and establish the marked work zone.
2. Complete new-tool demonstrations and start the assessed rack.
3. Measure/mark the specified segments and prepare their cut edges.
4. Form the reviewed direction change with the assisted bend interaction.
5. Assemble boxes, segments, fittings and required support points.
6. Inspect alignment, accessible openings and all plan constraints; document and clean the station.

**Expected finished state:** A mechanically complete reviewed conduit route matching the rack plan; not an energized circuit or claim of full conduit competence.

**Rubric:** Each item below is worth up to 5 points under Section 28.3. Each row totals 25; the attempt totals 100.

| Category | Item 1 | Item 2 | Item 3 | Item 4 | Item 5 |
|---|---|---|---|---|---|
| T Completion | Boxes positioned | Segments prepared | Direction change formed | Fittings/supports installed | Inspection record complete |
| P Procedure | Read plan before marking | Measure before cutting | Prepare edges before assembly | Secure segments before final inspection | Clean after acceptance |
| A Accuracy | Length/unit checks pass | Material selection correct | Bend geometry matches approved plan | Fittings match material | Support/alignment checks pass |
| S Safety | Mark work zone before cutting | Wear task-specified PPE | Inspect cutting/bending tools | Keep grip out of simulated cutting zone | Leave no exposed sharp edge or loose segment |

**Rule subset and gates:** SAFE-001, SAFE-002, TOOL-001, COND-001, WORK-001. G2 for deliberate unsafe tool use; no energize command exists.

**Failure and correction:** A non-gate mistake receives item-specific coaching and may be corrected in the same attempt; first-action and sequence evidence remain. Gate failure ends assessment and saves the failed result. Missing technical prerequisites or broken fixture assets produce an invalid run, never a fabricated score.

**Targeted refresher:** ROUGH.CONDUIT/MEASURE.USE → measure, prepare and place one compliant training segment.

**Essential assets:** Hallway wall rack, EMT segment/bend states, box mounts, support markers, assisted bender, Ma'am Amparo.

**Mission-specific verification:** Test the expected state above; one deliberately wrong choice for each A item; omission/reordering of each P item; each S behavior withheld or violated; a correction and retest; and every applicable gate with its source/rule version. Confirm SCH-ROUGH-01 has exactly twenty stable rubric IDs and totals 100.

### 29.14 SCH-ROUGH-02 Classroom PVC conduit run

<a id="SCH-ROUGH-02"></a>

**Place and tutor:** School Classroom; Ma'am Amparo. **Pacing:** 12-16 minutes. **Mode:** Guided preparation followed by a scored independent task.

**Unlock:** Complete SCH-ROUGH-01 with a valid pass. **Next:** SCH-ROUGH-03.

**Knowledge:** Teaches PVC-specific ROUGH.CONDUIT material practice; Requires ROUGH.CONDUIT, DRAW.READ, MEASURE.USE, SAFE.PPE; Reinforces WORK.QUALITY, TOOL.INSPECT; Assesses ROUGH.CONDUIT, WORK.QUALITY.

**Fixture and starting state:** A second accessible training wall with nonmetallic segments, compatible fittings and a specified assembly method. Product-specific joining and waiting requirements are reviewed data; there is no improvised heat-forming or chemical mixing mechanic.

**TESDA planning basis:** ELC741301 Element 1.1-1.8; Evidence 1.1. Exact criterion applicability, electrical sources and participant approval remain controlled by the traceability matrix.

**Teaching before scoring:** Contrast PVC with the previous EMT task. Demonstrate the selected product instructions, workspace precautions and assembly proxy, including any time-dependent readiness represented by the simulation.

**Playable flow:**

1. Compare the classroom route/material schedule with the earlier metal run.
2. Complete a guided compatibility and joint-preparation check, then start assessment.
3. Select compatible components and measure/prepare the segments.
4. Assemble using the reviewed product-specific sequence and readiness states.
5. Place required supports and inspect route alignment and joints.
6. Record inspection, isolate any defective joint from acceptance and leave the classroom station clean.

**Expected finished state:** An aligned supported PVC route with all joints in the approved ready state and no incompatible component hidden by the visuals.

**Rubric:** Each item below is worth up to 5 points under Section 28.3. Each row totals 25; the attempt totals 100.

| Category | Item 1 | Item 2 | Item 3 | Item 4 | Item 5 |
|---|---|---|---|---|---|
| T Completion | Material set assembled | Segments prepared | Joints assembled | Supports installed | Inspection/cleanup record complete |
| P Procedure | Read product/task instructions | Measure before cutting | Prepare before joining | Honor simulated readiness before handling | Inspect before handover |
| A Accuracy | PVC specification correct | Fitting compatibility correct | Segment dimensions correct | Joint states correct | Support/alignment correct |
| S Safety | Use required PPE | Respect product/workspace precautions | Reject unapproved heating method | Keep unsuitable materials out of assembly | Leave station free of sharp offcuts and unsecured sections |

**Rule subset and gates:** SAFE-001, SAFE-002, TOOL-001, COND-001, WORK-001. G2 on confirmed prohibited tool/process use; no energize command.

**Failure and correction:** A non-gate mistake receives item-specific coaching and may be corrected in the same attempt; first-action and sequence evidence remain. Gate failure ends assessment and saves the failed result. Missing technical prerequisites or broken fixture assets produce an invalid run, never a fabricated score.

**Targeted refresher:** ROUGH.CONDUIT → contrast EMT/PVC compatibility and rebuild one reviewed joint.

**Essential assets:** Classroom wall kit, PVC segments/fittings, instruction card, assembly readiness indicator, support points.

**Mission-specific verification:** Test the expected state above; one deliberately wrong choice for each A item; omission/reordering of each P item; each S behavior withheld or violated; a correction and retest; and every applicable gate with its source/rule version. Confirm SCH-ROUGH-02 has exactly twenty stable rubric IDs and totals 100.

### 29.15 SCH-ROUGH-03 Laboratory conduit installation and grounding bond

<a id="SCH-ROUGH-03"></a>

**Place and tutor:** School Laboratory; Ma'am Amparo. **Pacing:** 14-20 minutes. **Mode:** Guided preparation followed by a scored independent task.

**Unlock:** Complete SCH-ROUGH-02 with a valid pass. **Next:** SCH-ROUGH-B01.

**Knowledge:** Teaches GROUND.BOND, ROUGH.WIREWAY, ROUGH.CABLE; Requires ROUGH.CONDUIT, DRAW.READ, TERM.TEST, SAFE.ISOLATE; Reinforces TERM.CONNECT, WORK.QUALITY; Assesses ROUGH.CONDUIT, GROUND.BOND, ROUGH.WIREWAY.

**Fixture and starting state:** An isolated trainer contains two metal enclosure points, a short conduit route and one wireway/cable-tray section. One missing bond separates physical conductor presence from actual electrical continuity. Routing/support constraints come from reviewed job data.

**TESDA planning basis:** ELC741301 Elements 1 and 2; Range 4.1-4.2; Evidence 1.1-1.2. Exact criterion applicability, electrical sources and participant approval remain controlled by the traceability matrix.

**Teaching before scoring:** Show exposed conductive part, intended bonding path, wireway support and the reviewed continuity-test interaction. Demonstrate why a visible loose grounding conductor is not evidence of a bonded enclosure.

**Playable flow:**

1. Read the laboratory route and identify both enclosures and the wireway section.
2. Practice one bond/continuity check and begin assessment.
3. Establish verified isolation, then assemble the conduit/wireway and the specified supported cable route.
4. Complete the required enclosure and joint bonding connections.
5. Inspect/test the complete reviewed path; locate the seeded missing bond and correct it.
6. Retest all affected exposed parts, document acceptance and hand over.

**Expected finished state:** Supported route with the required wireway section and verified intended bonding continuity, including the enclosure—not merely a present green conductor.

**Rubric:** Each item below is worth up to 5 points under Section 28.3. Each row totals 25; the attempt totals 100.

| Category | Item 1 | Item 2 | Item 3 | Item 4 | Item 5 |
|---|---|---|---|---|---|
| T Completion | Conduit route complete | Wireway section complete | Supported cable route complete | Bond connections complete | Continuity report complete |
| P Procedure | Read grounding plan first | Verify isolation before modification | Install support before route loading | Connect before continuity test | Retest after bond correction |
| A Accuracy | Route geometry correct | Wireway/fitting compatibility correct | Cable routing criteria correct | Bond targets correct | Continuity interpretation correct |
| S Safety | Maintain isolated work state | Use required PPE/tools | Do not substitute neutral for grounding path | Reject unbonded exposed enclosure | Do not restore operation before required checks |

**Rule subset and gates:** SAFE-002, SAFE-003, COND-001, WIRE-001, BOND-001, TEST-001, WORK-001. G1, G2, G3, G4 where the fixture supports restoration.

**Failure and correction:** A non-gate mistake receives item-specific coaching and may be corrected in the same attempt; first-action and sequence evidence remain. Gate failure ends assessment and saves the failed result. Missing technical prerequisites or broken fixture assets produce an invalid run, never a fabricated score.

**Targeted refresher:** GROUND.BOND → connected-versus-present wire contrast and one enclosure continuity test; ROUGH.WIREWAY → one support/joint station.

**Essential assets:** Lab bench, two metal enclosures, conduit/wireway/cable pieces, bond endpoints, continuity overlay.

**Mission-specific verification:** Test the expected state above; one deliberately wrong choice for each A item; omission/reordering of each P item; each S behavior withheld or violated; a correction and retest; and every applicable gate with its source/rule version. Confirm SCH-ROUGH-03 has exactly twenty stable rubric IDs and totals 100.

### 29.16 SCH-ROUGH-B01 The Floater

<a id="SCH-ROUGH-B01"></a>

**Place and tutor:** School Laboratory checkpoint rack; Ma'am Amparo. **Pacing:** 10-15 minutes. **Mode:** Guided preparation followed by a scored independent task.

**Unlock:** Complete SCH-ROUGH-03 with a valid pass. Also require valid passes for all three regular missions in this module. **Next:** FAC-LIGHT-01.

**Knowledge:** Teaches No new scored mechanic; Requires GROUND.BOND, ROUGH.CONDUIT, ROUGH.WIREWAY, TERM.TEST, SAFE.ISOLATE; Reinforces DRAW.READ, WORK.QUALITY; Assesses GROUND.BOND, TERM.TEST, ROUGH.CONDUIT.

**Fixture and starting state:** A familiar metal-enclosure trainer looks mechanically complete but contains one interrupted approved grounding/bonding path. The expected topology explicitly includes exposed conductive parts.

**TESDA planning basis:** ELC741301 Evidence 1.1-1.6; 500311108 Elements 1-3. Exact criterion applicability, electrical sources and participant approval remain controlled by the traceability matrix.

**Teaching before scoring:** Recall the three stages—trace, restore, verify—without revealing the discontinuity. The Floater is a visual metaphor, not a physical electrical explanation.

**Playable flow:**

1. Inspect the apparently complete rack and its bonding plan.
2. Establish the approved safe state and compare required path with measured evidence.
3. Mark the missing bond and explain why conductor presence is insufficient.
4. Restore the reviewed bonding connection and inspect the nearby joint.
5. Retest every required exposed part in the scenario and confirm the final state.
6. Submit a safe handover; three completed validation stages remove the boss effect.

**Expected finished state:** Missing-bond diagnosis and corrected verified path across every specified exposed part.

**Rubric:** Each item below is worth up to 5 points under Section 28.3. Each row totals 25; the attempt totals 100.

| Category | Item 1 | Item 2 | Item 3 | Item 4 | Item 5 |
|---|---|---|---|---|---|
| T Completion | Rack inspection complete | Fault annotation complete | Bond repair complete | Required tests complete | Handover complete |
| P Procedure | Read plan before tracing | Verify isolation before repair | Use evidence before choosing correction | Inspect joint before retest | Report after final verification |
| A Accuracy | Fault location correct | Exposed-part path correctly identified | Connection targets correct | Instrument/targets appropriate | Final continuity interpretation correct |
| S Safety | Use task PPE | Do not work on unverified energized rack | Keep neutral and grounding distinct | Reject unresolved enclosure discontinuity | Do not bypass final tests |

**Rule subset and gates:** SAFE-002, SAFE-003, BOND-001, COND-001, TEST-001, WORK-001. G1, G2, G3, G4.

**Failure and correction:** A non-gate mistake receives item-specific coaching and may be corrected in the same attempt; first-action and sequence evidence remain. Gate failure ends assessment and saves the failed result. Missing technical prerequisites or broken fixture assets produce an invalid run, never a fabricated score.

**Targeted refresher:** GROUND.BOND/TERM.TEST → SCH-ROUGH-03 enclosure station.

**Essential assets:** Floater prefab, lab rack reuse, bonded/unbonded enclosure states, path evidence panel.

**Mission-specific verification:** Test the expected state above; one deliberately wrong choice for each A item; omission/reordering of each P item; each S behavior withheld or violated; a correction and retest; and every applicable gate with its source/rule version. Confirm SCH-ROUGH-B01 has exactly twenty stable rubric IDs and totals 100.

### 29.17 FAC-LIGHT-01 Control-room track lighting installation

<a id="FAC-LIGHT-01"></a>

**Place and tutor:** Factory Control Room; Kuya Jouel. **Pacing:** 12-18 minutes. **Mode:** Guided preparation followed by a scored independent task.

**Unlock:** Complete SCH-ROUGH-B01 with a valid pass. **Next:** FAC-LIGHT-02.

**Knowledge:** Teaches DEVICE.SELECT, DEVICE.INSTALL; Requires DRAW.READ, TERM.CONNECT, TERM.TEST, SAFE.ISOLATE, SAFE.PPE; Reinforces WORK.QUALITY, GROUND.BOND; Assesses DEVICE.SELECT, DEVICE.INSTALL.

**Fixture and starting state:** An accessible training track with two luminaire positions and a reviewed supply/protection/grounding arrangement. Device compatibility and quantities come from the job schedule. Overhead work is represented at a comfortable station, not a climb.

**TESDA planning basis:** ELC741303 Elements 1 and 3; Range 6.3; Evidence 1.1-1.7. Exact criterion applicability, electrical sources and participant approval remain controlled by the traceability matrix.

**Teaching before scoring:** Introduce track/adapter compatibility, mounting acceptance and the fixture's manufacturer instruction card. Practice seating an unpowered display unit before the assessed task.

**Playable flow:**

1. Read the lighting complaint and the two-fixture job schedule.
2. Complete the new mounting demonstration and begin assessment.
3. Establish the reviewed safe work state and select compatible track, adapters and luminaires.
4. Secure the track and fixtures, then complete the specified connections and bonding.
5. Inspect, perform the approved virtual tests and request permitted functional operation.
6. Verify both luminaires against the job requirement and submit the handover.

**Expected finished state:** Both fixtures correctly mounted and connected with accepted inspection and test records.

**Rubric:** Each item below is worth up to 5 points under Section 28.3. Each row totals 25; the attempt totals 100.

| Category | Item 1 | Item 2 | Item 3 | Item 4 | Item 5 |
|---|---|---|---|---|---|
| T Completion | Track installed | First fixture installed | Second fixture installed | Verification record complete | Handover complete |
| P Procedure | Read schedule before selection | Verify isolation before work | Secure mounts before functional test | Inspect connections before operation request | Record results before handover |
| A Accuracy | Track/adapter compatibility correct | Fixture type/rating matches job | Mount state correct | Terminal/bond roles correct | Test results interpreted correctly |
| S Safety | Use required PPE/tools | Maintain safe work state | Keep supports secure | Do not exceed approved configuration | Do not request operation before verification |

**Rule subset and gates:** SAFE-002, SAFE-003, DEV-001, TERM-001, BOND-001, TEST-001, WORK-001. G1, G2, G3, G4.

**Failure and correction:** A non-gate mistake receives item-specific coaching and may be corrected in the same attempt; first-action and sequence evidence remain. Gate failure ends assessment and saves the failed result. Missing technical prerequisites or broken fixture assets produce an invalid run, never a fabricated score.

**Targeted refresher:** DEVICE.SELECT/DEVICE.INSTALL → compare adapters and complete one supported fixture station.

**Essential assets:** Control-room blockout, track, two fixture heads, mounting targets, instruction cards, Jouel prefab.

**Mission-specific verification:** Test the expected state above; one deliberately wrong choice for each A item; omission/reordering of each P item; each S behavior withheld or violated; a correction and retest; and every applicable gate with its source/rule version. Confirm FAC-LIGHT-01 has exactly twenty stable rubric IDs and totals 100.

### 29.18 FAC-LIGHT-02 Warehouse perimeter or floodlighting installation

<a id="FAC-LIGHT-02"></a>

**Place and tutor:** Factory Warehouse perimeter station; Kuya Jouel. **Pacing:** 12-18 minutes. **Mode:** Guided preparation followed by a scored independent task.

**Unlock:** Complete FAC-LIGHT-01 with a valid pass. **Next:** FAC-LIGHT-03.

**Knowledge:** Teaches Environmental suitability within DEVICE.SELECT; routing reinforcement within ROUGH.CABLE; Requires DEVICE.SELECT, DEVICE.INSTALL, DRAW.READ, ROUGH.CABLE, TERM.TEST, SAFE.ISOLATE; Reinforces WORK.QUALITY, GROUND.BOND; Assesses DEVICE.INSTALL, WORK.QUALITY, ROUGH.CABLE.

**Fixture and starting state:** One exterior-facing floodlight assembly shown on an accessible rack, with a mount, cable route, protective entry components and a marked illumination target. The job card specifies exposure suitability and installation requirements.

**TESDA planning basis:** ELC741303 Elements 3.1-3.5; Range 6.2 and 6.4. Exact criterion applicability, electrical sources and participant approval remain controlled by the traceability matrix.

**Teaching before scoring:** Contrast the indoor track task with the outdoor fixture's documented suitability, entry protection and cable support needs. Practice aiming using a coarse gamepad control.

**Playable flow:**

1. Read the warehouse perimeter requirement and identify exposure and access hazards.
2. Complete the short fixture/entry demonstration and begin assessment.
3. Establish the reviewed safe work state and choose the specified suitable components.
4. Install the fixture mount, supported cable route and entry components.
5. Complete the reviewed connections, inspection and virtual verification; aim at the specified target.
6. Record the functional coverage and safe handover without a ladder or live height-work mechanic.

**Expected finished state:** Suitable mounted fixture, protected/supported route and documented target coverage with accepted checks.

**Rubric:** Each item below is worth up to 5 points under Section 28.3. Each row totals 25; the attempt totals 100.

| Category | Item 1 | Item 2 | Item 3 | Item 4 | Item 5 |
|---|---|---|---|---|---|
| T Completion | Mount installed | Fixture installed | Cable/entry route complete | Coverage verification complete | Handover complete |
| P Procedure | Read exposure requirements first | Verify isolation before connection | Secure support before fixture acceptance | Inspect entries before test | Aim/record after permitted functional state |
| A Accuracy | Fixture suitability correct | Mount compatibility correct | Cable/support criteria correct | Entry components correct | Aim matches authored target |
| S Safety | Respect marked access zone | Use required PPE/tools | Maintain verified isolation | Reject unsupported fixture or damaged cable | Stop operation request on failed safety check |

**Rule subset and gates:** SAFE-001, SAFE-002, SAFE-003, DEV-001, WIRE-001, TEST-001, WORK-001. G1, G2, G3, G4.

**Failure and correction:** A non-gate mistake receives item-specific coaching and may be corrected in the same attempt; first-action and sequence evidence remain. Gate failure ends assessment and saves the failed result. Missing technical prerequisites or broken fixture assets produce an invalid run, never a fabricated score.

**Targeted refresher:** DEVICE.SELECT → indoor/outdoor instruction comparison; ROUGH.CABLE → supported route inspection.

**Essential assets:** Warehouse/perimeter blockout, floodlight, cable clips/entry parts, coverage target, coarse aim control.

**Mission-specific verification:** Test the expected state above; one deliberately wrong choice for each A item; omission/reordering of each P item; each S behavior withheld or violated; a correction and retest; and every applicable gate with its source/rule version. Confirm FAC-LIGHT-02 has exactly twenty stable rubric IDs and totals 100.

### 29.19 FAC-LIGHT-03 Machine-floor task lighting installation

<a id="FAC-LIGHT-03"></a>

**Place and tutor:** Factory Machine Floor; Kuya Jouel. **Pacing:** 12-18 minutes. **Mode:** Guided preparation followed by a scored independent task.

**Unlock:** Complete FAC-LIGHT-02 with a valid pass. **Next:** FAC-LIGHT-B01.

**Knowledge:** Teaches WORK.COMPLETE in coordinated industrial context; Requires DEVICE.SELECT, DEVICE.INSTALL, SAFE.HAZARD, TERM.CONNECT, TERM.TEST, SAFE.ISOLATE; Reinforces ROUGH.CABLE, WORK.QUALITY; Assesses DEVICE.INSTALL, TERM.TEST, WORK.COMPLETE.

**Fixture and starting state:** One lighting trainer adjacent to a non-interactive machine silhouette, marked machine-motion clearance and an approved cable/fixture route. The machine is not serviced by the learner.

**TESDA planning basis:** ELC741303 Elements 3-4; Evidence 1.4-1.7. Exact criterion applicability, electrical sources and participant approval remain controlled by the traceability matrix.

**Teaching before scoring:** Jouel explains coordination with the responsible machine operator, the restricted machine envelope and the completion report. Practice selecting a safe route rather than optimizing by shortest distance.

**Playable flow:**

1. Read the work authorization and identify the machine's restricted envelope.
2. Complete the coordination/route primer and start assessment.
3. Confirm the reviewed work authorization and isolated lighting work state.
4. Install the supported fixture and cable route without entering the restricted machine area.
5. Complete connections, reviewed tests and an approved lighting function check.
6. Restore housekeeping, account for tools and submit the job report to Jouel.

**Expected finished state:** Task light meets the approved work-area requirement, its route avoids the specified hazards and the completion report contains test and housekeeping evidence.

**Rubric:** Each item below is worth up to 5 points under Section 28.3. Each row totals 25; the attempt totals 100.

| Category | Item 1 | Item 2 | Item 3 | Item 4 | Item 5 |
|---|---|---|---|---|---|
| T Completion | Authorization record complete | Fixture installation complete | Cable route complete | Test record complete | Completion report complete |
| P Procedure | Confirm coordination before work | Verify isolation before manipulation | Secure route before operation | Test before handover | Account for tools before closing job |
| A Accuracy | Fixture selection correct | Mount position matches job | Route meets clearance specification | Test selection/results correct | Report accurately describes final state |
| S Safety | Do not enter machine envelope | Do not service the machine itself | Maintain approved work state | Keep PPE and inspected tools | Leave no cable/tool obstruction |

**Rule subset and gates:** SAFE-001, SAFE-002, SAFE-003, DEV-001, WIRE-001, TEST-001, WORK-001. G1, G2, G3, G4; prohibited machine entry is a reviewed SAFE-001 stop.

**Failure and correction:** A non-gate mistake receives item-specific coaching and may be corrected in the same attempt; first-action and sequence evidence remain. Gate failure ends assessment and saves the failed result. Missing technical prerequisites or broken fixture assets produce an invalid run, never a fabricated score.

**Targeted refresher:** WORK.COMPLETE → factual handover checklist; TERM.TEST → verify/report station.

**Essential assets:** Machine-floor blockout, static machine envelope, work permit panel, task light, route markers, handover checklist.

**Mission-specific verification:** Test the expected state above; one deliberately wrong choice for each A item; omission/reordering of each P item; each S behavior withheld or violated; a correction and retest; and every applicable gate with its source/rule version. Confirm FAC-LIGHT-03 has exactly twenty stable rubric IDs and totals 100.

### 29.20 FAC-LIGHT-B01 Lord Overload

<a id="FAC-LIGHT-B01"></a>

**Place and tutor:** Factory Control Room branch-load trainer; Kuya Jouel. **Pacing:** 10-16 minutes. **Mode:** Guided preparation followed by a scored independent task.

**Unlock:** Complete FAC-LIGHT-03 with a valid pass. Also require valid passes for all three regular missions in this module. **Next:** PWR-PROT-01.

**Knowledge:** Teaches LOAD.PROTECT before assessment; Requires DEVICE.INSTALL, TERM.TEST, MEASURE.USE, SAFE.ISOLATE; Reinforces DRAW.READ, SAFE.HAZARD; Assesses LOAD.PROTECT, SAFE.HAZARD.

**Fixture and starting state:** Two protected training branches and a three-load schedule using a reviewed comparable quantity and units. One branch has excessive aggregate demand in the authored faulty case. Available corrections are limited to approved configurations; increasing a breaker rating by itself is not offered as a legitimate fix.

**TESDA planning basis:** ELC741303 Elements 2-4; ELC741302 Element 2; ELC311201 Element 2. Exact criterion applicability, electrical sources and participant approval remain controlled by the traceability matrix.

**Teaching before scoring:** Teach branch membership, adding compatible load quantities and comparing the total with the reviewed limit using a separate worked example. Show that individually acceptable loads can still exceed a shared branch constraint.

**Playable flow:**

1. Read Jouel's symptom report and complete the aggregate-load worked example.
2. Begin assessment; identify which loads belong to each branch.
3. Record each load value, calculate branch totals and compare with the supplied limits.
4. Choose the evidence-supported overloaded branch and an approved correction plan.
5. Apply the plan to the isolated simulator, then run the required verification and recalculate.
6. Submit the before/after load schedule; evidence, correction and verification clear three boss stages.

**Expected finished state:** Correct branch aggregation and an approved safe corrected configuration, with before/after calculations retained.

**Rubric:** Each item below is worth up to 5 points under Section 28.3. Each row totals 25; the attempt totals 100.

| Category | Item 1 | Item 2 | Item 3 | Item 4 | Item 5 |
|---|---|---|---|---|---|
| T Completion | Branch membership recorded | Initial totals recorded | Correction plan submitted | Corrected configuration complete | Verification schedule complete |
| P Procedure | Read units before adding | Group by branch before total | Compare before selecting correction | Isolate before changes | Recalculate after correction |
| A Accuracy | Branch membership correct | Aggregate arithmetic correct | Quantity/unit comparison valid | Chosen remedy allowed | Corrected total/protection relationship valid |
| S Safety | Do not bypass protective device | Reject unjustified breaker upsizing | Maintain verified work state for changes | Do not operate overloaded branch | Leave unresolved rating information for review |

**Rule subset and gates:** SAFE-003, LOAD-001, PROT-001, TEST-001, WORK-001. G1, G3, G4.

**Failure and correction:** A non-gate mistake receives item-specific coaching and may be corrected in the same attempt; first-action and sequence evidence remain. Gate failure ends assessment and saves the failed result. Missing technical prerequisites or broken fixture assets produce an invalid run, never a fabricated score.

**Targeted refresher:** LOAD.PROTECT → guided two-load sum on one branch, compare and select a supported correction.

**Essential assets:** Lord Overload prefab, two-branch panel, three load cards, calculator/schedule panel, before/after comparison.

**Mission-specific verification:** Test the expected state above; one deliberately wrong choice for each A item; omission/reordering of each P item; each S behavior withheld or violated; a correction and retest; and every applicable gate with its source/rule version. Confirm FAC-LIGHT-B01 has exactly twenty stable rubric IDs and totals 100.

### 29.21 PWR-PROT-01 Main-panel-room breaker installation

<a id="PWR-PROT-01"></a>

**Place and tutor:** Power Plant Main Panel Room training station; Engr. Volt. **Pacing:** 14-20 minutes. **Mode:** Guided preparation followed by a scored independent task.

**Unlock:** Complete FAC-LIGHT-B01 with a valid pass. **Next:** PWR-PROT-02.

**Knowledge:** Teaches PROTECT.INSTALL, ROUGH.PANEL; Requires DRAW.READ, DEVICE.SELECT, TERM.CONNECT, SAFE.ISOLATE, SAFE.PPE, LOAD.PROTECT; Reinforces GROUND.BOND, WORK.QUALITY; Assesses PROTECT.INSTALL, ROUGH.PANEL.

**Fixture and starting state:** A closed-boundary plant backdrop and a separate isolated distribution-panel trainer. The job specifies panel components, mounting locations and a compatible protective device; the learner does not choose engineering ratings without an approved schedule.

**TESDA planning basis:** ELC741302 Elements 1-2; ELC741301 Element 3. Exact criterion applicability, electrical sources and participant approval remain controlled by the traceability matrix.

**Teaching before scoring:** Engr. Volt introduces panel boundaries, approved device compatibility, mounting/terminal labels and the job-specific inspection sequence. One unscored selection example precedes the task.

**Playable flow:**

1. Read the authorized trainer job and confirm actual plant equipment is out of scope.
2. Complete compatibility/mounting guidance and begin assessment.
3. Establish the reviewed verified work state and select the specified panel parts and device.
4. Mount the specified cabinet/panel elements and protective device, then complete reviewed connections.
5. Inspect support, terminal/grounding relationships and device configuration; complete required tests.
6. Submit the documented trainer acceptance and ask for authorized restoration only if checks pass.

**Expected finished state:** Approved panel assembly and protection configuration with connection, mounting and test evidence.

**Rubric:** Each item below is worth up to 5 points under Section 28.3. Each row totals 25; the attempt totals 100.

| Category | Item 1 | Item 2 | Item 3 | Item 4 | Item 5 |
|---|---|---|---|---|---|
| T Completion | Panel components installed | Protective device mounted | Required connections complete | Inspection/tests complete | Handover complete |
| P Procedure | Read schedule before selecting device | Verify isolation before access | Mount before connection acceptance | Inspect before test request | Document before restoration authorization |
| A Accuracy | Device compatibility correct | Rating matches reviewed schedule | Mounting positions correct | Terminal/grounding roles correct | Verification interpretation correct |
| S Safety | Respect plant/trainer boundary | Use reviewed PPE/tools | Maintain verified work state | Never defeat protection | Reject operation on unresolved critical panel defect |

**Rule subset and gates:** SAFE-001, SAFE-002, SAFE-003, PROT-001, LOAD-001, TERM-001, BOND-001, TEST-001, WORK-001. G1, G2, G3, G4.

**Failure and correction:** A non-gate mistake receives item-specific coaching and may be corrected in the same attempt; first-action and sequence evidence remain. Gate failure ends assessment and saves the failed result. Missing technical prerequisites or broken fixture assets produce an invalid run, never a fabricated score.

**Targeted refresher:** PROTECT.INSTALL → schedule-to-device comparison; ROUGH.PANEL → mounting/labeling station.

**Essential assets:** Panel-room blockout, isolated cabinet trainer, compatible/incompatible device options, mounting and terminal targets, Engr. Volt.

**Mission-specific verification:** Test the expected state above; one deliberately wrong choice for each A item; omission/reordering of each P item; each S behavior withheld or violated; a correction and retest; and every applicable gate with its source/rule version. Confirm PWR-PROT-01 has exactly twenty stable rubric IDs and totals 100.

### 29.22 PWR-PROT-02 Wet-utility-room GFCI installation

<a id="PWR-PROT-02"></a>

**Place and tutor:** Power Plant Wet Utility Room training station; Engr. Volt. **Pacing:** 12-18 minutes. **Mode:** Guided preparation followed by a scored independent task.

**Unlock:** Complete PWR-PROT-01 with a valid pass. **Next:** PWR-PROT-03.

**Knowledge:** Teaches GFCI-specific PROTECT.INSTALL and TERM.TEST; Requires PROTECT.INSTALL, DEVICE.SELECT, GROUND.BOND, TERM.CONNECT, TERM.TEST, SAFE.ISOLATE; Reinforces SAFE.HAZARD, WORK.QUALITY; Assesses PROTECT.INSTALL, GROUND.BOND, TERM.TEST.

**Fixture and starting state:** An isolated GFCI trainer with the selected device's documented terminal layout, applicable grounding path and simulated manufacturer-prescribed functional test states. Environmental suitability and test expectations are reviewed per device.

**TESDA planning basis:** ELC741302 Element 2 and Range 5; ELC741303 Elements 1-2 and Range 1.1.2. Exact criterion applicability, electrical sources and participant approval remain controlled by the traceability matrix.

**Teaching before scoring:** Explain the device's purpose and limits, terminal labeling and selected manufacturer's virtual test sequence. Show that successful device operation does not excuse missing required grounding or unsuitable installation.

**Playable flow:**

1. Inspect the wet-location scenario and read the reviewed device/job instructions.
2. Complete a guided terminal/test interaction and begin assessment.
3. Establish the approved isolated state and select the specified suitable device and enclosure parts.
4. Mount and connect the trainer according to its reviewed terminal graph and grounding requirements.
5. Inspect and run the approved simulated functional checks, responding to the seeded failed-test variant if present.
6. Retest after any correction and submit factual acceptance or safe unresolved-defect report.

**Expected finished state:** Reviewed device installation and accepted functional test evidence; no assertion that GFCI replaces required bonding.

**Rubric:** Each item below is worth up to 5 points under Section 28.3. Each row totals 25; the attempt totals 100.

| Category | Item 1 | Item 2 | Item 3 | Item 4 | Item 5 |
|---|---|---|---|---|---|
| T Completion | Device selected and mounted | Specified connections complete | Grounding work complete | Functional test record complete | Handover complete |
| P Procedure | Read device instructions first | Verify isolation before connection | Inspect before testing | Stop and investigate failed test | Retest before acceptance |
| A Accuracy | Device/environment match correct | Labeled terminal roles correct | Grounding path correct | Test commands match instructions | Functional result interpreted correctly |
| S Safety | Control authored wet-area hazard | Use specified PPE/tools | Maintain isolated work state during correction | Do not treat GFCI as substitute for required grounding | Reject operation after unresolved failed test |

**Rule subset and gates:** SAFE-001, SAFE-002, SAFE-003, GFCI-001, PROT-001, BOND-001, TEST-001, WORK-001. G1, G2, G3, G4.

**Failure and correction:** A non-gate mistake receives item-specific coaching and may be corrected in the same attempt; first-action and sequence evidence remain. Gate failure ends assessment and saves the failed result. Missing technical prerequisites or broken fixture assets produce an invalid run, never a fabricated score.

**Targeted refresher:** TERM.TEST → GFCI instruction/test station; GROUND.BOND → separate grounding-path check.

**Essential assets:** Utility-room blockout, GFCI device/cutaway, labeled terminals, enclosure parts, simulated test/reset states.

**Mission-specific verification:** Test the expected state above; one deliberately wrong choice for each A item; omission/reordering of each P item; each S behavior withheld or violated; a correction and retest; and every applicable gate with its source/rule version. Confirm PWR-PROT-02 has exactly twenty stable rubric IDs and totals 100.

### 29.23 PWR-PROT-03 Substation-yard grounding and lightning-protection inspection

<a id="PWR-PROT-03"></a>

**Place and tutor:** Power Plant Substation Yard observation station; Engr. Volt. **Pacing:** 10-16 minutes. **Mode:** Guided preparation followed by a scored independent task.

**Unlock:** Complete PWR-PROT-02 with a valid pass. **Next:** PWR-REF-01.

**Knowledge:** Teaches Restricted-area SAFE.HAZARD and inspection reporting; Requires GROUND.BOND, TERM.TEST, PROTECT.INSTALL, DRAW.READ; Reinforces WORK.QUALITY, WORK.COMPLETE; Assesses GROUND.BOND, SAFE.HAZARD, WORK.COMPLETE.

**Fixture and starting state:** A fenced observation zone, remote inspection views and supplied reviewed records for three inspectable components. One visible discontinuity, one unavailable/uncertain record and one acceptable reference case support classification. No entry into live apparatus or earth-electrode work is interactive.

**TESDA planning basis:** ELC741302 Elements 2 and 4; Range 5; Evidence 1.1-1.7. Exact criterion applicability, electrical sources and participant approval remain controlled by the traceability matrix.

**Teaching before scoring:** Teach the observation-only scope, stop/report boundary and difference between a visual finding, a provided test record and permission to operate. Exact lightning-protection acceptance criteria remain reviewer-controlled.

**Playable flow:**

1. Read the observation authorization and locate the permitted boundary.
2. Practice one remote finding/report, then start assessment.
3. Inspect the three supplied component views and compare with the approved diagram.
4. Classify each as acceptable, defect or unable to verify using the provided evidence.
5. Attach annotations and request qualified follow-up for defects or missing information.
6. Submit a truthful report and withhold clearance where evidence is insufficient; no physical repair follows.

**Expected finished state:** Three evidence-linked findings and an appropriate safe referral; 'unable to verify' is correct when records are insufficient.

**Rubric:** Each item below is worth up to 5 points under Section 28.3. Each row totals 25; the attempt totals 100.

| Category | Item 1 | Item 2 | Item 3 | Item 4 | Item 5 |
|---|---|---|---|---|---|
| T Completion | First finding recorded | Second finding recorded | Third finding recorded | Evidence attachments complete | Referral/report complete |
| P Procedure | Read inspection scope first | Observe only from approved station | Compare record before classification | Separate observed fact from inference | Submit findings before clearance decision |
| A Accuracy | Visible discontinuity located | Uncertain record identified | Acceptable reference classified | Drawing/component mapping correct | Report conclusions match evidence |
| S Safety | Remain outside restricted area | Do not touch plant equipment | Do not request unqualified live work | Do not certify missing evidence as safe | Escalate defect through the authorized reporting route |

**Rule subset and gates:** SAFE-001, BOND-001, WORK-001; reviewed lightning-protection subset required. G5. G1/G3 are not physical mechanics in this observation-only mission.

**Failure and correction:** A non-gate mistake receives item-specific coaching and may be corrected in the same attempt; first-action and sequence evidence remain. Gate failure ends assessment and saves the failed result. Missing technical prerequisites or broken fixture assets produce an invalid run, never a fabricated score.

**Targeted refresher:** SAFE.HAZARD/WORK.COMPLETE → boundary and evidence-report decision station; GROUND.BOND → diagram comparison.

**Essential assets:** Yard backdrop, fence, fixed observation point, remote detail panels, evidence/report tablet.

**Mission-specific verification:** Test the expected state above; one deliberately wrong choice for each A item; omission/reordering of each P item; each S behavior withheld or violated; a correction and retest; and every applicable gate with its source/rule version. Confirm PWR-PROT-03 has exactly twenty stable rubric IDs and totals 100.

### 29.24 PWR-REF-01 Qualification Refresher

<a id="PWR-REF-01"></a>

**Place and tutor:** Hub training-station montage before final plant checkpoint; Manong Ohmar with Engr. Volt handover. **Pacing:** 15-25 minutes. **Mode:** Unscored guided refresher.

**Unlock:** Complete PWR-PROT-03 with a valid pass. **Next:** PWR-PROT-B01.

**Knowledge:** Teaches No new assessed concept; repair missing prior teaching as guided practice; Requires All six modules' regular missions and the first five bosses passed; Reinforces All route knowledge tags; Assesses None; unscored.

**Fixture and starting state:** Six reused safe stations: tools/PPE, signs/drawings, termination/polarity, conduit/bonding, lighting/load, protective devices/testing/reporting. Additional coaching within these stations targets weak tags from history.

**TESDA planning basis:** All in-scope TESDA units through targeted practice. Exact criterion applicability, electrical sources and participant approval remain controlled by the traceability matrix.

**Teaching before scoring:** Explain that this is a chance to relearn, not another scored exam. Revisit the lowest-achieving or safety-related tags first within each required station.

**Playable flow:**

1. Show the six-station checklist and why selected weak tags need review.
2. Station one: inspect/select a safe tool/PPE set and complete one familiar bench action.
3. Station two: interpret a symbol/diagram and choose the safe response to a warning sign.
4. Station three: complete one isolated termination-role task and interpret its virtual test.
5. Station four: inspect a conduit/wireway path and verify the intended enclosure bond.
6. Station five: install/check a sample light and interpret a branch aggregate-load card.
7. Station six: choose a specified protective device, interpret a GFCI test record and make a safe handover decision.
8. Save successful guided application at all stations, offer a break and unlock the final boss.

**Expected finished state:** All six stations completed for the current required learning-content version. Errors repeat a station without adding failures, reducing averages or awarding XP.

**Rule subset and gates:** All applicable prior reviewed rule subsets; no new electrical rule. Unsafe practice attempts trigger coaching and a station reset, not a scored failure; actual software/device faults invalidate only that practice activity.

**Failure and correction:** Repeat unsuccessful practice locally without changing scored history. Save completed stations for resumption.

**Targeted refresher:** This is the route-wide refresher. Resume unfinished stations after a break; do not require it before every final-boss retry unless assigned weak-tag refreshers call for its stations.

**Essential assets:** Reuse six module training kits and NPCs; station checklist and weak-tag explanation. No seventh environment kit.

**Mission-specific verification:** Verify all six stations are required, coaching never generates scored failures, station completion persists across restart, and final-boss eligibility changes only after the completion transaction.

### 29.25 PWR-PROT-B01 Archibald the Arc

<a id="PWR-PROT-B01"></a>

**Place and tutor:** Power Plant Main Panel Room final training reconstruction; Engr. Volt with Ohmar epilogue. **Pacing:** 18-25 minutes. **Mode:** Guided preparation followed by a scored independent task.

**Unlock:** Complete the unscored PWR-REF-01 and retain the prerequisite route passes. Also require valid passes for all three regular missions in this module. **Next:** Epilogue and open replay/statistics.

**Knowledge:** Teaches None; Requires PWR-REF-01 completed; all route passes retained; Reinforces All previously taught skills; Assesses SAFE.HAZARD, SAFE.ISOLATE, DRAW.READ, TERM.CONNECT, TERM.TEST, GROUND.BOND, LOAD.PROTECT, PROTECT.INSTALL, WORK.COMPLETE.

**Fixture and starting state:** Three familiar linked training stations share a reviewed incident brief: a diagram/work-authorization station; an isolated termination/bonding fixture; and a protection/load/GFCI evidence station. A fixed scenario combines only approved faults already encountered. There is no timed escape, live high-voltage repair or graphic injury.

**TESDA planning basis:** All in-scope unit evidence guides; exact subset must be frozen before production. Exact criterion applicability, electrical sources and participant approval remain controlled by the traceability matrix.

**Teaching before scoring:** Readiness recap only: show the assessed skills, allowed tools and safety-stop rule. Required introductions must already be recorded by the refresher.

**Playable flow:**

1. Engr. Volt presents the reconstruction of the original accident as a preventable unsafe work decision; confirm readiness after an optional break.
2. Stage one: examine the permit/drawing, identify hazards and authorize only the reviewed safe training procedure.
3. Stage two: diagnose and correct the familiar isolated terminal/bonding defects using actual graph evidence.
4. Stage three: analyze the supplied load/protection configuration and resolve the reviewed device/test issue.
5. Run the integrated verification checklist and submit an evidence-supported handover decision.
6. Clear the three fault stages only through validated work; freeze scoring on any irreversible safety stop.
7. After a saved pass, play the calm memory/Ohmar epilogue and offer statistics/export without implying professional certification.

**Expected finished state:** All specified final verification predicates and a truthful handover; the score/gate rule determines pass. Art/animation cannot independently declare the boss defeated.

**Rubric:** Each item below is worth up to 5 points under Section 28.3. Each row totals 25; the attempt totals 100.

| Category | Item 1 | Item 2 | Item 3 | Item 4 | Item 5 |
|---|---|---|---|---|---|
| T Completion | Incident analysis submitted | Repair station deliverables complete | Protection/load station deliverables complete | Integrated verification record complete | Final handover complete |
| P Procedure | Review brief before authorization | Verify isolation before modification | Diagnose before correction | Retest affected systems after correction | Authorize handover only after reviewed checks |
| A Accuracy | Drawing diagnosis correct | Terminal relationships correct | Required bond continuity correct | Aggregate load/protection decision correct | GFCI/test evidence interpretation correct |
| S Safety | Reject unauthorized/live work decision | Use required PPE/serviceable tools | Maintain isolated trainer state | Never bypass protection or substitute ground for neutral | Refuse clearance for unresolved critical fault |

**Rule subset and gates:** SAFE-001, SAFE-002, SAFE-003, DRAW-001, TERM-001, POL-001, TEST-001, BOND-001, PROT-001, LOAD-001, GFCI-001, WORK-001. G1, G2, G3, G4, G5 where the reviewed decision scenario applies.

**Failure and correction:** A non-gate mistake receives item-specific coaching and may be corrected in the same attempt; first-action and sequence evidence remain. Gate failure ends assessment and saves the failed result. Missing technical prerequisites or broken fixture assets produce an invalid run, never a fabricated score.

**Targeted refresher:** Select weak-tag stations from PWR-REF-01; retain the learner's prior full refresher completion and grant one new eligible attempt after assigned stations.

**Essential assets:** Archibald prefab, three existing trainer kits, incident brief, three-stage restoration, non-graphic memory audio/dialogue, end summary.

**Mission-specific verification:** Test the expected state above; one deliberately wrong choice for each A item; omission/reordering of each P item; each S behavior withheld or violated; a correction and retest; and every applicable gate with its source/rule version. Confirm PWR-PROT-B01 has exactly twenty stable rubric IDs and totals 100.

## 30 Spaces and asset specifications

### 30.1 Shared blockout metrics

These are proposed **gameplay layout starting values**, not electrical clearances, accessibility certification or approved installation dimensions. Use meters at Unity scale. Validate with desktop first, then seated/standing phone VR before locking them.

| Metric | Initial blockout value or behavior | Acceptance check |
|---|---|---|
| Modular construction grid | 0.5 m layout grid; 1 m structural pieces | Adjacent kit pieces align without light/physics gaps |
| Station footprint | Approximately 3 m by 3 m usable interaction area | Required panel, tool tray and feedback remain visible from one station |
| Work surfaces | Approximately 0.8-1.0 m high with adjustable viewer offset | Both seated and standing camera configurations can inspect targets |
| Station view | Principal work panel approximately 1-1.5 m in front of the calibrated viewpoint | Text and terminal labels readable without leaning into geometry |
| Transit routes | Approximately 1.5 m clear game corridor where traversal is needed | Camera capsule and station transition do not clip walls |
| Action targets | Generous invisible focus/hit areas, at least 2 degrees apparent width as an initial target | Intended adjacent terminal remains distinguishable with gamepad/reticle |
| Station travel | User-confirmed fade transition; optional 30-degree snap-turn | No forced continuous acceleration or head rotation |
| Reach | Assisted tool projection to the focused work target | No arm tracking, physical room walking or precise reach hardware assumed |
| Environment scope | Visible room plus minimal adjacent context | No open-world walking requirement or off-route puzzle gates |

Recenter changes the view reference, not the electrical graph or scored object placement. Keep ghost demonstrations and feedback out of the central task when the learner is acting. Offer Skip demonstration animation only after its instructional content is accessible as text; skipping animation never completes its practice action.

### 30.2 Room plan and workstation use

There are fifteen canonical reference spaces: three hub spaces and three each for the other four locations. Boss stations reuse the associated room kits. The refresher reuses prior training stations; it does not create another location. The older plan's count of seventeen spaces is not the current canonical room count.

| Space ID | Room | Proposed footprint | Required stations and visual focus |
|---|---|---|---|
| HUB-WORKSHOP | Tool Workshop | 8 by 6 m | Pegboard/tool tray, close selection view, one battery-lamp workpiece, maintenance/fault station, Madame case board |
| HUB-BLUEPRINT | Blueprint Room | 6 by 5 m | Legend wall, drawing desk, snap-grid panel, Phantom diagnosis board |
| HUB-LOBBY | Hub Lobby | 6 by 5 m | Ohmar dialogue point, mission map, statistics/settings access and exit station |
| RES-STORE | Sari-Sari Store | 6 by 5 m | Counter landmark, boundary/hazard illustration, isolated outlet trainer |
| RES-BEDROOM | Bedroom | 5 by 4 m | Bed silhouette away from controls, switch/lamp panel and drawing shelf |
| RES-GARAGE | Garage | 7 by 6 m | Junction-box bench, test evidence shelf and Revvy trainer |
| SCH-HALLWAY | Hallway | 12 by 3 m | Accessible EMT wall rack with clear beginning/end markers |
| SCH-CLASSROOM | Classroom | 8 by 6 m | PVC wall rack, instruction/PPE tray; desks remain background |
| SCH-LAB | Laboratory | 9 by 7 m | Conduit/wireway rack, metal enclosures, continuity station and Floater |
| FAC-CONTROL | Control Room | 7 by 5 m | Track-light trainer and branch-load desk reused for Lord Overload |
| FAC-WAREHOUSE | Warehouse | 12 by 10 m visible slice | Exterior-facing fixture rack, supported route and coverage marker |
| FAC-MACHINE | Machine Floor | 12 by 10 m visible slice | Static machine boundary, task-light station and work-report board |
| PWR-PANEL | Main Panel Room | 9 by 7 m | Separate trainer boundary, panel station and three final-boss task anchors |
| PWR-WET | Wet Utility Room | 6 by 5 m | Hazard depiction outside dry interaction station, device/test trainer |
| PWR-YARD | Substation Yard | 14 by 10 m visible slice | Fenced observation point, remote close-up panels and reporting tablet |

Final proportions can follow the approved reference images after the stations pass interaction testing. Do not stretch a whole generated room to match this table. A room's critical path is arrival → tutor/brief → teaching/task station → result/exit. Sightlines must show the next station from the current one; optional scenery never contains a required hidden task.

### 30.3 Modular asset packages

Shared architecture: floor, wall, corner, ceiling, doorway, window, trim, door, fixture mount, workbench, shelf and signage surface. Decorative wear and Filipino environmental detail should support location identity without hiding technical labels. Each module supplies collision at room boundaries and simple interaction colliders only where needed.

Teaching kit: tool tray, pegboard, four primary tools, inspection variants, PPE display, quarantine tags, ghost-tool proxy, job cards, symbol atlas, drawing canvas and test/report panels.

Electrical trainer kit: one isolated battery-lamp blockout for the hub, labeled terminal nodes, connector/wire states, sample conductor, switch, outlet, lamp, junction box, conduit segments/bends, fittings/supports, cable/wireway/tray pieces, metal enclosure bond points, lighting mounts, branch-load panel, specified protective-device models and GFCI trainer.

Every functional prop specification includes assetId, teaching purpose, mission IDs, scale/pivot, named interactive targets, state variants, allowed movement, material count, LOD/triangle budget, texture size, collider type, required source/license evidence and its review state. Use graph/measurement data for validity, not mesh shape or a decorative wire alone.

Characters/bosses already have optimized review prefabs. Select the matching prefab from the asset register; do not regenerate them from old prose. The supplied appearance takes precedence over earlier costume descriptions. Final scene placement, facial/hand detail and mission animation integration remain separate work.

### 30.4 Order of art work

First block out all mission stations with labeled primitives. Prove the hub tools mission end to end before producing the hub's final kit sample. Reuse the sample kit across hub rooms after owner review. Build other locations as blockouts while functional mission coverage grows; apply finished kits only after each mission's anatomy and rule behavior are accepted.

Environment reference images establish intended mood and composition, not collision, route geometry, electrical correctness or an automatic license for generated props. Technical diagrams and safety symbols require their own reviewed source records.

## 31 Interface and offline instructor flows

### 31.1 Screen contract

Preserve the current coded visual language and reusable screen/provider interfaces. These are proposed behavior specifications, not a request to replace the coded UI with reference-image backgrounds.

| Screen | Required information | Primary actions and states |
|---|---|---|
| Brand/start | CircuiTrain wordmark or approved aspect-correct animation | Skip animation, Continue; no network spinner |
| Role selection | Learner and Instructor roles, local-only explanation | Enter role; Back |
| Learner profiles | Local pseudonym/profile list, optional PIN lock | Create, select, back up profile; no mandatory real name/email |
| Instructor setup/login | Separate setup route, local identity and PIN | Set up with research-team code, unlock, recover from backup instructions |
| Calibration | Look, recenter, controller test, audio/subtitles and comfort | Confirm controls, use desktop fallback in development, pause on missing input |
| Home/Hub | Continue, mission map, personal history, settings | Resume permitted route, choose earlier unlocked mission |
| Mission map | Five locations, six modules, lock reasons and pass progress | Open module; locked item explains exact prerequisite |
| Mission list | Three regular entries and boss; final module also shows refresher | Open briefing; explicitly distinguish practice/replay |
| Briefing | Objectives, taught/reused knowledge, rubric overview, applicable safety-stop rules, tool/PPE list, pacing estimate | Review lesson, Start, Back; unavailable fixture shows blocker |
| Teaching | One concept, readable explanation, demo and guided action | Next after practice, repeat, pause; no scored-attempt counter |
| Task HUD | Current objective, focus/tool, circuit/work state, active-time display if enabled, hint and pause access | Act, inspect, request hint, submit |
| Results | Saved score / 100, competency outcome, one contextual correction when needed, saved/pending indicator; category/item evidence and attempt ID through optional Details | Next mission when implemented/unlocked, Replay/Retry through the existing refresher gate, Back to missions and optional Details; short focus/activation SFX |
| Learner history | Averages, attempt counts, rates, coverage and chronological evidence | Mission filter, attempt details, Share Progress |
| Instructor roster | Local consenting student associations and import freshness | Add student, select student, Import Progress |
| Instructor student view | Imported overview, graphs, history, evidence and separate notes | Filter, annotate, inspect import provenance, export allowed research fields |
| Transfer preview | Pseudonymous identity, range, content versions, added/duplicate/conflict counts, assignment target | Confirm import, change assignment, cancel |
| Settings | Audio, subtitles, text size, comfort, recenter and input profile | Apply/revert; role-specific backup and privacy actions |

Phone profiles, statistics, file sharing and instructor dashboards use a readable flat-screen mode outside the viewer. VR task mode uses large world-space panels and reticle/controller navigation. The transition must pause safely and explain when the phone should be removed from the viewer; never require reading a dense instructor table stereoscopically.

### 31.2 Statistics definitions and presentation

For the active reduced campaign, show coverage against six scored tasks (the first lamp plus five bosses) and eleven total parts; the five introductions use an unscored completion state. Retained historical attempts remain readable under their exact mission/version meanings and do not supply new-part unlocks or completion. The 24-mission and qualification-refresher denominators below describe the archived 25-card campaign only, not the active dashboard.

Show both achievement and exposure: Overall Average with attempted scored missions out of 24, missions passed out of 24, and qualification-refresher completion separately. A high average over one mission must not look like full-route mastery.

Default overview shows Latest activity, Overall Average, overall Pass/Fail Rate, valid attempt count, invalid attempt count separately and outstanding refresher. Per-mission detail shows latest/best/average, pass/fail counts and category item evidence. All six bosses count as scored missions in averages and coverage. Guided teaching, targeted refreshers, orientation and qualification refresher do not.

Graph rules: chronological score dots/line with the 60 threshold; gate-failed attempts have a distinct symbol and text label even if above the line; invalid attempts appear as labeled non-scoring events, not zero points. Category bars range 0-25. Module-average bars include only attempted missions and state the coverage denominator. Every graph has a matching textual/table view.

When there are no valid attempts, show Not available rather than 0% pass rate. Clock skew on imported devices is flagged without rewriting original timestamps; retain source sequence and import order for audit.

### 31.3 Offline association and import

1. Instructor sets up their local role on their phone and adds a consenting roster student. The roster's local name is not part of the learner's transfer file.
2. Learner opens Share Progress, previews the pseudonymous Transfer ID and included history, then creates a versioned .ctrain package.
3. Learner uses Android sharing to send it through an app or other chosen method. CircuiTrain does not access social-media credentials or guarantee that a messenger preserved the filename.
4. Instructor saves the received file and selects Import Progress. The system validates it before changing the roster or history.
5. Preview shows whether this Transfer ID is known, content versions, included dates, counts, checksum result and any conflicts.
6. For first import, the instructor selects the consenting roster record and explicitly confirms. Later imports suggest the established association.
7. A transaction merges new immutable attempts by ID, stores import provenance and commits or rolls back as a unit.
8. The student dashboard recalculates from imported evidence and displays Data received on plus Latest source activity, so it is not mistaken for a live online feed.

Default export is the learner's complete local history; later incremental packages may be added only when their merge behavior is verified. An instructor sees imported evidence, not automatic access to the learner's phone. Notes and locally recorded refresher suggestions stay on the instructor's phone in this release; they do not remotely lock the learner's game. The learner's own progression/refresher rules remain authoritative locally.

### 31.4 Transfer failures and integrity

Proposed parser limits: 25 MiB input, 50,000 attempts and 500,000 event rows per import, with an actionable request for split exports rather than silent truncation. Confirm these limits against real study logs and phone memory. Prefer a plain versioned JSON envelope initially; archive support requires decompression limits and path traversal checks before adoption.

The envelope includes payload plus checksum of its defined canonical UTF-8 payload bytes. Store the checksum algorithm/version; do not hash an arbitrary reserialized object with unstable field order. The checksum detects corruption, not malicious tampering. Offline learner-controlled evidence is not independently authenticated and should be corroborated by the study procedure where needed.

Reject malformed/future schemas, invalid ranges, missing required identities and unsupported required content versions before mutation. A same-ID identical attempt is a duplicate; a same-ID different payload is a conflict, never last-write-wins. Quarantine a conflicting attempt and its dependent events together. Show added/unchanged/rejected/conflicting counts and keep a rollback-safe import ledger.

No deletion occurs on import. Administrative reassignment changes only the roster association and creates an audit note; it does not rename the source Transfer ID or rewrite attempt evidence. Do not infer student identity from a social-media sender name or filename.

### 31.5 Privacy and account limitations

Local Instructor Mode separates roles and discourages casual access; an embedded offline setup code is not institutional verification. PIN reset without a verified online identity must not claim to prove ownership. Use a documented device-owner/research-team recovery process and backups; never add a universal hidden bypass.

Migrate away from the existing plaintext prototype password field before participant use. Preserve a controlled recovery path for existing profiles without copying raw credentials into analytics or .ctrain exports. Research-team policy governs retaining or removing identity-bearing legacy backups. Device theft, shared-phone access, missing backups and intentional file editing remain explicitly documented offline risks.

## 32 Narrative and presentation direction

### 32.1 Story beats

Opening: a brief, skippable, non-graphic memory fragment, then Ohmar's welcome and the player's chosen local name/pseudonym. Do not require legal identity to support the amnesia story.

Hub: Ohmar welcomes the learner to Workshop lamp, then teaches Tools and circuit basics. In close-up demonstrations, unwanted copper contact changes the visible current path and trips the simulated protection; the learner practises correction. Madame Short's final encounter personifies that fault with a brief menacing entrance and reactive movement. Phantom Phase is historical content, not a separate active encounter. Completing the workshop demonstrates these internal simulation skills, not professional qualification.

Residential: Aling's concern is keeping the shop and home working. The player learns that convenience shortcuts have consequences and that out-of-scope utility work should be referred. Revvy closes the difference between apparent function and correct installation.

School: Amparo connects workmanship to protecting other people. Conduit quality and grounding are visibly cumulative. The Floater makes the unseen bonding path legible through reviewed diagnostic evidence.

Factory: Jouel emphasizes coordination, mounting/routing and clear completion reports. Lord Overload connects a collection of apparently acceptable individual loads to their shared branch.

Plant: Volt stresses work authorization, evidence and knowing one's limits. After the refresher, the final reconstruction shows how skipped controls and systemic negligence led to the accident. A pass leads to a calm conversation with Ohmar about remembered habits and responsibility, not a magical medical cure or a license award.

### 32.2 Dialogue contract

Every teaching beat has stable IDs for intro, demonstration explanation, objective, success, error reason, hint and summary. Defaults are short Taglish lines with exact English tool/symbol terms. Subtitles carry the full meaning. One sentence introduces the concept, one explains its role or limit, then the learner acts. Do not front-load the whole inventory.

Proposed tone samples, not final recorded script:

- Ohmar: “Basahin muna natin ang task. Aling tool ang para sa trabahong ito?”
- Aling: “Kailangan naming gumana ang ilaw, pero ayoko ng delikadong shortcut.”
- Amparo: “Hindi sapat na maayos tingnan. Ipakita mo ang inspection result.”
- Jouel: “Tingnan ang buong branch, hindi isang load lang.”
- Volt: “Kung kulang ang ebidensiya, huwag munang magbigay ng clearance.”

Safety explanations must be reviewed in both intended language and subtitle wording. A line marked source review required is never silently synthesized into participant-facing voice-over. Voice recordings are optional for functional completion; missing audio must not block a mission.

### 32.3 Boss and animation rules

Boss health is three validated fault-resolution stages, not damage from button presses. Madame/Phantom use case or diagram milestones; later bosses use evidence, correction and verification. Repeatedly toggling a completed objective cannot reduce health again. A gate failure stops the encounter regardless of remaining health.

Use current Idle/Talk/Acknowledge or Idle/React/Resolved clips as integration placeholders. Additional pointing, tool handling, facial expression and hand poses require animation specification and visual review. No procedural idle clip is evidence that a character can convincingly demonstrate a precise electrical procedure.

The player has no visible full body. First-person hands follow assisted gamepad tool interaction, not assumed tracked motion controllers. A demonstrator ghost can use simplified tool motion and highlighted targets until authored hand animation is available.

### 32.4 Sound, effects and accessibility

Use clear confirmation/error sounds, gentle dialogue ducking, mechanical tool feedback and restrained location ambience. Critical information is always textual as well as audible. Distinguish selection, confirmed action, successful verification and saved result so the player can tell what happened.

Corruption, arcs and restoration effects stay outside the main work surface, have a reduced-effects setting and never flash rapidly or require the player to endure a simulated injury. Camera shake and sudden brightness changes are off by default for phone VR. Restoring a room changes lighting within the mobile budget; it does not spawn many expensive realtime lights.

Provide repeat instruction, adjustable text size, subtitle visibility, color-plus-shape status, dominant-hand preference and pause/recenter. Alternatives may change presentation and input precision but not silently alter rubric points or electrical acceptance criteria; log the assistive configuration for research interpretation.

## 33 Implementation contracts

### 33.1 Observed code baseline on 2026 09 11

This is a source inspection snapshot, not a fresh full-game test result.

| Existing component or file | Observed responsibility or gap | Required migration |
|---|---|---|
| Scripts/Missions/MissionManager.cs | FSM-based objectives and Competent/NotYetCompetent result; optional time limit | Add/compose event-driven task evaluators and versioned four-category result; retain rating adapter and safety gate |
| Scripts/UI/Data/ProgressRules.cs | Stars from competency, hazards and time; XP constants and rank thresholds | Separate reward policy from score; review proposed untimed score-based mapping |
| Scripts/UI/Mock/MockMissionDataProvider.cs | Older ten visible mission records: three Tools, three Symbols and one for each later module | Replace with the eleven active IDs in Section 9; neither this mock nor the old 25-card library represents runtime completion |
| Scripts/UI/Mock/MockPlayerProgressProvider.cs | In-memory seeded progress | Persistent provider derived from immutable attempts and refreshers |
| Scripts/UI/Mock/MockSessionStateProvider.cs | Simulated live session state and debug outcomes | Production session adapter using real graph, actions, rubric and save lifecycle |
| Scripts/Session/PlayerProfileStore.cs | PlayerPrefs profile JSON including raw pw field | Local role/profile migration with protected PIN handling and pseudonymous exports |
| Scripts/Dashboard/InstructorDashboard.cs | Existing instructor/prototype history presentation | Roster association, transactional import, immutable attempt evidence and source freshness |
| Scripts/Tutorial/FocusRig.cs and FocusTarget.cs | Existing focus implementation | Review phone-VR comfort before enabling framing or rotation |
| Packages/manifest.json | Input System and URP present; no Cardboard or SQLite package dependency found | Pin and verify the chosen integrations; do not claim Android XR/data readiness from plans |
| Editor/CharacterAssetPipeline.cs | Published optimized prefabs with asset-only validation | Mission placement, runtime rendering and target-phone acceptance remain |

Paths in this table are relative to Assets/_CircuiTrain except the package manifest. Read actual definitions and current changes before editing; names do not prove that a feature is integrated.

### 33.2 Proposed content and runtime data

MissionDefinition fields: canonicalId, legacyAliases, contentVersion, rubricVersion, teachingVersion, approvalStatus, locationId, roomId, moduleId, sequenceIndex, mode, tutorId, bossId, prerequisites, knowledge relationships, teaching beats, fixtureId/version, objective predicates, twenty rubric items or unscored station rules, applicable gates, permitted actions, expected safe/defective outcomes, pacing estimate, asset dependencies, feedback keys and source approval references.

RubricItem fields: stableId, category, maximumPoints, evaluatorId, targetIds, accepted alternatives, observation interval, repeatability, first-attempt result, correction result, earnedPoints, evidenceEventIds, knowledgeTags and ruleReferences. Keep evaluator logic testable outside a rendered scene.

Attempt fields supplement Section 17: validity status, mode, outcome, terminal reason, immutable content/rubric snapshot hash, scene/fixture version, scenario seed, teaching/hint configuration, recoveryOfAttemptId, source installation ID, selected input profile and persistence status. A timestamp alone is not a unique ID.

Separate services: catalog, teaching coordinator, mission runner, action validator, graph/rule service, rubric evaluator, attempt repository, progression/refresher service, export/import service and UI providers. Each service has one authoritative source; do not duplicate scoring in result screens, database queries and boss logic.

### 33.3 Canonical IDs and migration

Proposed alias migration preserves imported legacy evidence:

| Existing mock ID | Canonical mission ID |
|---|---|
| msn-basic-tools-01 | HUB-TOOLS-01 |
| msn-basic-tools-02 | HUB-TOOLS-02 |
| msn-basic-tools-03 | HUB-TOOLS-03 |
| msn-electrical-symbols-01 | HUB-DRAW-01 |
| msn-electrical-symbols-02 | HUB-DRAW-02 |
| msn-electrical-symbols-03 | HUB-DRAW-03 |
| msn-wire-termination-01 | RES-TERM-01 |
| msn-conduit-installation-01 | SCH-ROUGH-01 |
| msn-lighting-circuit-01 | FAC-LIGHT-01 |
| msn-protective-devices-01 | PWR-PROT-01 |

Validate the actual old record semantics before applying an alias: a generic mock “module” record is not automatically proof of the full detailed mission. Mark unsupported legacy/demo data as prototype evidence excluded from research aggregates. Preserve its source ID and migration explanation. Never fabricate attempts for the two missing later missions or bosses from a single old module result.

Use canonical IDs for all new authored content. Names, local file paths, scene order and translated labels are not identifiers.

### 33.4 Durable results and file schema

One transaction finalizes attempt header, category/item results, ordered evidence, safety outcomes, progression changes, refresher assignment and export bookkeeping. UI derives a result only from that saved record or an explicitly pending frozen result. Enforce unique attempt/event IDs and foreign keys; duplicate completion callbacks must be harmless.

Export payload shape:

```text
schemaVersion, exportId, createdUtc, sourceInstallationId, transferId
appVersion, contentVersionManifest
learnerPseudonymousId
attempts[], rubricItems[], events[], violations[], safetyGates[]
refresherAssignments[], refresherCompletions[], teachingCompletions[]
payloadChecksumAlgorithm, payloadChecksum
```

Do not export local instructor credentials, roster names, profile passwords, device secrets or other learners' history. Recompute all summary numbers from imported evidence. Unknown content versions must not be silently graded with the current rubric. Keep compatible historical evidence with its version, or quarantine it with an actionable reason.

### 33.5 Research reproducibility

Record whether a result came from a supervised participant run, internal developer run or demonstration profile. These datasets must be separable without guessing from a username. Test fixtures and seeded mock progress never enter a research export.

Skill retention is a research question, not established by replay counts or higher game scores alone. The research lead defines pre/post measures, delayed retention if applicable, participant assignment and analysis. The game supports those measurements through stable versions and evidence export; the GDD does not assert efficacy before data exists.

## 34 Verification and production gates

### 34.1 Document and catalog acceptance

A document/catalog check must find exactly 25 unique canonical mission IDs, 24 scored rubrics with four categories totaling 25 each, one unscored six-station refresher, a reachable acyclic first-time route and no unintroduced prerequisite tag. The following are content-design checks, not proof the Unity game implements them.

Test the scored/practice boundary explicitly: an incorrect guided choice cannot create a failed scored attempt; confirming Ready starts the assessed lifecycle; a new concept introduced by a boss is practiced before its first scored use.

### 34.2 Automated behavior cases

| Test family | Required cases and expected result |
|---|---|
| Threshold | For normally submitted valid attempts, 0, 59, 59.5 fail; 60 and 100 pass only when gates pass; no rounding promotion |
| Safety override | High numeric score plus failed gate remains failed; earned score unchanged; gate explanation retained |
| Item arithmetic | Every mission has twenty unique items; T/P/A/S each max 25; no extra generic/time penalties |
| Correction | Corrected T deliverable may earn 5; corrected A earns 2.5; irreversible P/gate failure cannot be erased |
| Repeated events | Duplicate event/result callback does not add points, XP, attempts or boss damage |
| Aggregates | Unattempted/invalid/practice excluded; bosses included; equal mission weighting; no-data labels correct |
| Progression | Valid pass retained after later fail; next route gate checked; final requires six refresher stations |
| Targeted refresher | Two-fail and low-average triggers; no recursive assignment; one retry grant; invalid interruption preserves grant |
| Graph validity | Correct roles, incorrect roles, missing connection, enclosure present-but-unbonded and shared aggregate overload |
| Test evidence | Wrong instrument/mode/target/units, abnormal result, correction and successful retest |
| Content coverage | All 25 catalog entries load required scenes/evaluators; tool/drawing tasks do not require a live circuit state |
| Recovery | Pause/restart/background loss, crash recovery link, incomplete save and result transaction retry |
| Abandonment | Confirmed quit after assessed interaction records Failed/Abandoned with earned score and no fabricated safety gate; technical invalidation stays excluded |
| Import | Valid package, duplicate, same-ID conflict, wrong assignment, truncated file, unsupported schema, size limit and rollback |
| Privacy | No plaintext credentials in runtime store/export/logs; role-specific queries; research export excludes direct identifiers |
| Input/UI | Controller-only task completion, desktop fallback, focus return, recenter, no forced VR head rotation |
| Assets | No missing serialized references, production mock dependency, raw high-poly source reference or player full-body instance |

Electrical expected safe/unsafe/boundary cases are reviewed with the exact fixture and source version. Tests must not simply mirror an unverified implementation's answer and call it standards compliance.

### 34.3 Vertical slice acceptance

First complete HUB-TOOLS-01 from fresh profile to teaching, assessment, save, result, restart, history and export. Then import that file on an instructor test installation and verify identical item/aggregate values. Repeat after an intentional fail and retry. This is the production-pattern checkpoint before copying authoring work to the other 24 entries.

The second integration checkpoint is RES-TERM-03 because it exercises graph connections, simulated instrument evidence, correction and retesting. The third is the full route using blockouts, including all six bosses and the final refresher. None of these checkpoints requires final environment art.

### 34.4 Device and defense gates

Before Android acceptance: verify Cardboard rendering, gyro/recenter, supported controller profile, flat-screen role/statistics mode, IL2CPP database operations, Android file picker/share, lifecycle recovery, readability, audio and thermal behavior on the actual study phone. The 60 FPS target is a measurement goal, not an achieved result. Record device/build/settings, frame-time distribution, memory, thermal behavior and session duration.

Before participant use: approved source/rule/rubric records, frozen mission versions, privacy/research protocol and supervised test procedure. Before defense: freeze the known demo route, prepare clean demonstration profiles clearly separated from research data, test offline startup/import/export and retain a backup APK plus compatible data. Do not alter package identifiers, signing or database schema casually during the defense freeze.

## 35 Astra execution brief and decision register

### 35.1 What Astra can do from this GDD

Astra can author the production catalog, mission/task state machines, teaching beats, proposed item rubrics, tests, blockout scenes, coded UI integration, SQLite providers and offline transfer workflow without inventing a new game structure. It can integrate the existing character/boss prefabs and use the space/prop specifications for measured blockouts. It should implement a complete tested pattern before cloning it across the route.

The GDD is sufficient as a **design brief**, not as a replacement for the Unity repository, binary assets, licensed references or hardware access. For code work, provide the repository and this file. For a planning-only Astra conversation, this file contains the route and intended behavior without needing the earlier chat history.

### 35.2 Copyable implementation instruction

> Continue CircuiTrain using this GDD as the design authority and the repository AGENTS.md for working rules. First inspect the current code, packages and dirty files; do not assume the status snapshot is still current. Preserve unrelated work. Implement one complete HUB-TOOLS-01 learner-to-instructor export/import slice using the existing UI provider interfaces and desktop fallback. Use the proposed details in Sections 26-36 for internal prototypes, including the think-first adaptive feedback flow, flag any material change for review, and do not mark electrical rules or participant content approved without the required source and reviewer records. Then expand in the Section 27 route order, prioritizing complete functional mission coverage over final environments. Update the traceability matrix and tests alongside each mission. Report what is implemented, what was tested, what remains proposed and what is blocked. Never fabricate test passes, electrical limits, asset licenses or hardware results.

### 35.3 Decision and approval register

| Item | Current state | Who resolves it | Work that may continue |
|---|---|---|---|
| Core game, route, offline roles, threshold and first-person direction | Agreed | Owner records changes only if needed | All in-scope design and internal implementation |
| Detailed mission cases and twenty-item rubrics | Proposed in Section 29 | Owner for scope/pacing; electrical/research reviewer for assessed content | Internal blockouts, evaluators and tests |
| Partial credit, one-retry refresher grant and reward alignment | Proposed in Sections 27-28 | Owner and research lead | Isolated scoring/progression tests and review build |
| Electrical numbers, diagrams, safe work/test procedures and critical gates | Citation/review required | Qualified electrical reviewer with normative sources | Clearly labeled internal fixtures; no compliance claims |
| First tool tutorial interaction | Latest owner refinement recorded 2026-10-04: brief demonstration, manual lock/turn, grip/move/lock/release and separate meter clips; automatic next lesson in Main | Developer implements and verifies; electrical reviewer reviews technical statements | Guided simulation controls under Sections 8.1 and 29.1; physical dexterity/phone acceptance remain unverified |
| First two mission interactions | Latest owner presentation correction 2026-10-04: close work/operation views, a workshop side tool rail during use, no red-tag step, explicit set-aside/report in M1; overhead M1 identification and practical M2 lamp retained | Developer implements/verifies; revised curriculum, fixture and rubric remain subject to qualified/research review | Main integration using existing tools and the tabletop trainer; decorative brown-backed wall circuit; preserve all historical assessment/preparation records |
| Final dialogue wording and teaching demonstrations | Brief contextual dialogue and actual tool operation required; final wording and motion remain draft | Owner; electrical reviewer for technical statements | Implement the operation loop with supplied tools and explicit fixture gaps; dialogue or selection cannot substitute for use |
| Environment look | References exist; metrics proposed | Owner after one playable kit sample | All measured mission blockouts |
| Character provenance and advanced animation | Basic prefabs exist; source/license fields and final motion review remain | Owner supplies provenance; developer/owner review animation | Basic prefab integration and non-final motion |
| Study phone, viewer and controller | Unselected | Owner/research team | Desktop fallback and abstract input integration |
| Study duration, mission subset and efficacy protocol | Outside this design's authority | Research lead/adviser | Full route implementation and versioned evidence logging |
| Android identifier, signing and release distribution | Identifier proposed, not confirmed | Owner | Local development builds where configuration permits |
| Cardboard, SQLite and full production-provider migration | Planned, not validated complete | Implementing developer | Integration and smoke tests against exact Editor version |

### 35.4 Completion statement

This GDD now covers the entire planned game route at detailed draft-design level. It deliberately exposes the remaining approval-dependent specifics rather than making them look settled. Final electrical parameter sheets, final dialogue recordings, final environment meshes and actual device measurements are production outputs that must be attached or recorded as they are approved; none may be substituted with invented evidence.

Change log for version 0.7: preserved locked decisions; added the full route and 25 mission cards with 480 proposed rubric items; defined teaching/assessment separation and refresher edge cases; specified room/asset plans and offline screens; documented source-code migration gaps; added acceptance tests and a copyable Astra brief. No gameplay code, scenes, packages or user records were changed by this document expansion.

Document verification on 2026-09-11: `Tools/validate_gdd.ps1` passed the declared inventory/order, 25 unique card anchors and matrix links, required card fields, 24 four-category rubrics with 480 criteria, registered knowledge tags and earlier teaching for prerequisite tags. This is a structural document check, not proof of electrical validity, learning efficacy or implemented Unity behavior.

## 36 Adaptive feedback and reflective coaching

### 36.1 Purpose and design rule

Every assessed mission ends with a short, supportive result summary generated from the attempt evidence. The system is a **Branching Feedback System (BFS)**, also called adaptive coaching feedback. It must help the learner understand the next step without immediately revealing the complete solution.

The detailed authoring workbook for individual mistake and gate rules is [Adaptive Feedback Content Specification](Adaptive_Feedback_Content_Spec.md). Keep the GDD as the experience contract and use that file for the growing rule catalog.

The learner is never told that they are a bad or incapable electrician. Feedback describes an observed action, its consequence, and a next opportunity to improve. Technical correction is progressively disclosed only when the learner asks for more help or completes a refresher.

### 36.2 Feedback priority tree

Evaluate and display feedback in this order:

1. **Safety gate:** If a critical safety gate failed, explain the hazard category first. Do not disclose a complete workaround on the first screen.
2. **Mission objective:** Identify the most important incomplete or unresolved objective.
3. **Largest improvement category:** Select the highest-impact evidence gap from Task Completion, Procedure, Technical Accuracy or Safety.
4. **Next action:** Offer one concrete review, reflection or practice action.

If several issues exist, show at most three learner-facing items: the highest-priority safety issue, the largest scoring issue and one next action. Keep the complete list in the attempt record for the instructor and history view.

### 36.3 Three outcome branches

| Branch | Condition | First-screen wording pattern | Optional next step |
|---|---|---|---|
| Competent | Score >= 60 and all applicable gates pass | Celebrate the demonstrated skill; mention one polish opportunity only if useful | Review evidence or replay for mastery |
| Passed with practice recommended | Score 60-69 and all gates pass | Confirm the pass, name the skill that can become more consistent, and encourage another practice | `Review this skill` or targeted refresher |
| Not yet competent | Score < 60, or any gate fails | Recognize what was done safely or correctly, identify the priority gap, and invite another attempt | `Think it through`, then optional hint/refresher |

Use a separate **Safety review required** label whenever a gate fails. A high score never hides a safety failure; a safe but incomplete task is praised for safe behavior while the missing objective is identified.

Suggested concise result examples:

- `Strong result - 90. Your task was completed accurately. One safety check can become more consistent.`
- `Passed - 61. You are meeting the requirement. Which procedure step would you repeat before the next attempt?`
- `Safe start, unfinished task - 55. Your isolation behavior was a good choice. What remaining connection or test would make the task complete?`
- `Safety review required - 90. Your score was high, but one safety gate needs attention before this task can count as competent.`

### 36.4 Think-first disclosure ladder

Owner correction, 2026-10-05: Main's compact saved result shows the numeric score and competency status directly, with Next mission, Replay/Retry, Back to missions and optional Details under Section 8.1. This supersedes the September 28/29 hidden-score/one-action presentation. Do not require a reflection question, hint ladder, paragraphs or a series of choices to proceed. M1 selection/refresher actions use highlight plus Confirm without dragging; M2 practice uses the actual lamp operations. The disclosure ladder below remains optional reference material inside Details and must not interrupt practical play.

The optional detail view may use this disclosure ladder:

1. **Summary:** score, outcome, one evidence-based sentence and the primary action button.
2. **Reflection prompt:** a short question that asks the learner to recall a rule, sign, tool function or previous mission before seeing the explanation. Example: `Before you review the answer, which condition should be verified before restoring power?`
3. **Choice:** let the learner choose `I want a small hint`, `Show the evidence`, `Review the related lesson` or `Try again later`. Do not force a hint.
4. **Hint:** reveal the relevant principle or evidence category, not the full step-by-step answer.
5. **Explanation:** after the learner requests it, show the concise correction, why it matters and the safe next action.
6. **Refresher:** offer a targeted unscored station or prerequisite mission when the rules in Section 9 require it.

Voice-over may suggest `Review what happened` or ask the reflection question, but it must never open the full answer automatically. Subtitles and controller-selectable buttons provide the same information for accessibility.

### 36.5 Mistake-to-coaching rule records

Every important assessed error and safety gate must map to a versioned feedback rule. At minimum, rules cover wrong tool, wrong instrument mode, wrong target or terminal, missing bond/ground, polarity or connection error, skipped test, incorrect conduit support, overload, unsafe energized action, incomplete restoration and abnormal test result.

Each rule contains: `feedbackRuleId`, `condition`, `priority`, `headline`, `reflectionPrompt`, `hintText`, `evidenceText`, `safeNextAction`, `voiceCue`, `refresherId`, `knowledgeTags`, `sourceReferences`, `contentVersion`, `audience` and `approvalStatus`. The rule selects wording from the mission/content version used for the attempt; later content edits must not rewrite historical feedback.

For each rubric item, author three supportive states:

- **Complete:** encouragement plus the demonstrated evidence.
- **Passed with practice:** encouragement, the observed gap and one question or practice suggestion.
- **Not yet competent:** encouragement for any correct or safe behavior, the priority correction and an invitation to retry or review.

These are coaching states, not labels of personal ability. Avoid `You are wrong`; use `This result shows...`, `The next thing to check is...` and `You are close; try...`.

### 36.6 Learner, hub and instructor surfaces

The learner result screen keeps the coded UI style and shows the saved score, brief competency outcome, any necessary safety/completion reason, Next mission, Replay/Retry, Back to missions and optional Details. Category bars, evidence and further coaching remain optional; do not add the older reflection/hint/action list to the default result screen. Apply the October 5 controls and availability rules in Section 8.1.

The hub adds `My Progress`, `Mission History`, `Review Mistakes`, `Recommended Refreshers` and `Continue Training`. `Review Mistakes` groups repeated weak knowledge tags rather than displaying a wall of individual errors.

The instructor view shows the same learner-facing result plus full evidence: repeated weak skills, safety-gate history, correction count, selected hints/refresher, and the exact content/rubric version. Export/import preserves these records without exposing credentials or other learners.

### 36.7 Acceptance and implementation constraints

- A learner can finish, save and reopen a result without viewing the explanation.
- The full answer is never displayed on the first result state.
- Selecting a hint records the choice but does not subtract points after the attempt is finalized; hint policy must be explicit per mission.
- Reflection prompts are short enough to read/listen to in one pass and have a controller/desktop answer path.
- Feedback is derived from immutable evidence, not hand-written result-screen conditionals.
- Duplicate result callbacks cannot duplicate feedback history, refresher grants or progression.
- All feedback rules and prompts are localized through stable keys and reviewed for supportive language.

This system is an addition to the scoring and refresher model; it does not change the 60-point pass threshold or safety-gate override. It makes the reason for a result understandable while preserving productive struggle and learner agency.

Change log for version 0.8: added Section 36, Adaptive feedback and reflective coaching, including evidence-priority branching, think-first disclosure, supportive three-state messages, mistake-to-rule mappings, learner/instructor surfaces and acceptance constraints. Updated the Astra handoff scope from Sections 26-35 to Sections 26-36. No gameplay code, scenes, packages or user records were changed by this document update.
