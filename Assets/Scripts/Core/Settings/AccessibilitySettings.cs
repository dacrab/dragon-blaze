using UnityEngine;

namespace Core.Settings
{
    /// <summary>Persisted game-feel preferences for players who want less screen motion or flash.</summary>
    public static class AccessibilitySettings
    {
        const string ScreenShakeKey = "access.screenShake";
        const string HitStopKey = "access.hitStop";
        const string PostFxKey = "access.postFx";

        public static bool ScreenShake => PlayerPrefs.GetInt(ScreenShakeKey, 1) == 1;
        public static bool HitStop => PlayerPrefs.GetInt(HitStopKey, 1) == 1;
        public static bool PostFx => PlayerPrefs.GetInt(PostFxKey, 1) == 1;

        public static string ScreenShakeLabel => ScreenShake ? "SCREEN SHAKE: ON" : "SCREEN SHAKE: OFF";
        public static string HitStopLabel => HitStop ? "HIT STOP: ON" : "HIT STOP: OFF";
        public static string PostFxLabel => PostFx ? "POST FX: ON" : "POST FX: OFF";

        public static void ToggleScreenShake() => Flip(ScreenShakeKey, ScreenShake);
        public static void ToggleHitStop() => Flip(HitStopKey, HitStop);
        public static void TogglePostFx() => Flip(PostFxKey, PostFx);

        static void Flip(string key, bool current)
        {
            PlayerPrefs.SetInt(key, current ? 0 : 1);
            PlayerPrefs.Save();
        }
    }
}
