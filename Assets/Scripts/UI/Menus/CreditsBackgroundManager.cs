using System.Threading;
using UnityEngine;
using UnityEngine.UI;
using Core.Constants;
using Core.Input;
using Core.Services;

namespace UI.Menus
{
    public sealed class CreditsBackgroundManager : MonoBehaviour
    {
        [SerializeField] Image[] backgrounds;
        [SerializeField] float transitionTime = 2f;

        int currentIndex;
        InputReader? inputReader;
        CancellationTokenSource? loopCts;
        bool initialized;

        void Start()
        {
            if (backgrounds is not { Length: > 0 }) return;
            for (int i = 0; i < backgrounds.Length; i++) SetAlpha(backgrounds[i], i == 0 ? 1f : 0f);
            initialized = true;
            StartLoop();
        }

        void OnEnable()
        {
            // Re-enabling after a disable must restart the cross-fade: the previous loop already exited.
            if (initialized) StartLoop();
            inputReader = InputReader.Instance;
            if (inputReader == null) return;
            inputReader.InteractEvent += LoadMainMenu;
            inputReader.EnableUIInput();
        }

        void OnDisable()
        {
            if (inputReader != null) inputReader.InteractEvent -= LoadMainMenu;
            loopCts?.Cancel();
            loopCts?.Dispose();
            loopCts = null;
        }

        void StartLoop()
        {
            // A single background has nothing to cross-fade to; the loop would just blink it off and on.
            if (backgrounds is not { Length: > 1 }) return;
            loopCts?.Cancel();
            loopCts?.Dispose();
            loopCts = new CancellationTokenSource();
            _ = TransitionLoop(loopCts.Token);
        }

        void OnDestroy()
        {
            loopCts?.Cancel();
            loopCts?.Dispose();
            loopCts = null;
        }

        void LoadMainMenu() => ServiceLocator.Get<ISceneLoader>()?.LoadScene(GameConfig.Default.MainMenuSceneName);

        async Awaitable TransitionLoop(CancellationToken ct)
        {
            int count = backgrounds.Length;
            while (!ct.IsCancellationRequested && gameObject.activeInHierarchy)
            {
                var current = backgrounds[currentIndex];
                var next = backgrounds[(currentIndex + 1) % count];
                await CrossFade(current, next, ct);
                currentIndex = (currentIndex + 1) % count;
            }
        }

        async Awaitable CrossFade(Image from, Image to, CancellationToken ct)
        {
            if (transitionTime <= 0f)
            {
                // A zero-duration fade still needs a yield, or the caller's while loop spins forever in one frame.
                SetAlpha(from, 0f);
                SetAlpha(to, 1f);
                await Awaitable.NextFrameAsync();
                return;
            }
            for (float t = 0; t < transitionTime && !ct.IsCancellationRequested; t += Time.deltaTime)
            {
                float a = Mathf.Clamp01(t / transitionTime);
                SetAlpha(from, 1 - a);
                SetAlpha(to, a);
                await Awaitable.NextFrameAsync();
            }
            if (!ct.IsCancellationRequested)
            {
                SetAlpha(from, 0f);
                SetAlpha(to, 1f);
            }
        }

        void SetAlpha(Image image, float alpha) =>
            image.color = new(image.color.r, image.color.g, image.color.b, alpha);
    }
}
