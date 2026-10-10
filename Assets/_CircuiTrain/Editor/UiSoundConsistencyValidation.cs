using System;
using System.Collections;
using System.Linq;
using CircuiTrain.Training;
using CircuiTrain.UI.Audio;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace CircuiTrain.EditorTools
{
    public static partial class WorkshopPlayModeValidation
    {
        // Uses the actual Main director and a real, visible workshop button. No mission action
        // is triggered; the disabled click goes through Unity's normal pointer event handler.
        static IEnumerator CheckUiSoundConsistency(MainWorkshopExperience room)
        {
            var director = UiSoundDirector.Instance;
            var kit = UnityEditor.AssetDatabase.LoadAssetAtPath<UiSoundKit>(UiSoundKitBuilder.KitPath);
            var events = EventSystem.current;
            Check(director != null && kit != null && events != null, "Main has its permanent UI sound palette and event system");
            var button = room.GetComponentsInChildren<Button>().FirstOrDefault(b =>
                b.isActiveAndEnabled && b.IsInteractable() && b.GetComponent<UiButtonSfx>() != null);
            Check(button != null, "UI audio validation uses an existing visible Main button");
            var sfx = button.GetComponent<UiButtonSfx>();
            var selected = events.currentSelectedGameObject;
            bool wasMuted = director.Muted;
            bool wasInteractable = button.interactable;
            var pointer = new PointerEventData(events) { button = PointerEventData.InputButton.Left };
            var focus = new BaseEventData(events);
            try
            {
                if (mouse != null) InputSystem.QueueStateEvent(mouse, new MouseState { position = new Vector2(-100, -100) });
                events.SetSelectedGameObject(null);
                director.Muted = false;
                sfx.OnPointerExit(pointer); sfx.OnDeselect(focus);
                var settle = UiAudioSettle(); while (settle.MoveNext()) yield return null;
                foreach (UiSoundKit.Cue cue in Enum.GetValues(typeof(UiSoundKit.Cue)))
                {
                    var clip = kit.Pick(cue);
                    Check(clip != null && kit.BankFor(cue).Length == 1, "One permanent clip is assigned to UI " + cue);
                    for (int i = 0; i < 12; i++) Check(kit.Pick(cue) == clip, "UI " + cue + " never picks a random variant");
                    int before = director.PlaybackCount;
                    Check(director.TryPlay(cue), "Main plays UI " + cue);
                    Check(director.LastClip == clip && director.LastPitch == 1f, "Main UI " + cue + " uses its fixed clip and pitch");
                    settle = UiAudioSettle(); while (settle.MoveNext()) yield return null;
                    Check(director.TryPlay(cue) && director.PlaybackCount == before + 2 &&
                        director.LastClip == clip && director.LastPitch == 1f, "Repeated UI " + cue + " sounds identical");
                    settle = UiAudioSettle(); while (settle.MoveNext()) yield return null;
                }

                int hoverBefore = director.PlaybackCount;
                sfx.OnPointerEnter(pointer);
                Check(director.PlaybackCount == hoverBefore + 1 && director.LastCue == UiSoundKit.Cue.Hover,
                    "Entering a Main button plays one hover cue");
                settle = UiAudioSettle(); while (settle.MoveNext()) yield return null;
                sfx.OnSelect(focus);
                Check(director.PlaybackCount == hoverBefore + 1, "Pointer hover and controller focus do not double the same button sound");
                sfx.OnPointerExit(pointer); sfx.OnDeselect(focus);
                sfx.OnSelect(focus);
                Check(director.PlaybackCount == hoverBefore + 2, "A new controller selection plays one navigation cue");
                settle = UiAudioSettle(); while (settle.MoveNext()) yield return null;

                sfx.OnPointerExit(pointer); sfx.OnDeselect(focus);
                button.interactable = false;
                int disabledBefore = director.PlaybackCount;
                sfx.OnPointerEnter(pointer); sfx.OnSelect(focus);
                ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
                Check(director.PlaybackCount == disabledBefore, "A disabled Main button has no hover, focus, or click sound");
                button.interactable = wasInteractable;
                sfx.OnPointerExit(pointer); sfx.OnDeselect(focus);

                var workshop = WorkshopSoundPlayer.Instance;
                foreach (var pair in new[] {
                    (WorkshopCue.Select, UiSoundKit.Cue.Toggle),
                    (WorkshopCue.Cancel, UiSoundKit.Cue.Press),
                    (WorkshopCue.Error, UiSoundKit.Cue.Error)
                }) {
                    settle = UiAudioSettle(); while (settle.MoveNext()) yield return null;
                    int before = workshop.Count(pair.Item1);
                    WorkshopSoundPlayer.Play(pair.Item1);
                    Check(workshop.Count(pair.Item1) == before + 1 && workshop.LastClip == kit.Pick(pair.Item2) && workshop.LastPitch == 1f,
                        "Workshop " + pair.Item1 + " shares the matching UI clip and fixed pitch");
                }

                int mutedUi = director.PlaybackCount, mutedWorkshop = workshop.PlaybackCount;
                director.Muted = true;
                director.Play(UiSoundKit.Cue.Press); WorkshopSoundPlayer.Play(WorkshopCue.Select);
                Check(director.PlaybackCount == mutedUi && workshop.PlaybackCount == mutedWorkshop,
                    "Existing mute setting silences menu and workshop UI feedback together");
            }
            finally
            {
                director.Muted = wasMuted;
                if (button != null) {
                    button.interactable = wasInteractable;
                    sfx.OnPointerExit(pointer); sfx.OnDeselect(focus);
                }
                events.SetSelectedGameObject(selected);
            }
        }

        static IEnumerator UiAudioSettle()
        {
            for (float until = Time.realtimeSinceStartup + .1f; Time.realtimeSinceStartup < until;) yield return null;
        }
    }
}
