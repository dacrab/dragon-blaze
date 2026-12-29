using System.Collections;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Core.Input;
using Core.Services;
using Environment.Interactables;
using Gameplay.Combat;
using UI.HUD;
using UI.Menus;

namespace DragonBlaze.Tests
{
    public class FeatureTests
    {
        [UnityTest]
        public IEnumerator MainMenu_LevelSelectPanelOpensAndWiresLevels()
        {
            yield return LoadScene("MainMenu");
            var transforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var main = transforms.First(t => t.name == "MainMenuPanel");
            var levelPanel = transforms.First(t => t.name == "LevelSelectPanel");
            Assert.IsFalse(levelPanel.gameObject.activeSelf);

            var selectButton = main.GetComponentsInChildren<Button>(true).First(b => b.name == "LevelSelectButton");
            selectButton.onClick.Invoke();
            yield return null;
            Assert.IsTrue(levelPanel.gameObject.activeSelf);
            Assert.IsFalse(main.gameObject.activeSelf);

            var panel = levelPanel.GetComponent<LevelSelectPanel>();
            Assert.IsNotNull(panel, "LevelSelectPanel component missing");
            var levelButtons = levelPanel.GetComponentsInChildren<Button>(true)
                .Where(b => b.name.StartsWith("LevelButton_")).ToArray();
            Assert.AreEqual(4, levelButtons.Length, "Level select should list all four levels");
            Assert.IsTrue(levelButtons.First(b => b.name == "LevelButton_1").interactable, "Level 1 must always be selectable");
            var levelLabels = levelPanel.GetComponentsInChildren<TMP_Text>(true)
                .Where(t => t.text.StartsWith("LEVEL ")).ToArray();
            Assert.GreaterOrEqual(levelLabels.Length, 4, "Level buttons should have labels");

            var backButton = levelPanel.GetComponentsInChildren<Button>(true).First(b => b.name == "BackButton");
            backButton.onClick.Invoke();
            yield return null;
            Assert.IsTrue(main.gameObject.activeSelf);
            Assert.IsFalse(levelPanel.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator ControlsPanel_ResetButtonClearsRebindOverrides()
        {
            yield return LoadScene("MainMenu");
            var reader = InputReader.Instance;
            if (reader == null) Assert.Ignore("InputReader asset missing.");
            var jump = reader!.FindAction("Jump");
            Assert.IsNotNull(jump);
            jump!.ApplyBindingOverride(0, "<Keyboard>/k");
            reader.SaveBindingOverrides();
            Assert.AreEqual("<Keyboard>/k", jump.bindings[0].effectivePath);

            var controls = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .First(t => t.name == "ControlsPanel");
            controls.gameObject.SetActive(true);
            yield return null;
            var reset = controls.GetComponentsInChildren<KeybindResetButton>(true).FirstOrDefault();
            Assert.IsNotNull(reset, "ControlsPanel needs a KeybindResetButton");
            reset!.GetComponent<Button>().onClick.Invoke();
            yield return null;

            Assert.AreNotEqual("<Keyboard>/k", jump.bindings[0].effectivePath, "Reset should drop binding overrides");
            Assert.IsFalse(PlayerPrefs.HasKey("input.bindings"), "Reset should clear the saved overrides");
            var label = controls.GetComponentsInChildren<RebindButton>(true)
                .First(r => r.name == "RebindJump").GetComponentInChildren<TMP_Text>(true);
            Assert.AreEqual("JUMP: Space", label.text, "Reset should refresh rebind labels");

            jump.RemoveBindingOverride(0);
            PlayerPrefs.DeleteKey("input.bindings");
            PlayerPrefs.Save();
        }

        [UnityTest]
        public IEnumerator Credits_ShowsRunSummary()
        {
            yield return LoadScene("Credits");
            var display = Object.FindFirstObjectByType<RunSummaryDisplay>();
            Assert.IsNotNull(display, "Credits scene needs a RunSummaryDisplay");
            var text = display!.GetComponent<TMP_Text>();
            Assert.IsNotNull(text);
            StringAssert.StartsWith("TIME ", text!.text);
            StringAssert.Contains("COINS", text.text);
            StringAssert.Contains("DEATHS", text.text);
            Assert.IsTrue(System.Text.RegularExpressions.Regex.IsMatch(text.text, @"^TIME \d{2}:\d{2}"), text.text);
        }

        [UnityTest]
        public IEnumerator Level4_ExitIsGatedByBoss()
        {
            yield return LoadScene("Level4");
            var exit = Object.FindObjectsByType<LevelExit>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .First(e => e.name == "LevelExit_02");
            var exitSo = new UnityEditor.SerializedObject(exit);
            var boss = exitSo.FindProperty("boss").objectReferenceValue as Health;
            Assert.IsNotNull(boss, "Level4 exit must be gated by a boss Health");
            Assert.Greater(boss!.MaxHealth, 100f, "Boss should be tougher than a regular enemy");
            Assert.IsTrue(boss.IsAlive);

            var boosts = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(t => t.name == "DamageBoost_01" && t.GetComponent<Gameplay.Items.Collectibles.Collectible>() != null)
                .ToArray();
            Assert.AreEqual(1, boosts.Length, "Level4 should contain the damage power-up pickup");
        }

        static IEnumerator LoadScene(string sceneName)
        {
            var load = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            while (load != null && !load.isDone) yield return null;
            yield return null;
        }
    }
}
