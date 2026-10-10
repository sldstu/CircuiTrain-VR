# First-mission tool teaching

Owner request: explain what each tool is and does, demonstrate its use one at a time with its controls, then let the player use it. Preserve short cues and hands-on gameplay inside the actual Main scene.

## Changes

- Each lesson displays the named supplied 3D tool and a short purpose cue for five seconds. Other full-size tools are stowed. Pliers grip and position a wire; the wire stripper removes its insulation to expose copper.
- Demonstrations use a separate, unscored instance of the same operation state used by the player. Each visible action has its matching mouse, keyboard and controller control cue. Demonstrations show selection, movement, screwdriver locking/ordered clockwise rotation, independent meter clips and activation, or held grip/movement/separate lock/release for the two jaw tools. Existing close views, magnified stripping, part guidance and SFX remain active.
- Each demonstration lasts approximately fourteen to twenty-three seconds, including brief pauses before actions and a visible outcome. The player then selects and operates that tool; only successful player operation advances to the next tool. Introductions and demonstrations have no dialogue choices or Next buttons.
- The mission header distinguishes meeting the tool, watching its controls and the player's turn. Practice hints include WASD/Enter and show grip, lock and release when needed.
- M1's ready screen offers optional **Review tool lessons** for prepared accounts. Review uses temporary practice state, returns to the prior ready/result stage, and leaves saved preparation, assessment history and refresher requirements intact. It cannot start during an active assessment or replace a required retry refresher.
- GDD Section 8.1 and owner decision 27 record this teaching clarification. Existing assessment/rubric versions, historical evidence and competency gates are retained.

## Verification

Unity EditMode passed **238/238 tests**, with zero failures, ending `2026-10-05 16:45:02Z`. The three new review tests cover successful manual review without durable changes, cancellation/restart, active-assessment exclusion and preservation of a required refresher and saved result.

Final-source actual Main passed **1,582 checks with zero failures** at `2026-10-05T16:56:25.2193461Z`. The [Main walkthrough report](TrainingShellPlayMode.txt) verifies all four visible name/purpose introductions, five-second reading time, entire-tool framing against the header/rack/cue boundaries, matching demonstration controls, actual turning/clip/grip/release state, no player completion from watching, and all subsequent player-operated lessons. It also verifies the review entry and return, overhead M1 assessment, lamp build, results/navigation, sound output, retry gates, account route and identical instructor-transfer evidence.

The final-source standalone four-assembly compiler check passed; this complements Unity compilation and is not a substitute for the actual Main walkthrough. GDD structure passed 25 mission cards and 480 rubric items. Git whitespace checks passed.

Visual review inspected the actual Main [screwdriver introduction](MainToolIntroduction0.png), [meter introduction](MainToolIntroduction1.png), [pliers introduction](MainToolIntroduction2.png) and [stripping demonstration/control cue](MainToolDemonstration3.png). The first visual run exposed a cropped screwdriver handle and was explicitly stopped. Introductions now present the whole tool flat before using the existing working-end view; the final walkthrough checks all eight bounds corners of each introduced tool. Leaving an introduction or demonstration restarts that part when reopened, and focus loss cannot skip demonstration cues or motion.

Main remained the actual saved authored scene throughout; no room rebuild or detached test scene was used. Final Editor inspection at `2026-10-05T16:59:47.7900050Z` confirmed Main alone loaded, saved (`dirty=False`) and out of Play Mode. Android/Cardboard/Bluetooth hardware validation remains outstanding, and M3 onward is unfinished.
