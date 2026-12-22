using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Core.Settings
{
    /// <summary>Persisted display preferences applied at boot and from the options menus.</summary>
    public static class DisplaySettings
    {
        const string FullscreenKey = "display.fullscreen";
        const string VSyncKey = "display.vsync";
        const string ResolutionKey = "display.resolution";

        public static bool Fullscreen => PlayerPrefs.GetInt(FullscreenKey, 1) == 1;
        public static bool VSync => PlayerPrefs.GetInt(VSyncKey, 1) == 1;
        public static int ResolutionIndex => PlayerPrefs.GetInt(ResolutionKey, 0);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap() => Apply();

        public static void ToggleFullscreen()
        {
            PlayerPrefs.SetInt(FullscreenKey, Fullscreen ? 0 : 1);
            Apply();
        }

        public static void ToggleVSync()
        {
            PlayerPrefs.SetInt(VSyncKey, VSync ? 0 : 1);
            Apply();
        }

        public static void CycleResolution()
        {
            var resolutions = Resolutions();
            if (resolutions.Count == 0) return;
            PlayerPrefs.SetInt(ResolutionKey, (ResolutionIndex + 1) % resolutions.Count);
            Apply();
        }

        public static string FullscreenLabel => Fullscreen ? "FULLSCREEN: ON" : "FULLSCREEN: OFF";
        public static string VSyncLabel => VSync ? "VSYNC: ON" : "VSYNC: OFF";

        public static string ResolutionLabel
        {
            get
            {
                var resolutions = Resolutions();
                if (resolutions.Count == 0) return "RESOLUTION: DEFAULT";
                var r = resolutions[Mathf.Clamp(ResolutionIndex, 0, resolutions.Count - 1)];
                return $"RESOLUTION: {r.width}x{r.height}";
            }
        }

        static List<Resolution> Resolutions()
        {
            var seen = new HashSet<(int, int)>();
            var list = Screen.resolutions
                .Where(r => r.width > 0 && r.height > 0)
                .OrderByDescending(r => r.width)
                .ThenByDescending(r => r.height)
                .Where(r => seen.Add((r.width, r.height)))
                .ToList();
            if (list.Count == 0) list.Add(Screen.currentResolution);
            return list;
        }

        static void Apply()
        {
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            // Do not resize the Editor Game view or headless test runner.
            if (Application.isEditor) return;

            var mode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            var resolutions = Resolutions();
            if (resolutions.Count == 0)
            {
                Screen.fullScreenMode = mode;
                return;
            }
            var r = resolutions[Mathf.Clamp(ResolutionIndex, 0, resolutions.Count - 1)];
            Screen.SetResolution(r.width, r.height, mode);
        }
    }
}
