# Main manual tool controls — October 4, 2026

The owner’s latest tool-control ideas supersede the October 3 assisted Use flow. These controls are implemented in the actual saved Main workshop, using the supplied screwdriver/meter and documented articulated pliers/stripper derivatives. Identification remains the fixed overhead row with highlight and Confirm.

| Action | Desktop | Bluetooth-style controller fallback |
|---|---|---|
| Select or lock/attach | Left click / Enter | A |
| Move selected tool/clip | Pointer / WASD | Left stick |
| Turn locked screwdriver | Left → Up → Right → Down, repeat | Rotate left stick clockwise |
| Hold pliers/stripper grip | Hold right mouse | Hold RT |
| Focus meter’s four controls | Arrow keys or pointer | D-pad |
| Cancel selected tool | Esc | B |
| Pause assessment | Pause control; Esc when no tool selected | Start |

The screwdriver locks into a screw before ordered clockwise input can tighten it. Its selection remains between the two tutorial screws. Pliers require held grip, player movement to the terminal, a separate lock and release. The stripper requires held grip, longitudinal pull, confirmation and release. Early release does not complete work. The meter shows the supplied body large on the left, thicker working cables, independent black/red clips and Meter/Black/Red/Exit focus controls. Both clips must be attached before explicit meter activation; Exit removes them and restores the parked permanent leads.

One short cue accompanies each operation. Demonstration and lesson advancement remain automatic. The default result is brief, with the numeric score and full evidence available in optional Details.

New teaching records use `hub-tools-hands-on.3`; controlled lamp records use rubric `gdd-0.8.5`. Older manual and assisted records preserve their original evidence and scoring. A recorded mode switch cancels an unfinished older grip/playback before new manual work begins. The Competent gate and trainer completion requirement remain intact.

## Verification

Integrated runtime, Core, NUnit and Editor sources compile against Unity 6000.4.11f1. Final Unity EditMode validation passed **228/228**, ending `2026-10-04 14:14:10Z`, including the resumed-interaction cases. The actual Main walkthrough passed **1,000 checks** at `2026-10-04T14:34:57.1187178Z`; see the [EditMode results](TrainingTests.xml) and [Main walkthrough report](TrainingShellPlayMode.txt). Final operation and lamp captures were inspected. After cleanup, the Editor inspection at `2026-10-04T14:37:02.7497325Z` confirmed Main was the single loaded scene, saved and out of Play Mode.

The Main walkthrough uses the normal registration/login/orientation/tutorial/M1/lamp route, with queued mouse, keyboard and gamepad input through the real InputActions. A temporary cloned InputSettings object routes synthetic devices to Game view regardless of Editor pointer routing; the production settings asset remains unchanged and the original object is restored during cleanup. Main's own MonoBehaviour focus/pause cancellation remains enabled and is exercised explicitly. The input driver updates each frame to prevent stale steering samples overshooting during slower retry practice. It checks clockwise versus reverse/held inputs, retained driver selection, independent clips and activation, Exit cleanup, early release, separate lock/release, pause/focus cancellation, actual workpiece geometry, scoring, refresher, abandonment and exact instructor transfer.

The first meter check exposed an imported-axis error; the supplied model’s upright local Y/+Z axes now face the camera correctly. The controller stripper helper was corrected to pull beyond completion rather than settle inside the stick dead zone. An earlier real focus interruption cancelled the driver as designed. The final run needed no recovery or unexpected focus-loss handling. Earlier failed/interrupted runs are not pass evidence.

Physical Android phone/VR and Bluetooth-controller acceptance, final hands and technical/curriculum acceptance remain outstanding. Desktop simulated controller input is not a hardware or physical-dexterity claim.
