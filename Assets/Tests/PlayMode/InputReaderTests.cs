using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using Core.Input;

namespace DragonBlaze.Tests
{
    public class InputReaderTests
    {
        [Test]
        public void Instance_ResolvesFromResources()
        {
            var reader = InputReader.Instance;
            Assert.IsNotNull(reader, "Resources/InputReader.asset is missing or failed to import.");
            Assert.IsTrue(reader!.HasActionMaps, "InputReader loaded but its InputActions asset did not resolve.");
        }

        [Test]
        public void EnableGameplayInput_DoesNotThrow()
        {
            var reader = InputReader.Instance;
            if (reader == null) Assert.Ignore("InputReader asset missing.");
            Assert.DoesNotThrow(reader!.EnableGameplayInput); // null-checked above; Assert.Ignore ends the test
            Assert.DoesNotThrow(reader!.EnableUIInput);
        }

        [UnityTest]
        public IEnumerator GameplayMap_FiresKeyboardBindings()
        {
            var reader = InputReader.Instance;
            if (reader == null) Assert.Ignore("InputReader asset missing.");
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var received = new List<string>();
            reader!.MoveEvent += x => received.Add("move:" + x);
            reader.JumpEvent += () => received.Add("jump");
            reader.DashEvent += () => received.Add("dash");
            reader.AttackEvent += () => received.Add("attack");
            reader.EnableGameplayInput();
            yield return null;

            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
            yield return new WaitForSecondsRealtime(0.1f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.J));
            yield return new WaitForSecondsRealtime(0.1f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftShift));
            yield return new WaitForSecondsRealtime(0.1f);

            Assert.Contains("jump", received);
            Assert.Contains("move:1", received);
            Assert.Contains("attack", received);
            Assert.Contains("dash", received);

