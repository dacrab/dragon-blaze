using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Core.Input;

namespace UI.HUD
{
    /// <summary>Rebinds the primary keyboard/mouse binding of one gameplay action and persists it.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class RebindButton : MonoBehaviour
    {
        [SerializeField] string actionName = "Jump";
        [SerializeField] TMP_Text label;

        InputAction? action;

        void Awake() => GetComponent<Button>().onClick.AddListener(StartRebind);

        void OnEnable() => Refresh();

        /// <summary>Re-reads the current binding text; used after a global reset.</summary>
        public void RefreshLabel() => Refresh();

        void Refresh()
        {
            if (label == null) label = GetComponentInChildren<TMP_Text>(true);
            action = InputReader.Instance?.FindAction(actionName);
            if (label == null) return;
            if (action == null)
            {
                label.text = actionName.ToUpperInvariant();
                return;
            }
            int index = PrimaryBindingIndex(action);
            label.text = index >= 0
                ? $"{actionName.ToUpperInvariant()}: {BindingLabel(action, index)}"
                : actionName.ToUpperInvariant();
        }

        static string BindingLabel(InputAction action, int index)
        {
            string display = action.GetBindingDisplayString(index);
            // Unity's default keyboard display names for Space and Escape are a blank and a control char.
            bool usable = !string.IsNullOrWhiteSpace(display);
            for (int i = 0; usable && i < display.Length; i++)
                if (char.IsControl(display[i])) usable = false;
            if (usable) return display;

            string path = action.bindings[index].effectivePath;
            int slash = path.LastIndexOf('/');
            string key = slash >= 0 ? path[(slash + 1)..] : path;
            if (key.Equals("space", StringComparison.OrdinalIgnoreCase)) return "Space";
            if (key.Equals("escape", StringComparison.OrdinalIgnoreCase)) return "Esc";
            if (key.Equals("leftShift", StringComparison.OrdinalIgnoreCase)) return "Left Shift";
            if (key.Equals("rightShift", StringComparison.OrdinalIgnoreCase)) return "Right Shift";
            return key.Length > 0 ? char.ToUpperInvariant(key[0]) + key[1..] : "?";
        }

        static int PrimaryBindingIndex(InputAction action)
        {
            for (int i = 0; i < action.bindings.Count; i++)
            {
                var binding = action.bindings[i];
                // Composite parts (one axis of WASD, etc.) are not standalone rebind targets:
                // rebinding a single part would silently break the composite.
                if (binding.isComposite || binding.isPartOfComposite) continue;
                string path = binding.path;
                if (path.StartsWith("<Keyboard>") || path.StartsWith("<Mouse>") || path.StartsWith("<Pointer>"))
                    return i;
            }
            return -1;
        }

        void StartRebind()
        {
            if (action == null) Refresh();
            if (action == null) return;
            int index = PrimaryBindingIndex(action);
            if (index < 0) return;

            // Interactive rebinding throws while the action is enabled. In-game pause leaves the
            // Gameplay map active so Esc can still resume, so temporarily suspend the map here.
            var map = action.actionMap;
            bool mapWasEnabled = map != null && map.enabled;
            map?.Disable();

            var eventSystem = EventSystem.current;
            if (eventSystem != null) eventSystem.enabled = false;
            if (label != null) label.text = $"{actionName.ToUpperInvariant()}: ...";

            bool finished = false;
            void Finish(InputActionRebindingExtensions.RebindingOperation operation)
            {
                if (finished) return;
                finished = true;
                operation.Dispose();
                if (mapWasEnabled && map != null) map.Enable();
                if (eventSystem != null) eventSystem.enabled = true;
                InputReader.Instance?.SaveBindingOverrides();
                Refresh();
            }

            action.PerformInteractiveRebinding(index)
                .WithControlsExcluding("<Gamepad>")
                .WithControlsExcluding("<Pointer>/position")
                .WithControlsExcluding("<Pointer>/delta")
                .WithControlsExcluding("<Pointer>/scroll")
                .WithCancelingThrough("<Keyboard>/escape")
                .OnComplete(Finish)
                .OnCancel(Finish)
                .Start();
        }
    }
}
