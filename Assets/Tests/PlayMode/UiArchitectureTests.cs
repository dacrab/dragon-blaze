using System.Collections;
using System.Reflection;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Core.Constants;
using Core.Events;
using Core.Managers;
using Core.Services;
using Core.State;
using Gameplay.Combat;
using UI.HUD;
using UI.Managers;

namespace DragonBlaze.Tests
{
    public class UiArchitectureTests
    {
        [UnityTest]
        public IEnumerator UIManager_ShowsCurrentCoinsAndHandlesPauseAndGameOver()
        {
            var gameManager = ServiceLocator.Get<IGameManager>();
            Assert.IsNotNull(gameManager, "GameManager must be bootstrapped");
            var gm = gameManager!;
            int originalCoins = gm.TotalCoins;
            try
            {
                gm.ResetCoins();
                gm.AddCoins(37);
                yield return LoadScene("Level1");

                var ui = Object.FindFirstObjectByType<UIManager>();
                Assert.IsNotNull(ui, "Level1 has no UIManager");

                var coinText = GetField<TextMeshProUGUI>(ui, "coinText");
                Assert.IsNotNull(coinText, "Level1 UIManager coinText is not wired");
                Assert.AreEqual("37", coinText!.text,
                    "HUD should show the current total on enable instead of waiting for the next pickup");
                gm.AddCoins(5);
                Assert.AreEqual("42", coinText.text, "HUD should update on ScoreChangedEvent");

                var pauseScreen = GetField<GameObject>(ui, "pauseScreen");
                var gameOverScreen = GetField<GameObject>(ui, "gameOverScreen");
                Assert.IsNotNull(pauseScreen, "pauseScreen is not wired");
                Assert.IsNotNull(gameOverScreen, "gameOverScreen is not wired");
                ui.PauseGame();
                Assert.IsTrue(pauseScreen!.activeSelf, "PauseGame should open the pause screen");
                EventBus.Raise(new GameStateChangedEvent(GameState.GameOver));
                Assert.IsTrue(gameOverScreen!.activeSelf, "GameOver should show the game over screen");
                Assert.IsFalse(pauseScreen.activeSelf, "GameOver must dismiss the pause screen");
                ui.TogglePause();
                Assert.IsFalse(pauseScreen.activeSelf, "Pause must not open over the game over screen");
            }
            finally
            {
                EventBus.Raise(new GameStateChangedEvent(GameState.Gameplay));
                ServiceLocator.Get<IGameStateManager>()?.ChangeState(GameState.Gameplay);
                gm.ResetCoins();
                if (originalCoins > 0) gm.AddCoins(originalCoins);
            }
        }

        [Test]
        public void HealthBar_RefreshesFromExistingPlayerHealthOnEnable()
        {
            var existingPlayer = ServiceLocator.Get<IPlayer>();
            GameObject? playerGo = null;
            GameObject? barGo = null;
            try
            {
                playerGo = new GameObject("TestPlayer") { tag = GameConstants.Tags.Player };
                playerGo.AddComponent<SpriteRenderer>();
                playerGo.AddComponent<Animator>();
                var health = playerGo.AddComponent<Health>();
                ServiceLocator.Register<IPlayer>(new FakePlayer(playerGo.transform));
                health.TakeDamagePerSecond(25f);
                Assert.AreEqual(75f, health.CurrentHealth, 0.0001f);

                barGo = new GameObject("HealthBar", typeof(RectTransform));
                barGo.SetActive(false);
                var image = barGo.AddComponent<Image>();
                image.fillAmount = 0f;
                var bar = barGo.AddComponent<HealthBar>();
                var field = typeof(HealthBar).GetField("currentHealthBar",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(field, "HealthBar.currentHealthBar serialized field must remain");
                field!.SetValue(bar, image);
                barGo.SetActive(true);

                Assert.AreEqual(0.75f, image.fillAmount, 0.0001f,
                    "HealthBar should refresh from the current player health on enable");
                EventBus.Raise(new HealthChangedEvent(40f, 100f));
                Assert.AreEqual(0.4f, image.fillAmount, 0.0001f,
                    "HealthBar should still update from HealthChangedEvent");
            }
            finally
            {
                RestorePlayer(existingPlayer);
                if (barGo != null) Object.DestroyImmediate(barGo);
                if (playerGo != null) Object.DestroyImmediate(playerGo);
            }
        }

        [Test]
        public void HealthBar_WithoutPlayer_DoesNotThrow()
        {
            var existingPlayer = ServiceLocator.Get<IPlayer>();
            GameObject? barGo = null;
            try
            {
                ServiceLocator.Unregister<IPlayer>();
                var go = new GameObject("HealthBar", typeof(RectTransform));
                barGo = go;
                go.SetActive(false);
                var image = go.AddComponent<Image>();
                var bar = go.AddComponent<HealthBar>();
                var field = typeof(HealthBar).GetField("currentHealthBar",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(field, "HealthBar.currentHealthBar serialized field must remain");
                field!.SetValue(bar, image);
                Assert.DoesNotThrow(() => go.SetActive(true));
            }
            finally
            {
                RestorePlayer(existingPlayer);
                if (barGo != null) Object.DestroyImmediate(barGo);
            }
        }

        static void RestorePlayer(IPlayer? existingPlayer)
        {
            if (existingPlayer != null) ServiceLocator.Register<IPlayer>(existingPlayer);
            else ServiceLocator.Unregister<IPlayer>();
        }

        static T? GetField<T>(object target, string name) where T : class
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"{target.GetType().Name}.{name} field is missing");
            return (T?)field!.GetValue(target);
        }

        static IEnumerator LoadScene(string sceneName)
        {
            var load = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            while (load != null && !load.isDone) yield return null;
            yield return null;
        }

        sealed class FakePlayer : IPlayer
        {
            public FakePlayer(Transform transform) => Transform = transform;

            public Transform Transform { get; }
            public float Damage => 0f;
            public bool HasCheckpoint() => false;
            public void AddModifier(PlayerStat stat, float factor, float duration) { }
        }
    }
}