            reader.EnableUIInput();
            InputSystem.RemoveDevice(keyboard);
        }

        [UnityTest]
        public IEnumerator EnsureBound_RepeatedCalls_DoNotDuplicateEvents()
        {
            var reader = InputReader.Instance;
            if (reader == null) Assert.Ignore("InputReader asset missing.");
            int jumps = 0;
            void OnJump() => jumps++;
            reader!.JumpEvent += OnJump;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                for (int i = 0; i < 3; i++)
                {
                    _ = reader.FindAction("Jump");
                    _ = InputReader.Instance;
                    reader.EnableGameplayInput();
                }
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
                yield return new WaitForSecondsRealtime(0.1f);
                Assert.AreEqual(1, jumps, "Repeated binding should not duplicate event subscriptions.");
            }
            finally
            {
                reader.JumpEvent -= OnJump;
                reader.EnableGameplayInput();
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [UnityTest]
        public IEnumerator FindAction_ReResolvesCachedActionsWhenAssetChanges()
        {
            var reader = InputReader.Instance;
            if (reader == null) Assert.Ignore("InputReader asset missing.");
            var field = typeof(InputReader).GetField("inputActions", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "Serialized inputActions field must remain for asset references.");
            var originalAsset = (InputActionAsset)field!.GetValue(reader);
            var originalJump = reader!.FindAction("Jump");
            Assert.IsNotNull(originalJump);
            Assert.AreSame(originalJump, reader.FindAction("Jump"), "Known actions should be cached.");

            var replacement = Object.Instantiate(originalAsset);
            var keyboard = InputSystem.AddDevice<Keyboard>();
            int jumps = 0;
            void OnJump() => jumps++;
            reader.JumpEvent += OnJump;
            try
            {
                field.SetValue(reader, replacement);
                var resolved = reader.FindAction("Jump");
                Assert.IsNotNull(resolved);
                Assert.AreNotSame(originalJump, resolved, "Changed asset should re-resolve cached actions.");
                Assert.AreSame(resolved, reader.FindAction("Jump"), "Re-resolved actions should be cached.");

                reader.EnableGameplayInput();
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
                yield return new WaitForSecondsRealtime(0.1f);
                Assert.AreEqual(1, jumps, "Events should bind to the re-resolved action map.");
            }
            finally
            {
                reader.JumpEvent -= OnJump;
                field.SetValue(reader, originalAsset);
                reader.EnableGameplayInput();
                InputSystem.RemoveDevice(keyboard);
                Object.DestroyImmediate(replacement);
            }

            Assert.AreSame(originalJump, reader.FindAction("Jump"), "Restoring the asset should restore its cached actions.");
        }

        [UnityTest]
        public IEnumerator UIInteract_FiresInMenuMode()
        {
            var reader = InputReader.Instance;
            if (reader == null) Assert.Ignore("InputReader asset missing.");
            int interactions = 0;
            void OnInteract() => interactions++;
            reader!.InteractEvent += OnInteract;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                reader.EnableUIInput();
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                yield return new WaitForSecondsRealtime(0.1f);
                Assert.AreEqual(1, interactions, "E should fire Interact once in menu mode");
            }
            finally
            {
                reader.InteractEvent -= OnInteract;
                reader.EnableGameplayInput();
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [UnityTest]
        public IEnumerator RebindButton_ChangesKeyAndPersists()
        {
            var menu = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("MainMenu", UnityEngine.SceneManagement.LoadSceneMode.Single);
            while (menu != null && !menu.isDone) yield return null;
            yield return null;

            var reader = InputReader.Instance;
            var controls = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .First(t => t.name == "ControlsPanel");
            controls.gameObject.SetActive(true);
            yield return null;
            var rebind = controls.GetComponentsInChildren<UI.HUD.RebindButton>(true).First(r => r.name == "RebindJump");
            var action = reader!.FindAction("Jump");
            Assert.IsNotNull(action);
            string before = action!.bindings[0].effectivePath;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            yield return null;
            rebind.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.K));
            yield return WaitForOrTimeout(() => action.bindings[0].effectivePath == "<Keyboard>/k", 3f);
            string after = action.bindings[0].effectivePath;
            bool saved = PlayerPrefs.GetString("input.bindings", string.Empty).Contains("k");
            InputSystem.RemoveDevice(keyboard);
            PlayerPrefs.DeleteKey("input.bindings");
            PlayerPrefs.Save();
            action.RemoveBindingOverride(0);

            Assert.AreNotEqual(before, after, "Rebind did not change the binding");
            Assert.AreEqual("<Keyboard>/k", after);
            Assert.IsTrue(saved, "Override was not saved");
        }

        [UnityTest]
        public IEnumerator RebindButton_WorksWhenGameplayMapEnabled()
        {
            var menu = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("MainMenu", UnityEngine.SceneManagement.LoadSceneMode.Single);
            while (menu != null && !menu.isDone) yield return null;
            yield return null;

            var reader = InputReader.Instance;
            var controls = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .First(t => t.name == "ControlsPanel");
            controls.gameObject.SetActive(true);
            yield return null;
            var rebind = controls.GetComponentsInChildren<UI.HUD.RebindButton>(true).First(r => r.name == "RebindJump");
            var action = reader!.FindAction("Jump");
            // Pause screen keeps the Gameplay map enabled so Esc can resume; rebinding must still work.
            reader.EnableGameplayInput();
            yield return null;
            string before = action!.bindings[0].effectivePath;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            yield return null;
            rebind.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.L));
            yield return WaitForOrTimeout(() => action.bindings[0].effectivePath == "<Keyboard>/l", 3f);
            string after = action.bindings[0].effectivePath;
            InputSystem.RemoveDevice(keyboard);
            PlayerPrefs.DeleteKey("input.bindings");
            PlayerPrefs.Save();
            action.RemoveBindingOverride(0);

            Assert.AreNotEqual(before, after, "Rebind while map enabled did nothing");
            Assert.AreEqual("<Keyboard>/l", after);
        }

        [UnityTest]
        public IEnumerator Level1_KeyboardMovesAndJumpsPlayer()
        {
            PlayerPrefs.DeleteKey("input.bindings");
            var load = UnityEngine.SceneManagement.SceneManager.LoadSceneAsync("Level1",
                UnityEngine.SceneManagement.LoadSceneMode.Single);
            while (load != null && !load.isDone) yield return null;
            yield return null;
            var player = Object.FindFirstObjectByType<Gameplay.Characters.Player.Player>();
            Assert.IsNotNull(player, "Player missing in Level1");
            var rb = player.GetComponent<Rigidbody2D>();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            yield return new WaitForSeconds(0.2f);

            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
            yield return WaitForFixed(() => rb.linearVelocity.x > 0.5f, 2f);
            Assert.Greater(rb.linearVelocity.x, 0.5f, "D key did not move the player");

            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Space));
            yield return WaitForFixed(() => rb.linearVelocity.y > 0.1f, 2f);
            Assert.Greater(rb.linearVelocity.y, 0.1f, "Space did not jump");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
            InputSystem.RemoveDevice(keyboard);
        }

        static IEnumerator WaitForOrTimeout(System.Func<bool> condition, float timeout)
        {
            float deadline = Time.realtimeSinceStartup + timeout;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
        }

        static IEnumerator WaitForFixed(System.Func<bool> condition, float timeout)
        {
            float deadline = Time.realtimeSinceStartup + timeout;
            while (!condition() && Time.realtimeSinceStartup < deadline) yield return new WaitForFixedUpdate();
        }
    }
}
