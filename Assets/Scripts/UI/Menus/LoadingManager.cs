using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Core.Constants;
using Core.Events;
using Core.Services;
using UI.Managers;

namespace UI.Menus
{
    public sealed class LoadingManager : MonoBehaviour, ISceneLoader
    {
        [SerializeField] float loadingProgressThreshold = 0.9f;
        [SerializeField] float minimumLoadingTime = 0.3f;
        [SerializeField] float fadeToBlackDuration = 0.3f;
        [SerializeField] float fadeFromBlackDuration = 0.45f;

        static LoadingManager? instance;
        bool isLoading;
        CanvasGroup? fadeGroup;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetInstance() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            if (instance != null) return;
            _ = new GameObject(nameof(LoadingManager)).AddComponent<LoadingManager>();
        }

        void Awake()
        {
            if (instance != null) { Destroy(gameObject); return; }
            instance = this;
            DontDestroyOnLoad(gameObject);
            ServiceLocator.Register<ISceneLoader>(this);
            BuildFadeOverlay();
        }

        /// <summary>Persistent black curtain above every canvas: fades out before scene activation, back in after.</summary>
        void BuildFadeOverlay()
        {
            var go = new GameObject("SceneFade", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            fadeGroup = go.GetComponent<CanvasGroup>();
            fadeGroup.alpha = 0f;
            fadeGroup.blocksRaycasts = false;
            fadeGroup.interactable = false;

            var imageGo = new GameObject("Black", typeof(RectTransform), typeof(Image));
            imageGo.transform.SetParent(go.transform, false);
            var rt = (RectTransform)imageGo.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var image = imageGo.GetComponent<Image>();
            image.color = Color.black;
            image.raycastTarget = false;
        }

        async Awaitable FadeTo(float target, float duration)
        {
            if (fadeGroup == null) return;
            float start = fadeGroup.alpha;
            if (duration <= 0f || Mathf.Approximately(start, target))
            {
                fadeGroup.alpha = target;
                return;
            }
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                if (fadeGroup == null) return;
                fadeGroup.alpha = Mathf.SmoothStep(start, target, Mathf.Clamp01(elapsed / duration));
                await Awaitable.NextFrameAsync();
            }
            if (fadeGroup != null) fadeGroup.alpha = target;
        }

        void OnDestroy()
        {
            if (instance != this) return;
            instance = null;
            ServiceLocator.Unregister<ISceneLoader>();
        }

        void OnEnable() => EventBus.Subscribe<LevelCompletedEvent>(OnLevelCompleted);
        void OnDisable() => EventBus.Unsubscribe<LevelCompletedEvent>(OnLevelCompleted);

        void OnLevelCompleted(LevelCompletedEvent _) => LoadNextLevel();

        public void LoadNextLevel()
        {
            string active = SceneManager.GetActiveScene().name;
            // The last scene in levelOrder (the credits roll) has no successor and navigates itself.
            if (GameConfig.Default.TryGetNextLevel(active, out var next)) _ = LoadAsync(next);
        }

        public void LoadScene(string? sceneName) => _ = LoadAsync(sceneName);

        async Awaitable LoadAsync(string? sceneName)
        {
            if (isLoading) return;
            isLoading = true;
            var ui = ServiceLocator.Get<UIManager>();
            try
            {
                await FadeTo(1f, fadeToBlackDuration);
                ui?.ShowLoadingScreen(true);

                if (string.IsNullOrEmpty(sceneName))
                {
                    Debug.LogWarning("[LoadingManager] No scene name provided; falling back to first level.");
                    sceneName = GameConfig.Default.FirstLevelSceneName;
                }
                var op = string.IsNullOrEmpty(sceneName) ? null : SceneManager.LoadSceneAsync(sceneName);
                if (op == null)
                {
                    Debug.LogWarning($"[LoadingManager] Scene '{sceneName}' is not in Build Settings; falling back to first level.");
                    var fallback = GameConfig.Default.FirstLevelSceneName;
                    if (string.IsNullOrEmpty(fallback)) return;
                    op = SceneManager.LoadSceneAsync(fallback);
                    if (op == null) return;
                }
                // Scenes in Build Settings cap async progress at 0.9 until allowSceneActivation, so that is "done".
                op.allowSceneActivation = false;

                // Guard a misconfigured threshold: 0 would divide by zero, >=1 would never be reached.
                float threshold = Mathf.Clamp(loadingProgressThreshold, 0.01f, 0.9f);
                while (op.progress < threshold)
                {
                    ui?.UpdateLoadingImage(op.progress / threshold);
                    await Awaitable.NextFrameAsync();
                }

                ui?.UpdateLoadingImage(1f);
                // Unscaled: a load requested from the game-over or menu state may run with timeScale 0.
                float end = Time.unscaledTime + minimumLoadingTime;
                while (Time.unscaledTime < end) await Awaitable.NextFrameAsync();
                op.allowSceneActivation = true;
                // Activation happens asynchronously after the flag flips; keep the overlay and the
                // isLoading lock until the new scene is actually live.
                while (!op.isDone) await Awaitable.NextFrameAsync();
            }
            catch (Exception e)
            {
                Debug.LogError($"[LoadingManager] Load of '{sceneName}' failed: {e.Message}");
            }
            finally
            {
                // Always drop the overlay and unlock the loader, or the game is stuck behind a loading screen.
                // Resolve the UI again: the one captured before the load belonged to the scene that was just
                // unloaded, and touching a destroyed UIManager here would abort this block before the fade-out.
                var currentUi = ServiceLocator.Get<UIManager>();
                if (currentUi != null) currentUi.ShowLoadingScreen(false);
                isLoading = false;
                _ = FadeTo(0f, fadeFromBlackDuration);
            }
        }
    }
}
