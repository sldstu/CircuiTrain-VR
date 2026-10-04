# Main workshop restoration — 2026-09-23

Gameplay and gameplay walkthroughs now use `Assets/_CircuiTrain/Scenes/Main.unity`. Main contains Ohmar's workshop, the supplied repair workbench, parts-bin shelf and practice board, the four original imported tool instances, Manong Ohmar and the focus camera. The original module scene was used as an asset source and was not replaced. Current Main edits were saved with disk backups under `Temp/TrainingBackups`.

## Account flow

The original authored registration and login forms remain. Registration validates first/last name, username, email, password and confirmation, creates a linked learner record automatically, then returns to login. Username/email plus password selects that account's progress. Generated learner codes identify created users; they are not login credentials. Credentials are salted hashes and account/contact fields are excluded from progress transfer.

## Visible corrections

- Assigned URP materials to the previously unassigned greybox room surfaces.
- Oriented and grounded the supplied workbench, mounted the practice board, and placed the four original tools face-up on the tabletop.
- Reused Ohmar and the existing camera focus system. Tool inspection follows placed/quarantined objects. Demonstration motion lifts in world space so rotated tools stay above the bench.
- Replaced the detached mission view with the actual room, short dialogue and contextual controls. Dialogue height follows its content. Buttons have visible labels, controller selection and bounded layouts.
- Kept incorrect-choice/action feedback visible and preserved/logged result explanations. Saved Mission 1 tray positions replay immutable result events.
- Main's History/Instructor screen does not construct the retired tool or safety viewports. Main walkthrough and EditMode validation do not automatically build separate gameplay scenes.

## Verification

Unity 6000.4.11f1 EditMode: **153 passed, 0 failed**, ending `2026-09-23 13:43:50Z`; [XML](TrainingTests.xml). These include the account identity/credential, transaction rollback, separate-progress, migration and export checks, alongside the existing mission/assessment/persistence tests.

Actual Main Play Mode: **passed** at `2026-09-23T13:49:33.9515252Z`; [walkthrough report](TrainingShellPlayMode.txt). The run verified:

- Six registration fields, missing/mismatched input rejection, return to login, wrong-password rejection and email/password login.
- Original dashboard → mission map → briefing → Main workshop.
- Controller selection/navigation/submit into the tutorial; camera movement to all four tools; rendered tools remaining above the tabletop; mouse clicks on their actual colliders; wrong-choice feedback.
- All guided workstation/safety rehearsal steps without a scored attempt, then a saved 100-point first-mission result, pause/resume, result disclosure and return through History.
- No retired testing viewports after opening History.
- Second-mission practice and 100-point assessment, cancelled use without a safety failure, and a confirmed unsafe use ending with a saved G2 failure.
- Exact repeated instructor transfer of the three frozen assessed results.

The walkthrough checks visible button labels, text fit and screen bounds. Earlier runs exposed missing labels, magenta room surfaces, incorrect bench/tool orientation, submerged demo motion and a layout transition after History; those issues were corrected and the Main walkthrough rerun.

Visually inspected: [overview](MainRoomOverview.png), [Ohmar](MainOhmarTeaching.png), [screwdriver](MainToolFocus.png), [meter](MainToolFocus1.png), [pliers](MainToolFocus2.png), [cutter](MainToolFocus3.png), [saved result](MainRoomResult.png), [registration](MainRestoredRegistration.png), [login](MainRestoredLogin.png).

## Remaining boundary

This is a restored desktop mission presentation, not a completed first location. Some imported tools still differ from the exact GDD tool roles; the meter's printed texture is not a live reading. Mission 2 still needs visible damaged-condition variants, a distinct test-lead representation, quarantine/replacement and PPE visuals. Hands, detailed use animation/audio, physical Bluetooth controller and Android/Cardboard acceptance remain unfinished. HUB-TOOLS-03, both hub bosses and the Symbols missions remain unimplemented catalog entries. Continue their development in the actual Main location.
