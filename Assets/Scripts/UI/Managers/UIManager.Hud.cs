using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Core.Events;
using Core.Managers;
using Core.Services;
using PrimeTween;

namespace UI.Managers
{
    public sealed partial class UIManager
    {
        Transform? indicatorPanelHost;
        readonly Dictionary<string, GameObject> indicators = new();

        void DismissPause()
        {
            if (pauseScreen != null && pauseScreen.activeInHierarchy) pauseScreen.SetActive(false);
        }

        void HideGameOver()
        {
            if (gameOverScreen != null) gameOverScreen.SetActive(false);
        }

        void UpdateCoinDisplay(ScoreChangedEvent e) => SetCoins(e.Score);

        /// <summary>Pulls the current total so a save loaded before this HUD subscribed still shows up.</summary>
        void RefreshCoinDisplay()
        {
            if (ServiceLocator.Get<IGameManager>() is { } gameManager) SetCoins(gameManager.TotalCoins);
        }

        void SetCoins(int coins)
        {
            if (coinText != null) coinText.SetText("{0}", coins);
        }

        public void ShowLoadingScreen(bool show) => loadingScreen?.SetActive(show);

        public void UpdateLoadingImage(float progress)
        {
            if (loadingImage != null) loadingImage.fillAmount = progress;
        }

        void ActivateIndicator(PowerUpActivatedEvent e)
        {
            if (indicatorPrefab == null) return;
            var panel = ResolveIndicatorPanel();
            if (panel == null) return;
            if (indicators.TryGetValue(e.Name, out var existing))
            {
                indicators.Remove(e.Name);
                if (existing != null) Destroy(existing);
            }

            var indicator = Instantiate(indicatorPrefab, panel);
            // Icon has its own Image; the prefab root may also carry a transparent background image.
            var icon = indicator.transform.Find("Icon")?.GetComponent<Image>();
            if (icon == null) icon = indicator.GetComponentInChildren<Image>(true);
            if (icon != null) icon.sprite = e.Icon;
            if (indicator.GetComponentInChildren<TMP_Text>(true) is { } txt) txt.text = e.Name;
            var group = indicator.GetComponent<CanvasGroup>();
            if (group == null) group = indicator.AddComponent<CanvasGroup>();
            indicators[e.Name] = indicator;

            group.alpha = 1f;
            indicator.transform.localScale = Vector3.one * 0.85f;
            Tween.Scale(indicator.transform, 1f, 0.18f, Ease.OutBack, useUnscaledTime: true);
            _ = FadeOutAsync(e.Name, indicator, e.Duration);
        }

        /// <summary>
        /// Indicators need a persistent container: a serialized panel usually belongs to a per-scene canvas that
        /// is destroyed on load, while this manager persists. Build one under this object's canvas if needed.
        /// </summary>
        Transform? ResolveIndicatorPanel()
        {
            if (indicatorPanel != null) return indicatorPanel;
            if (indicatorPanelHost == null)
            {
                var go = new GameObject("PowerUpIndicators", typeof(RectTransform));
                go.layer = gameObject.layer;
                // Parent to the manager's canvas so UI-space anchoring works; fall back to this transform.
                var canvas = GetComponentInParent<Canvas>();
                go.transform.SetParent(canvas != null ? canvas.transform : transform, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
                rt.pivot = new Vector2(0, 1);
                rt.anchoredPosition = new Vector2(40, -104);
                rt.sizeDelta = new Vector2(620, 120);
                var layout = go.AddComponent<HorizontalLayoutGroup>();
                layout.spacing = 16;
                layout.childAlignment = TextAnchor.UpperLeft;
                layout.childControlWidth = false;
                layout.childControlHeight = false;
                layout.childForceExpandWidth = false;
                layout.childForceExpandHeight = false;
                indicatorPanelHost = rt;
            }
            return indicatorPanelHost;
        }

        async Awaitable FadeOutAsync(string name, GameObject indicator, float duration)
        {
            var group = indicator.GetComponent<CanvasGroup>();
            // Unscaled so indicators clear while paused/game over instead of lingering forever.
            if (duration > 0f)
            {
                if (group != null) _ = Tween.Alpha(group, 0f, duration, Ease.Linear, useUnscaledTime: true);
                await Tween.Delay(duration, useUnscaledTime: true);
            }

            // A re-activation already replaced this entry; leave the fresh indicator alone.
            if (indicator == null) return;
            if (indicators.TryGetValue(name, out var current) && current == indicator) indicators.Remove(name);
            Destroy(indicator);
        }
    }
}
