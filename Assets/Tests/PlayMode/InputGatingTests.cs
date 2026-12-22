using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Core.Constants;
using Core.Events;
using Core.Services;
using Core.State;
using Environment.Interactables;
using Gameplay.Characters.NPCs;
using Gameplay.Characters.Player;
using Gameplay.Combat;
using Gameplay.Dialogue;

namespace DragonBlaze.Tests
{
    public sealed class InputGatingTests
    {
        [UnityTest]
        public IEnumerator Player_ActionsBlockedWhenPausedDialogueOrDead()
        {
            var state = ServiceLocator.Get<IGameStateManager>();
            Assert.IsNotNull(state, "GameStateManager should be bootstrapped");
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/Player.prefab");
            Assert.IsNotNull(prefab, "Player.prefab missing");

            state!.ChangeState(GameState.Gameplay);
            var previousPlayer = ServiceLocator.Get<IPlayer>();
            var go = Object.Instantiate(prefab, new Vector3(1000f, 1000f, 0f), Quaternion.identity);
            yield return null;
            var player = go.GetComponent<Player>();
            var rb = go.GetComponent<Rigidbody2D>();
            var health = go.GetComponent<Health>();
            Assert.IsNotNull(player, "Player component missing");
            Assert.IsNotNull(rb, "Player Rigidbody2D missing");
            Assert.IsNotNull(health, "Player Health missing");
            try
            {
                rb.linearVelocity = Vector2.zero;
                SetField(player!, "jumpCount", 1);

                state.ChangeState(GameState.Paused);
                Invoke(player!, "OnMove", 1f);
                Assert.AreEqual(0f, GetField<float>(player!, "horizontalInput"), "paused move must not queue");
                Invoke(player!, "OnJump");
                Assert.AreEqual(0f, rb!.linearVelocity.y, "paused jump must not queue");
                Invoke(player!, "OnDash");
                Assert.IsFalse(GetField<bool>(player!, "dashing"), "paused dash must not start");

                state.ChangeState(GameState.Dialogue);
                Invoke(player!, "OnMove", 1f);
                Assert.AreEqual(0f, GetField<float>(player!, "horizontalInput"), "dialogue move must not queue");

                state.ChangeState(GameState.Gameplay);
                Invoke(player!, "OnMove", 1f);
                Assert.AreEqual(1f, GetField<float>(player!, "horizontalInput"), "gameplay move should still work");
                Invoke(player!, "OnJump");
                Assert.Greater(rb.linearVelocity.y, 0f, "gameplay jump should still work");

                // Simulate dead during the GameOver delay while state is still Gameplay.
                rb.linearVelocity = Vector2.zero;
                SetField(player!, "jumpCount", 1);
                health!.TakeDamage(9999f);
                Assert.IsFalse(health.IsAlive, "lethal damage should kill the player");
                Invoke(player!, "OnMove", 1f);
                Assert.AreEqual(0f, GetField<float>(player!, "horizontalInput"), "dead player move must be blocked");
                Invoke(player!, "OnJump");
                Assert.AreEqual(0f, rb.linearVelocity.y, "dead player jump must be blocked");
                SetField(player!, "horizontalInput", 1f);
                Invoke(player!, "OnDash");
                Assert.IsFalse(GetField<bool>(player!, "dashing"), "dead player dash must be blocked");
            }
            finally
            {
                EventBus.Raise(new PlayerRespawnEvent());
                Object.DestroyImmediate(go);
                if (previousPlayer != null) ServiceLocator.Register<IPlayer>(previousPlayer);
                else ServiceLocator.Unregister<IPlayer>();
                state.ChangeState(GameState.Gameplay);
                Time.timeScale = 1f;
            }
        }

