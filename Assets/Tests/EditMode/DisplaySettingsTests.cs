using NUnit.Framework;
using UnityEngine;
using Core.Settings;

namespace DragonBlaze.Tests
{
    public class DisplaySettingsTests
    {
        [Test]
        public void TogglesFlipAndPersistPreferences()
        {
            int originalFullscreen = PlayerPrefs.GetInt("display.fullscreen", 1);
            int originalVSync = PlayerPrefs.GetInt("display.vsync", 1);
            int originalVSyncCount = QualitySettings.vSyncCount;

            try
            {
                bool fullscreen = DisplaySettings.Fullscreen;
                DisplaySettings.ToggleFullscreen();
                Assert.AreEqual(!fullscreen, DisplaySettings.Fullscreen);
                Assert.AreEqual(DisplaySettings.Fullscreen ? "FULLSCREEN: ON" : "FULLSCREEN: OFF",
                    DisplaySettings.FullscreenLabel);

                bool vsync = DisplaySettings.VSync;
                DisplaySettings.ToggleVSync();
                Assert.AreEqual(!vsync, DisplaySettings.VSync);
                Assert.AreEqual(!vsync ? 1 : 0, QualitySettings.vSyncCount);
                Assert.AreEqual(DisplaySettings.VSync ? "VSYNC: ON" : "VSYNC: OFF", DisplaySettings.VSyncLabel);

                StringAssert.StartsWith("RESOLUTION:", DisplaySettings.ResolutionLabel);
            }
            finally
            {
                PlayerPrefs.SetInt("display.fullscreen", originalFullscreen);
                PlayerPrefs.SetInt("display.vsync", originalVSync);
                PlayerPrefs.Save();
                QualitySettings.vSyncCount = originalVSyncCount;
            }
        }
    }
}
