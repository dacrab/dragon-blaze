using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Core.Input;

namespace UI.Menus
{
    /// <summary>
    /// One-time controls reminder at the start of the first level. Uses keyboard or gamepad wording
    /// depending on the last input device and only persists as "seen" once the player actually moves.
    /// </summary>
    public sealed class ControlsHint : MonoBehaviour
    {
        public const string SeenKey = "hint.controls";
        const float FadeInSeconds = 0.4f;
        const float VisibleSeconds = 7f;
        const float FadeOutSeconds = 0.6f;

        const string KeyboardText = "MOVE  A / D    -    JUMP  SPACE    -    DASH  SHIFT    -    ATTACK  J / CLICK    -    INTERACT  E";
        const string GamepadText = "MOVE  LEFT STICK / D-PAD    -    JUMP  A    -    DASH  X    -    ATTACK  Y    -    INTERACT  B";

        TMP_Text? label;
        CanvasGroup? group;
        InputReader? reader;
        float elapsed;
        bool sawInput, fadedOut, markedSeen;

        public static void ShowIfFirstTime(Transform canvasRoot)
        {
            if (PlayerPrefs.GetInt(SeenKey, 0) == 1) return;
            if (canvasRoot == null) return;
            // UIManager.Start can call the scene setup twice; never stack two hints.
            if (canvasRoot.GetComponentInChildren<ControlsHint>(true) != null) return;

            var go = new GameObject("ControlsHint", typeof(RectTransform), typeof(CanvasGroup));
            go.layer = canvasRoot.gameObject.layer;
            go.transform.SetParent(canvasRoot, false);
            go.AddComponent<ControlsHint>();
        }

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            var rt = (RectTransform)transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 64f);
            rt.sizeDelta = new Vector2(1040f, 60f);

            var background = gameObject.AddComponent<Image>();
            background.color = new Color(0f, 0f, 0f, 0.6f);
            background.raycastTarget = false;

            var labelGo = new GameObject("Label", typeof(RectTransform));
            labelGo.layer = gameObject.layer;
            labelGo.transform.SetParent(transform, false);
            var labelRt = (RectTransform)labelGo.transform;
            labelRt.anchorMin = Vector2.zero;
            labelRt.anchorMax = Vector2.one;
            labelRt.offsetMin = new Vector2(16f, 4f);
            labelRt.offsetMax = new Vector2(-16f, -4f);
            label = labelGo.AddComponent<TextMeshProUGUI>();
            var font = GetComponentInParent<Canvas>()?.GetComponentInChildren<TMP_Text>(true)?.font;
            if (font == null) font = TMP_Settings.defaultFontAsset;
            if (font != null) label.font = font;
            label.fontSize = 24f;
            label.enableAutoSizing = true;
            label.fontSizeMin = 12f;
            label.fontSizeMax = 26f;
            label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(0.97f, 0.92f, 0.78f, 1f);
            label.raycastTarget = false;
            RefreshText();
        }

        void OnEnable()
        {
            reader = InputReader.Instance;
            if (reader != null)
            {
                reader.MoveEvent += OnMove;
                reader.JumpEvent += OnAction;
                reader.DashEvent += OnAction;
                reader.AttackEvent += OnAction;
                reader.InteractEvent += OnAction;
            }
            InputReader.DeviceChanged += OnDeviceChanged;
        }

        void OnDisable()
        {
            if (reader != null)
            {
                reader.MoveEvent -= OnMove;
                reader.JumpEvent -= OnAction;
                reader.DashEvent -= OnAction;
                reader.AttackEvent -= OnAction;
                reader.InteractEvent -= OnAction;
            }
            InputReader.DeviceChanged -= OnDeviceChanged;
        }

        void OnDestroy()
        {
            // Leaving the level after actually playing still counts as seen; brief automated
            // scene loads (which never reach this point with elapsed > 3s) stay untouched.
            if (!markedSeen && sawInput && elapsed > 3f && PlayerPrefs.GetInt(SeenKey, 0) == 0)
            {
                PlayerPrefs.SetInt(SeenKey, 1);
                PlayerPrefs.Save();
            }
        }

        void OnMove(float value)
        {
            if (Mathf.Abs(value) > 0.1f) sawInput = true;
        }

        void OnAction() => sawInput = true;

        void OnDeviceChanged(bool _) => RefreshText();

        void RefreshText()
        {
            if (label != null) label.text = InputReader.UsingGamepad ? GamepadText : KeyboardText;
        }

        void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            if (group != null)
            {
                float alpha = Mathf.Clamp01(elapsed / FadeInSeconds);
                if (elapsed > VisibleSeconds)
                    alpha *= Mathf.Clamp01(1f - (elapsed - VisibleSeconds) / FadeOutSeconds);
                group.alpha = alpha;
            }

            if (elapsed > VisibleSeconds + FadeOutSeconds && !fadedOut)
            {
                fadedOut = true;
                if (sawInput && !markedSeen)
                {
                    markedSeen = true;
                    PlayerPrefs.SetInt(SeenKey, 1);
                    PlayerPrefs.Save();
                }
                Destroy(gameObject);
            }
        }
    }
}
