using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CircuiTrain.Tutorial
{
    /// <summary>One slot on the belt: a tool, what to call it, and the model held in view.</summary>
    [Serializable]
    public class BeltSlot
    {
        public ToolKind Tool;
        public string Label;
        public Transform ViewModel;
    }

    /// <summary>
    /// The tools the learner carries. Number keys 1-5 select a slot, the mouse wheel cycles, and
    /// pressing the key of the tool already in hand puts it away again — which is how the learner
    /// gets back to bare hands for handling conductors.
    /// </summary>
    [DisallowMultipleComponent]
    public class ToolBelt : MonoBehaviour
    {
        [SerializeField] private TutorialMission mission;
        [SerializeField] private TutorialHud hud;
        [SerializeField] private BeltSlot[] slots = Array.Empty<BeltSlot>();

        /// <summary>Index of the selected slot, or -1 for bare hands.</summary>
        public int SelectedIndex { get; private set; } = -1;

        /// <summary>Every slot on the belt, in key order.</summary>
        public IReadOnlyList<BeltSlot> Slots => slots;

        /// <summary>What the learner is holding right now, in words.</summary>
        public string SelectedLabel =>
            SelectedIndex >= 0 && SelectedIndex < slots.Length ? slots[SelectedIndex].Label : "bare hands";

        private void Start()
        {
            Select(-1);
        }

        private void Update()
        {
            // While a card is up the keyboard belongs to it, so a learner being coached cannot
            // half-hear the advice and swap tools at the same time.
            if (hud != null && hud.HasOpenCard)
            {
                return;
            }

            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.digit1Key.wasPressedThisFrame) Toggle(0);
                else if (keyboard.digit2Key.wasPressedThisFrame) Toggle(1);
                else if (keyboard.digit3Key.wasPressedThisFrame) Toggle(2);
                else if (keyboard.digit4Key.wasPressedThisFrame) Toggle(3);
                else if (keyboard.digit5Key.wasPressedThisFrame) Toggle(4);
                else if (keyboard.digit0Key.wasPressedThisFrame) Select(-1);
            }

            var mouse = Mouse.current;
            if (mouse == null)
            {
                return;
            }

            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) < 0.01f)
            {
                return;
            }

            // Cycle through bare hands plus every slot, so the wheel alone can reach everything.
            int count = slots.Length + 1;
            int current = SelectedIndex + 1;
            current = ((current + (scroll > 0f ? 1 : -1)) % count + count) % count;
            Select(current - 1);
        }

        /// <summary>Selects a slot, or puts the tool away if it is already in hand.</summary>
        public void Toggle(int index)
        {
            Select(SelectedIndex == index ? -1 : index);
        }

        /// <summary>Selects a slot by index, or -1 for bare hands.</summary>
        public void Select(int index)
        {
            int previous = SelectedIndex;
            SelectedIndex = index >= 0 && index < slots.Length ? index : -1;

            if (SelectedIndex != previous && AudioDirector.Instance != null)
            {
                var director = AudioDirector.Instance;
                if (SelectedIndex < 0)
                {
                    director.PlaySfx("sfx_tool_holster");
                }
                else
                {
                    // A short rummage as the belt cycles, then the tool settling into the hand.
                    director.PlaySfx("sfx_tool_select_" + UnityEngine.Random.Range(1, 4), 0.8f, UnityEngine.Random.Range(0.95f, 1.05f));
                    director.PlaySfx("sfx_tool_equip");
                }
            }


            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].ViewModel != null)
                {
                    slots[i].ViewModel.gameObject.SetActive(i == SelectedIndex);
                }
            }

            if (mission != null)
            {
                mission.SelectTool(SelectedIndex >= 0 ? slots[SelectedIndex].Tool : ToolKind.Hands);
            }
        }

        /// <summary>Selects whichever slot holds the given tool. Used by the rehearsal script.</summary>
        public bool SelectTool(ToolKind tool)
        {
            if (tool == ToolKind.Hands)
            {
                Select(-1);
                return true;
            }

            for (int i = 0; i < slots.Length; i++)
            {
                if (slots[i].Tool == tool)
                {
                    Select(i);
                    return true;
                }
            }

            return false;
        }

        /// <summary>Builder-facing setup. Not used at runtime.</summary>
        public void Configure(TutorialMission tutorialMission, TutorialHud tutorialHud, BeltSlot[] beltSlots)
        {
            mission = tutorialMission;
            hud = tutorialHud;
            slots = beltSlots;
        }
    }
}
