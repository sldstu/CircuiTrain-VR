# Main close work views and tool rail — October 4, 2026

The owner's latest refinement requires the current operation to be readable: a close work view and, where needed, one tighter angle that shows the screw turning, jaws gripping, sleeve moving and copper appearing. During tutorial/lamp use, only the selected full-size tool remains visible beside the workpiece. A compact side rail uses the supplied tool previews, short names and the workshop's gold selection style. M1 identification retains the fixed four-tool overhead row and separate Confirm.

Tool selection does not reuse the menu or off-workpiece pointer position as an operation aim. A selected tool begins at a visible work position; subsequent pointing inside the work area moves it. Both the aim position and the model's working tip are checked in the selected-tool view, so a visible cursor alone cannot hide an off-screen tool tip.

The supplied wall circuit is decorative on brown wood. It no longer receives tutorial focus or serves as the disconnected-board inspection target. That check belongs to a visibly disconnected tabletop trainer.

The red tag is removed from current play. The sealed unverified practice item gets one clear cue: leave it out of use because its state is unknown, then report to Ohmar. Confirm records this deliberate decision; no tag, dragging or tool contact is needed.

## Evidence and historical compatibility

New M1 records use content `hub-tools-01.3`, rubric `gdd-0.8.6`, fixture `disconnected-tool-tray-3`, feedback `coaching-3` and the appended `SetAsideUnknownState` action. They preserve the same twenty rubric IDs, category maxima, 100-point total, threshold and safety predicates. Attempted unverified use still retains the authored accuracy/safety consequences; a broken live simulation is still invalidated. Lamp completion gates and manual tool-use evidence are unchanged.

Historical `hub-tools-01.2` records retain `MarkUnknownState`, the exact `gdd-0.8.2` descriptions, fixture and feedback. Quiz-based `.1` records are also unchanged. New and old action meanings cannot be substituted across content versions. Partial `.2` rehearsal/refresher records continue with their original evidence, and existing one-retry grants survive until a valid retry consumes them. Import rejects mixed-version or fabricated completion.

## Verification

Unity EditMode passed **235/235** tests, starting `2026-10-04 15:43:01Z` and ending `2026-10-04 15:46:31Z`; see [EditMode results](TrainingTests.xml). This includes current set-aside action rejection rules, historical assessment/preparation compatibility, retained retry permission and mixed-version completion rejection. The GDD structural check passed 25 mission cards and 480 declared rubric items; it is not electrical or runtime validation.

The final-source actual Main walkthrough passed **1,356 checks with zero failures** at `2026-10-04T16:07:37.1414238Z`; see the [Main walkthrough report](TrainingShellPlayMode.txt). All four standalone assembly compilation checks also passed after the selection-pointer refinement. This replaces the preceding 1,000-check Main result for the current source.

The Main run covers the real tutorial/identification/lamp route, close-view contact and moving-part visibility, selected aim and working-tip visibility, side-rack focus/selection without completion, only one full-size tool during operation, restored identification row, meter panel/clips/cables, cancellation/pause, no red-tag prop, tabletop safety inspection, decorative brown wall backing, explicit set-aside/report, saved results/refresher, partial abandonment and instructor transfer. Core tests additionally cover cross-version action rejection, exact three-version import, old partial preparation replay, retained retry permission and mixed-version completion rejection.

Captures from that run: [room and brown wall backing](MainRoomOverview.png), [selected screwdriver and tool rack](MainControlledSelectedTool0.png), [selected pliers](MainControlledSelectedTool2.png), [selected stripper](MainControlledSelectedTool3.png), [screw macro view](MainOperationScrewTutorial0.png), [gripped wire close view](MainControlledLockedTool2Tutorial.png), [stripping close view](MainControlledLockedTool3Tutorial.png), [meter and attached tutorial clips](MainControlledMeterClipsTutorial.png), [meter and attached lamp clips](MainControlledMeterClipsLamp.png), [tabletop safety context](MainSelectionSafety.png), and [completed lit lamp](MainLampLit.png). Final visual review inspected the selected screwdriver/pliers working ends, screw macro detail, moving sleeve/exposed copper, meter/contacts/cables and the brown wooden wall backing.

The post-run Editor inspection at `2026-10-04T16:09:48.1758653Z` confirmed exactly one loaded scene, Main, with `playing=False` and `dirty=False`; no request files remained pending. Main is saved and out of Play Mode.

Physical Android phone/VR and Bluetooth-controller acceptance, final hands and technical/curriculum review remain separate unfinished acceptance work.
