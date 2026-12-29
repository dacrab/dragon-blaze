using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using Core.Constants;
using Core.Input;
using Core.Services;
using Core.State;
using Gameplay.Characters.Player;
using UI.Managers;
using UI.Menus;

namespace DragonBlaze.Tests
{
    public sealed class CriticalFlowTests
    {
        static readonly FieldInfo IsLoadingField = typeof(LoadingManager).GetField("isLoading",
            BindingFlags.Instance | BindingFlags.NonPublic)!;

        [UnityTest]
        public IEnumerator LevelTransition_ClearsFadeAndLoadingLock_AndEnablesGameplayInput()
        {
            yield return LoadScene("Level1");
            var state = ServiceLocator.Get<IGameStateManager>();
            state?.ChangeState(GameState.Gameplay);
            var loader = Object.FindFirstObjectByType<LoadingManager>();
            Assert.IsNotNull(loader, "LoadingManager must be bootstrapped");
            var ui = Object.FindFirstObjectByType<UIManager>();
            Assert.IsNotNull(ui, "Level1 has no UIManager");

            // Regression: the finally block used to touch the previous scene's destroyed UIManager,
            // leaving the fade fully black and isLoading stuck at true so the game could never continue.
            loader!.LoadNextLevel();

            float deadline = Time.realtimeSinceStartup + 30f;
            bool settled = false;
            while (Time.realtimeSinceStartup < deadline)
            {
                var fade = GameObject.Find("SceneFade")?.GetComponent<CanvasGroup>();
                bool isLoading = (bool)IsLoadingField.GetValue(loader);
                if (SceneManager.GetActiveScene().name == "Level2" && !isLoading
                    && (fade == null || fade.alpha < 0.05f))
                {
                    settled = true;
                    break;
                }
                yield return null;
            }

            Assert.IsTrue(settled, "Transition from Level1 never finished (black screen / loading lock)");
            Assert.AreEqual("Level2", SceneManager.GetActiveScene().name, "LevelCompleted should load the next level");
            Assert.IsFalse((bool)IsLoadingField.GetValue(loader), "Loading lock must be released after the transition");

            var loadingScreen = GameObject.Find("LoadingScreen");
            Assert.IsTrue(loadingScreen == null || !loadingScreen.activeSelf, "Loading screen must be hidden after load");

            // Regression: a directly started scene never raised sceneLoaded, so the gameplay map stayed off.
            var reader = InputReader.Instance;
            Assert.IsNotNull(reader, "InputReader asset missing");
            var move = reader!.FindAction("Move");
            Assert.IsNotNull(move, "Move action missing");
            Assert.IsTrue(move!.actionMap.enabled, "Gameplay input map must be enabled after a level transition");
        }

        [UnityTest]
        public IEnumerator LevelSpawns_DoNotOverlapSolidProps_AndPlayerRestsAtSpawn()
        {
            var state = ServiceLocator.Get<IGameStateManager>();
            state?.ChangeState(GameState.Gameplay);
            foreach (var sceneName in new[] { "Level1", "Level2", "Level3", "Level4" })
            {
                Vector3? spawnAtLoad = null;
                UnityAction<Scene, LoadSceneMode>? onLoaded = null;
                onLoaded = (scene, _) =>
                {
                    if (scene.name != sceneName) return;
                    if (onLoaded != null) SceneManager.sceneLoaded -= onLoaded;
                    var found = Object.FindFirstObjectByType<Player>();
                    if (found != null) spawnAtLoad = found.transform.position;
                };
                SceneManager.sceneLoaded += onLoaded;
                var load = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
                while (load != null && !load.isDone) yield return null;
                SceneManager.sceneLoaded -= onLoaded;
                state?.ChangeState(GameState.Gameplay);
                Physics2D.SyncTransforms();

                var player = Object.FindFirstObjectByType<Player>();
                Assert.IsNotNull(player, sceneName + " has no Player");
                var col = player!.GetComponent<BoxCollider2D>();
                Assert.IsNotNull(col, sceneName + " player has no BoxCollider2D");
                var spawn = spawnAtLoad ?? player.transform.position;
                var scale = player.transform.lossyScale;
                var boxSize = Vector2.Scale(col!.size, new Vector2(scale.x, scale.y));
                var boxCenter = (Vector2)spawn + Vector2.Scale(col.offset, new Vector2(scale.x, scale.y));

                // Regression: Level2 spawned the player inside a scaled solid prop and physics shoved it sideways.
                foreach (var hit in Physics2D.OverlapBoxAll(boxCenter, boxSize, 0f))
                {
                    if (hit == null || hit == col || hit.isTrigger) continue;
                    if (hit is TilemapCollider2D || hit is CompositeCollider2D) continue;
                    if (hit.transform.IsChildOf(player.transform)) continue;
                    Assert.Fail($"{sceneName}: spawn {spawn} overlaps solid '{hit.name}' ({hit.GetType().Name})");
                }

                float settleEnd = Time.time + 1f;
                while (Time.time < settleEnd) yield return null;
                Assert.IsTrue(player.IsGrounded, $"{sceneName}: player is not grounded after spawn");
                Assert.Less(Mathf.Abs(player.transform.position.x - spawn.x), 0.1f,
                    $"{sceneName}: player was pushed sideways at spawn ({spawn.x:F2} -> {player.transform.position.x:F2})");
                Assert.Less(Mathf.Abs(player.transform.position.y - spawn.y), 0.5f,
                    $"{sceneName}: player fell away from spawn ({spawn.y:F2} -> {player.transform.position.y:F2})");
            }
            // Leave a neutral scene behind so later tests do not run alongside a live level.
            yield return LoadScene("Level1");
        }

        static IEnumerator LoadScene(string sceneName)
        {
            var load = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            while (load != null && !load.isDone) yield return null;
            yield return null;
        }
    }
}