        [Test]
        public void TalkableNPC_InteractGatedByStateButStillAdvancesDialogue()
        {
            var state = ServiceLocator.Get<IGameStateManager>();
            Assert.IsNotNull(state, "GameStateManager should be bootstrapped");
            var previousDialogue = ServiceLocator.Get<IDialogueController>();
            var fake = new RecordingDialogueController();
            ServiceLocator.Register<IDialogueController>(fake);
            var player = new GameObject("PlayerTarget");
            var npcGo = new GameObject("Npc");
            var dialogue = ScriptableObject.CreateInstance<DialogueData>();
            dialogue.paragraphs = new[] { "Hello" };
            var npc = npcGo.AddComponent<TalkableNPC>();
            SetField(npc, "playerTransform", player.transform);
            SetField(npc, "dialogueText", dialogue);
            SetField(npc, "interactDistance", 5f);
            try
            {
                state!.ChangeState(GameState.Paused);
                Invoke(npc, "OnInteract");
                Assert.AreEqual(0, fake.Calls, "paused interact must be ignored");

                state.ChangeState(GameState.GameOver);
                Invoke(npc, "OnInteract");
                Assert.AreEqual(0, fake.Calls, "game over interact must be ignored");

                state.ChangeState(GameState.MainMenu);
                Invoke(npc, "OnInteract");
                Assert.AreEqual(0, fake.Calls, "menu interact must be ignored");

                state.ChangeState(GameState.Gameplay);
                Invoke(npc, "OnInteract");
                Assert.AreEqual(1, fake.Calls, "gameplay interact should open dialogue");

                state.ChangeState(GameState.Dialogue);
                Invoke(npc, "OnInteract");
                Assert.AreEqual(2, fake.Calls, "dialogue interact should advance dialogue");
            }
            finally
            {
                Object.DestroyImmediate(npcGo);
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(dialogue);
                if (previousDialogue != null) ServiceLocator.Register<IDialogueController>(previousDialogue);
                else ServiceLocator.Unregister<IDialogueController>();
                state?.ChangeState(GameState.Gameplay);
                Time.timeScale = 1f;
            }
        }

        [Test]
        public void LevelExit_InteractOnlyWhilePlaying()
        {
            var state = ServiceLocator.Get<IGameStateManager>();
            Assert.IsNotNull(state, "GameStateManager should be bootstrapped");
            int completed = 0;
            void OnLevelCompleted(LevelCompletedEvent _) => completed++;
            EventBus.Subscribe<LevelCompletedEvent>(OnLevelCompleted);
            var sceneLoader = ServiceLocator.Get<ISceneLoader>() as MonoBehaviour;
            bool loaderWasEnabled = sceneLoader != null && sceneLoader.enabled;
            var exitGo = new GameObject("Exit");
            var exit = exitGo.AddComponent<LevelExit>();
            SetField(exit, "playerInTrigger", true);
            try
            {
                // Prevent the real level-complete handler from loading a scene during the test.
                if (sceneLoader != null) sceneLoader.enabled = false;
                state!.ChangeState(GameState.Paused);
                Invoke(exit, "OnInteract");
                Assert.AreEqual(0, completed, "paused interact must not complete the level");

                state.ChangeState(GameState.Dialogue);
                Invoke(exit, "OnInteract");
                Assert.AreEqual(0, completed, "dialogue interact must not complete the level");

                state.ChangeState(GameState.GameOver);
                Invoke(exit, "OnInteract");
                Assert.AreEqual(0, completed, "game over interact must not complete the level");

                state.ChangeState(GameState.Gameplay);
                Invoke(exit, "OnInteract");
                Assert.AreEqual(1, completed, "gameplay interact should complete the level");
            }
            finally
            {
                EventBus.Unsubscribe<LevelCompletedEvent>(OnLevelCompleted);
                if (sceneLoader != null) sceneLoader.enabled = loaderWasEnabled;
                Object.DestroyImmediate(exitGo);
                state?.ChangeState(GameState.Gameplay);
                Time.timeScale = 1f;
            }
        }

        sealed class RecordingDialogueController : IDialogueController
        {
            public int Calls;

            public void DisplayNextParagraph(DialogueData dialogue, AudioClip? sound = null) => Calls++;
        }

        static void Invoke(object target, string methodName, params object[] args)
        {
            var method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"Missing method {methodName} on {target.GetType().Name}");
            method!.Invoke(target, args);
        }

        static T GetField<T>(object target, string name)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Missing field {name} on {target.GetType().Name}");
            return (T)field!.GetValue(target)!;
        }

        static void SetField(object target, string name, object? value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Missing field {name} on {target.GetType().Name}");
            field!.SetValue(target, value);
        }
    }
}
