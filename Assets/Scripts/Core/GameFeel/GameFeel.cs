using UnityEngine;
using Core.Constants;
using Core.Pooling;
using Core.State;

namespace Core.GameFeel
{
    /// <summary>Convenience entry points for pooled juice effects and hit-stop.</summary>
    public static class GameFeel
    {
        static GameFeelConfig? Config => GameFeelConfig.Default;

        public static void DustBurst(Vector3 position) => Spawn(Config?.landDust, position);
        public static void RunDust(Vector3 position) => Spawn(Config?.runDust, position);
        public static void HitSpark(Vector3 position) => Spawn(Config?.hitSpark, position);
        public static void DeathBurst(Vector3 position) => Spawn(Config?.deathBurst, position);
        public static void CoinSparkle(Vector3 position) => Spawn(Config?.coinSparkle, position);
        public static void CheckpointPulse(Vector3 position) => Spawn(Config?.checkpointPulse, position);

        static void Spawn(GameObject? prefab, Vector3 position)
        {
            if (prefab == null) return;
            VfxPool.Spawn(prefab, position, Quaternion.identity);
        }

        /// <summary>Requests a brief freeze-frame. Ignored outside gameplay so menus and tests are untouched.</summary>
        public static void HitStop(float duration)
        {
            if (duration <= 0f || !GameStateManager.IsCurrentlyPlaying) return;
            if (!Core.Settings.AccessibilitySettings.HitStop) return;
            HitStopRunner.Request(duration);
        }
    }

    /// <summary>Persistent tiny runner that freezes scaled time for a few unscaled frames and restores it.</summary>
    public sealed class HitStopRunner : MonoBehaviour
    {
        static HitStopRunner? instance;

        float remaining;
        float restoreScale = 1f;
        bool active;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        public static void Request(float duration)
        {
            if (instance == null)
            {
                var go = new GameObject(nameof(HitStopRunner));
                DontDestroyOnLoad(go);
                instance = go.AddComponent<HitStopRunner>();
            }
            instance.Play(duration);
        }

        void Play(float duration)
        {
            if (!active) restoreScale = Time.timeScale;
            active = true;
            remaining = Mathf.Max(remaining, duration);
            Time.timeScale = 0f;
        }

        void Update()
        {
            if (!active) return;
            // A pause/game-over state owns time scale; never overwrite it when hit-stop ends.
            // Turning hit-stop off in the options must also release a freeze already in progress.
            if (!GameStateManager.IsCurrentlyPlaying || !Core.Settings.AccessibilitySettings.HitStop)
            {
                active = false;
                remaining = 0f;
                if (GameStateManager.IsCurrentlyPlaying) Time.timeScale = restoreScale;
                return;
            }
            remaining -= Time.unscaledDeltaTime;
            if (remaining > 0f) return;
            active = false;
            Time.timeScale = restoreScale;
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
            if (active && GameStateManager.IsCurrentlyPlaying) Time.timeScale = restoreScale;
        }
    }
}
