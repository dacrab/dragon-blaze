using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Core.Settings;

namespace UI.HUD
{
    /// <summary>Cycles one display preference and refreshes its TMP label.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class DisplayOptionButton : MonoBehaviour
    {
        public enum Option
        {
            Fullscreen,
            VSync,
            Resolution,
            ScreenShake,
            HitStop,
            PostFx,
        }

        [SerializeField] Option option;
        [SerializeField] TMP_Text label;

        void Awake() => GetComponent<Button>().onClick.AddListener(OnClick);

        void OnEnable() => Refresh();

        void OnClick()
        {
            switch (option)
            {
                case Option.Fullscreen:
                    DisplaySettings.ToggleFullscreen();
                    break;
                case Option.VSync:
                    DisplaySettings.ToggleVSync();
                    break;
                case Option.Resolution:
                    DisplaySettings.CycleResolution();
                    break;
                case Option.ScreenShake:
                    AccessibilitySettings.ToggleScreenShake();
                    break;
                case Option.HitStop:
                    AccessibilitySettings.ToggleHitStop();
                    break;
                case Option.PostFx:
                    AccessibilitySettings.TogglePostFx();
                    break;
            }
            Refresh();
        }

        void Refresh()
        {
            if (label == null) label = GetComponentInChildren<TMP_Text>(true);
            if (label == null) return;
            label.text = option switch
            {
                Option.Fullscreen => DisplaySettings.FullscreenLabel,
                Option.VSync => DisplaySettings.VSyncLabel,
                Option.Resolution => DisplaySettings.ResolutionLabel,
                Option.ScreenShake => AccessibilitySettings.ScreenShakeLabel,
                Option.HitStop => AccessibilitySettings.HitStopLabel,
                Option.PostFx => AccessibilitySettings.PostFxLabel,
                _ => string.Empty,
            };
        }
    }
}
