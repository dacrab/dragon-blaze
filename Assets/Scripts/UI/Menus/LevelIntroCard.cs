using System.Threading;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace UI.Menus
{
    /// <summary>
    /// Brief cinematic title card shown when a level scene starts: title, ornament divider and subtitle
    /// fade in, hold, then fade out. Built at runtime so scenes only need this component wired with text/fonts.
    /// </summary>
    public sealed class LevelIntroCard : MonoBehaviour
    {
        [SerializeField] string title = "Level";
        [SerializeField] string subtitle = "";
        [SerializeField] TMP_FontAsset? titleFont;
        [SerializeField] TMP_FontAsset? subtitleFont;
        [SerializeField] Sprite? ornament;
        [SerializeField] Color titleColor = new(0.98f, 0.92f, 0.76f, 1f);
        [SerializeField] Color subtitleColor = new(0.82f, 0.78f, 0.66f, 1f);
        [SerializeField] float fadeIn = 0.55f;
        [SerializeField] float hold = 1.35f;
        [SerializeField] float fadeOut = 0.6f;

        CanvasGroup? group;
        CancellationTokenSource? cts;

        void Awake()
        {
            group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
            BuildContent();
            cts = new CancellationTokenSource();
        }

        void OnEnable()
        {
            if (cts == null) return;
            _ = PlayAsync(cts.Token);
        }

        void OnDisable()
        {
            cts?.Cancel();
            cts?.Dispose();
            cts = null;
        }

        void BuildContent()
        {
            var contentGo = new GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(transform, false);
            contentGo.layer = gameObject.layer;
            var content = (RectTransform)contentGo.transform;
            content.anchorMin = content.anchorMax = new Vector2(0.5f, 0.5f);
            content.pivot = new Vector2(0.5f, 0.5f);
            content.sizeDelta = new Vector2(1100f, 240f);
            content.anchoredPosition = Vector2.zero;

            var titleGo = new GameObject("Title", typeof(RectTransform));
            titleGo.transform.SetParent(content, false);
            titleGo.layer = gameObject.layer;
            var titleRt = (RectTransform)titleGo.transform;
            titleRt.anchorMin = titleRt.anchorMax = new Vector2(0.5f, 0.5f);
            titleRt.sizeDelta = new Vector2(1100f, 100f);
            titleRt.anchoredPosition = new Vector2(0f, 44f);
            var titleText = titleGo.AddComponent<TextMeshProUGUI>();
            if (titleFont != null) titleText.font = titleFont;
            titleText.text = title;
            titleText.fontSize = 68f;
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.characterSpacing = 8f;
            titleText.color = titleColor;
            titleText.raycastTarget = false;
            var shadow = titleGo.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.6f);
            shadow.effectDistance = new Vector2(2f, -2f);

            if (ornament != null)
            {
                var divGo = new GameObject("Divider", typeof(RectTransform));
                divGo.transform.SetParent(content, false);
                divGo.layer = gameObject.layer;
                var divRt = (RectTransform)divGo.transform;
                divRt.anchorMin = divRt.anchorMax = new Vector2(0.5f, 0.5f);
                divRt.sizeDelta = new Vector2(280f, 22f);
                divRt.anchoredPosition = new Vector2(0f, -10f);
                var divImage = divGo.AddComponent<Image>();
                divImage.sprite = ornament;
                divImage.preserveAspect = true;
                divImage.color = new Color(titleColor.r, titleColor.g, titleColor.b, 0.85f);
                divImage.raycastTarget = false;
            }

            var subGo = new GameObject("Subtitle", typeof(RectTransform));
            subGo.transform.SetParent(content, false);
            subGo.layer = gameObject.layer;
            var subRt = (RectTransform)subGo.transform;
            subRt.anchorMin = subRt.anchorMax = new Vector2(0.5f, 0.5f);
            subRt.sizeDelta = new Vector2(1100f, 50f);
            subRt.anchoredPosition = new Vector2(0f, -58f);
            var subText = subGo.AddComponent<TextMeshProUGUI>();
            if (subtitleFont != null) subText.font = subtitleFont;
            subText.text = subtitle;
            subText.fontSize = 26f;
            subText.alignment = TextAlignmentOptions.Center;
            subText.characterSpacing = 14f;
            subText.color = subtitleColor;
            subText.raycastTarget = false;
            var subShadow = subGo.AddComponent<Shadow>();
            subShadow.effectColor = new Color(0f, 0f, 0f, 0.55f);
            subShadow.effectDistance = new Vector2(1.5f, -1.5f);
        }

        async Awaitable PlayAsync(CancellationToken ct)
        {
            if (group == null) return;
            try
            {
                await FadeAsync(0f, 1f, fadeIn, ct);
                await Awaitable.WaitForSecondsAsync(hold, ct);
                await FadeAsync(1f, 0f, fadeOut, ct);
            }
            catch (System.OperationCanceledException)
            {
                return;
            }
            if (this != null && gameObject != null) gameObject.SetActive(false);
        }

        async Awaitable FadeAsync(float from, float to, float duration, CancellationToken ct)
        {
            if (duration <= 0f) { if (group != null) group.alpha = to; return; }
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                if (group != null) group.alpha = Mathf.SmoothStep(from, to, Mathf.Clamp01(elapsed / duration));
                await Awaitable.NextFrameAsync(ct);
            }
            if (group != null) group.alpha = to;
        }
    }
}
