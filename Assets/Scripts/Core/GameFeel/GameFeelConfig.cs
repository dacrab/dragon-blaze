using UnityEngine;

namespace Core.GameFeel
{
    /// <summary>Shared references and tuning for game-feel feedback, loaded from Resources so gameplay
    /// scripts do not each need their own perfab wiring.</summary>
    [CreateAssetMenu(fileName = "GameFeelConfig", menuName = "DragonBlaze/Config/Game Feel Config")]
    public sealed class GameFeelConfig : ScriptableObject
    {
        public const string DefaultResourcesPath = "GameFeelConfig";

        static GameFeelConfig? cached;

        public static GameFeelConfig? Default
        {
            get
            {
                if (cached != null) return cached;
                cached = Resources.Load<GameFeelConfig>(DefaultResourcesPath);
                return cached;
            }
        }

        [Header("VFX Prefabs")]
        public GameObject? landDust;
        public GameObject? runDust;
        public GameObject? hitSpark;
        public GameObject? deathBurst;
        public GameObject? coinSparkle;
        public GameObject? checkpointPulse;

        [Header("Feel")]
        [Tooltip("Seconds of unscaled hit-stop on a non-fatal enemy hit.")]
        public float enemyHitStop = 0.035f;
        [Tooltip("Seconds of unscaled hit-stop when an enemy dies.")]
        public float enemyDeathHitStop = 0.07f;

        [Header("Squash & Stretch")]
        public float jumpStretch = 1.22f;
        public float landSquash = 0.72f;
        public float dashStretch = 1.3f;
        public float squashDuration = 0.18f;

        [Header("Camera")]
        [Tooltip("Minimum downward speed that counts as a hard landing.")]
        public float hardLandingSpeed = 9f;
        public float hardLandingShake = 0.25f;
        public float exitZoomStrength = 0.84f;
        public float exitZoomDuration = 0.4f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() => cached = null;
    }
}
