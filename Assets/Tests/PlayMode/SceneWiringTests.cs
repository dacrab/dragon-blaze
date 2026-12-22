using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Core.Input;
using Environment.Interactables;
using Environment.Rooms;
using Gameplay.Characters.Player;
using Gameplay.Combat;
using Unity.Cinemachine;
using UI.HUD;
using UI.Managers;

namespace DragonBlaze.Tests
{
    public class SceneWiringTests
    {
        [UnityTest]
        public IEnumerator Level1_HasHazardsAndExit()
        {
            yield return LoadScene("Level1");

            Assert.GreaterOrEqual(Object.FindObjectsByType<ContactDamage>(FindObjectsSortMode.None).Length, 2,
                "Level1 spike objects lost their damage component");
            var exits = Object.FindObjectsByType<LevelExit>(FindObjectsSortMode.None);
            Assert.GreaterOrEqual(exits.Length, 1, "Level1 exit stone lost its script");
            foreach (var exit in exits)
            {
                var serializedExit = new UnityEditor.SerializedObject(exit);
                Assert.IsNotNull(serializedExit.FindProperty("interactParticleSystemPrefab").objectReferenceValue,
                    $"{exit.name} has no interaction particle prefab");
                Assert.IsTrue(exit.GetComponents<Collider2D>().Any(c => c.isTrigger),
                    $"{exit.name} needs a trigger collider for interaction");
            }
        }

        [UnityTest]
        public IEnumerator MainMenu_VolumeSlidersBindAudioChannels()
        {
            yield return LoadScene("MainMenu");

            var sliders = Object.FindObjectsByType<VolumeSlider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.AreEqual(2, sliders.Length, "Main menu music and sound sliders need VolumeSlider components");
            foreach (var slider in sliders)
            {
                Assert.IsNotNull(slider.GetComponent<Slider>(), $"{slider.name} lost its Slider");
                var channel = new UnityEditor.SerializedObject(slider).FindProperty("channel").enumValueIndex;
                if (slider.name == "MusicSlider")
                    Assert.AreEqual((int)VolumeSlider.Channel.Music, channel);
                else if (slider.name == "SoundSlider")
                    Assert.AreEqual((int)VolumeSlider.Channel.Sound, channel);
            }
        }

        [UnityTest]
        public IEnumerator MainMenu_OptionsAndControlsPanelsNavigate()
        {
            yield return LoadScene("MainMenu");

            var transforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var main = transforms.First(t => t.name == "MainMenuPanel");
            var options = transforms.First(t => t.name == "OptionsPanel");
            var controls = transforms.First(t => t.name == "ControlsPanel");
            Assert.IsFalse(options.gameObject.activeSelf);
            Assert.IsFalse(controls.gameObject.activeSelf);

            main.GetComponentsInChildren<Button>(true).First(b => b.name == "OptionsButton").onClick.Invoke();
            Assert.IsTrue(options.gameObject.activeSelf);

            var controlsButton = options.GetComponentsInChildren<Button>(true).First(b => b.name == "ControlsButton");
            controlsButton.onClick.Invoke();
            Assert.IsTrue(controls.gameObject.activeSelf);
            Assert.IsFalse(options.gameObject.activeSelf);

            var rebind = controls.GetComponentsInChildren<RebindButton>(true).First();
            Assert.AreEqual("JUMP: Space", rebind.GetComponentInChildren<TMPro.TMP_Text>(true).text);
            var pauseRebind = controls.GetComponentsInChildren<RebindButton>(true).First(r => r.name == "RebindPause");
            Assert.AreEqual("PAUSE: Esc", pauseRebind.GetComponentInChildren<TMPro.TMP_Text>(true).text);

            var back = controls.GetComponentsInChildren<Button>(true).First(b => b.name == "ControlsBackButton");
            back.onClick.Invoke();
            Assert.IsTrue(options.gameObject.activeSelf);
            Assert.IsFalse(controls.gameObject.activeSelf);

            var display = options.GetComponentsInChildren<DisplayOptionButton>(true).First();
            Assert.IsNotEmpty(display.GetComponentInChildren<TMPro.TMP_Text>(true).text);
        }

        [UnityTest]
        public IEnumerator PlayerPrefab_HasAudioAndVfxWiring()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/Player.prefab");
            Assert.IsNotNull(prefab, "Player.prefab missing");

            var player = prefab.GetComponentsInChildren<MonoBehaviour>(true)
                .FirstOrDefault(mb => mb != null && mb.GetType().Name == "Player");
            Assert.IsNotNull(player, "Player component missing");
            var serialized = new UnityEditor.SerializedObject(player);
            foreach (var field in new[]
                     {
                         "fireballSound", "checkpointSound", "jumpSound", "dashSound",
                         "wallSlideParticles", "jumpVfx", "dashVfx", "deathVfx",
                     })
                Assert.IsNotNull(serialized.FindProperty(field).objectReferenceValue,
                    $"Player.{field} is not wired");

            foreach (var health in prefab.GetComponentsInChildren<Health>(true))
            {
                var serializedHealth = new UnityEditor.SerializedObject(health);
                foreach (var field in new[] { "hurtSound", "deathSound", "hitParticles", "deathParticles" })
                    Assert.IsNotNull(serializedHealth.FindProperty(field).objectReferenceValue,
                        $"Player {field} is not wired");
            }
            var playerCollider = prefab.GetComponent<BoxCollider2D>();
            Assert.IsNotNull(playerCollider, "Player collider missing");
            Assert.IsNotNull(playerCollider!.sharedMaterial, "Player collider needs the zero-friction material to climb steps");
            Assert.AreEqual(0f, playerCollider.sharedMaterial.friction);
            yield break;
        }

        [UnityTest]
        public IEnumerator Level2_HasDoorsWiredToRooms()
        {
            yield return LoadScene("Level2");

            var doors = Object.FindObjectsByType<Door>(FindObjectsSortMode.None);
            Assert.Greater(doors.Length, 0, "Level2 has no doors");

            foreach (var door in doors)
            {
                var serialized = new UnityEditor.SerializedObject(door);
                Assert.IsNotNull(serialized.FindProperty("room").objectReferenceValue,
                    $"{door.name} has no room reference");
            }
        }

        [UnityTest]
        public IEnumerator CorePrefab_HasLoadingScreenAndVolumeControls()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Prefabs/Core/Core.prefab");
            Assert.IsNotNull(prefab, "Core.prefab missing");

            var ui = prefab.GetComponentInChildren<UIManager>(true);
            Assert.IsNotNull(ui, "Core.prefab has no UIManager");
            var serialized = new UnityEditor.SerializedObject(ui);
            Assert.IsNotNull(serialized.FindProperty("loadingScreen").objectReferenceValue,
                "loadingScreen is not wired in Core.prefab");
            Assert.IsNotNull(serialized.FindProperty("loadingImage").objectReferenceValue,
                "loadingImage is not wired in Core.prefab");
            Assert.AreEqual(2, prefab.GetComponentsInChildren<VolumeSlider>(true).Length,
                "Music and Sound sliders need VolumeSlider components");
            Assert.IsTrue(prefab.GetComponentsInChildren<Button>(true)
                    .Any(button => button.GetComponent<UiButtonSound>() != null),
                "UI buttons need the configured UiButtonSound component");
            yield break;
        }

        [UnityTest]
        public IEnumerator ElevatorPrefab_MovesItsPlatform()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Sprites/Pixel Art Platformer - Village Props/Prefab/PF Village Props - Elevator.prefab");
            Assert.IsNotNull(prefab, "elevator prefab missing");

            var instance = Object.Instantiate(prefab);
            try
            {
                var platform = instance.transform.Find("Platform");
                Assert.IsNotNull(platform, "elevator has no Platform child");

                yield return new WaitForSeconds(0.2f);
                float startY = platform.localPosition.y;
                // The elevator waits `waitTime` (default 1s) before moving, so sample past that with margin
                // instead of racing the boundary.
                yield return new WaitForSeconds(2f);

                Assert.AreNotEqual(startY, platform.localPosition.y, "elevator platform never moved");
            }
            finally
            {
                Object.Destroy(instance);
            }
        }

        [UnityTest]
        public IEnumerator Levels_UseBiomeMatchedBackgrounds()
        {
            var expected = new Dictionary<string, string>
            {
                { "Level1", "1_Mountain" },
                { "Level2", "2_Desert" },
                { "Level3", "4_Snow" },
                { "Level4", "3_Graveyard" },
            };
            var biomes = new Dictionary<string, string>
            {
                { "Level1", "Mountain" },
                { "Level2", "Desert" },
                { "Level3", "Snow" },
                { "Level4", "Graveyard" },
            };
            foreach (var kv in expected)
            {
                yield return LoadScene(kv.Key);
                var backgrounds = Object.FindObjectsByType<Image>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .Where(i => i.sprite != null && UnityEditor.AssetDatabase.GetAssetPath(i.sprite).Contains("/FullBG/")).ToArray();
                Assert.IsNotEmpty(backgrounds, $"{kv.Key} has no FullBG background image");
                Assert.AreEqual(kv.Value, backgrounds[0].sprite.name, $"{kv.Key} UI background does not match its biome");
                var bgRoot = GameObject.Find("Environment")?.transform.Find("Background");
                Assert.IsNotNull(bgRoot, $"{kv.Key} has no Environment/Background");
                var layers = bgRoot.Cast<Transform>()
                    .Select(t => (t, sr: t.GetComponent<SpriteRenderer>()))
                    .Where(x => x.t.gameObject.activeSelf && x.sr != null && x.sr.sprite != null)
                    .ToArray();
                Assert.IsNotEmpty(layers, $"{kv.Key} has no active parallax background layers");
                foreach (var (layer, sr) in layers)
                {
                    var spritePath = UnityEditor.AssetDatabase.GetAssetPath(sr.sprite);
                    StringAssert.Contains($"/Backgrounds/{biomes[kv.Key]}/", spritePath, $"{kv.Key}: {layer.name} is not a {biomes[kv.Key]} background");
                    Assert.IsNotNull(sr.sharedMaterial, $"{kv.Key}: {layer.name} has no material");
                    Assert.AreEqual("Sprites/Default", sr.sharedMaterial.shader.name, $"{kv.Key}: {layer.name} must use the default sprite shader");
                }
                foreach (var sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    Assert.IsNotNull(sr.sprite, $"{kv.Key}: {sr.name} has no sprite");
            }
        }

        [UnityTest]
        public IEnumerator NpcPrefabs_HaveWiredLayers()
        {
            foreach (var npc in new[] { "Wraith", "Lumina", "Emberon" })
            {
                var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/NPC/{npc}.prefab");
                Assert.IsNotNull(prefab, $"{npc}.prefab missing");
                foreach (var sr in prefab.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    Assert.IsNotNull(sr.sprite, $"{npc}: {sr.name} has no sprite");
                    if (sr.name == "InteractPrompt") continue;
                    StringAssert.Contains($"/HD/NPC/{npc}_{sr.name}.png", UnityEditor.AssetDatabase.GetAssetPath(sr.sprite),
                        $"{npc}: {sr.name} should use its HD NPC sprite");
                }
            }
            yield break;
        }

        [UnityTest]
        public IEnumerator Levels_CameraFollowsPlayer()
        {
            foreach (var sceneName in new[] { "Level1", "Level2", "Level3", "Level4" })
            {
                yield return LoadScene(sceneName);
                yield return null;

                var player = Object.FindFirstObjectByType<Player>();
                var brain = Object.FindFirstObjectByType<CinemachineBrain>();
                var camera = Camera.main;
                Assert.IsNotNull(player, $"{sceneName}: player missing");
                Assert.IsNotNull(brain, $"{sceneName}: CinemachineBrain missing");
                Assert.IsNotNull(camera, $"{sceneName}: main camera missing");

                var vcam = brain.ActiveVirtualCamera as CinemachineCamera;
                Assert.IsNotNull(vcam, $"{sceneName}: no active modern Cinemachine camera");
                Assert.IsNotNull(vcam.GetComponent<CinemachinePositionComposer>(), $"{sceneName}: camera has no PositionComposer");
                Assert.AreSame(player.transform, vcam.Follow, $"{sceneName}: camera is not following the player");

                var rb = player.GetComponent<Rigidbody2D>();
                float startCamX = camera.transform.position.x;
                rb.position += new Vector2(12f, 0f);
                float deadline = Time.realtimeSinceStartup + 2f;
                while (Time.realtimeSinceStartup < deadline && camera.transform.position.x < startCamX + 5f)
                    yield return null;
                Assert.Greater(camera.transform.position.x, startCamX + 5f,
                    $"{sceneName}: camera did not move with the player");
            }
        }

        [UnityTest]
        public IEnumerator Credits_InteractReturnsToMainMenu()
        {
            yield return LoadScene("Credits");
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
                float deadline = Time.realtimeSinceStartup + 5f;
                while (SceneManager.GetActiveScene().name != "MainMenu" && Time.realtimeSinceStartup < deadline)
                    yield return null;
                Assert.AreEqual("MainMenu", SceneManager.GetActiveScene().name,
                    "Pressing E on the credits screen must return to the main menu");
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputReader.Instance?.EnableUIInput();
            }
        }

        private static IEnumerator LoadScene(string sceneName)
        {
            var load = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
            while (load != null && !load.isDone) yield return null;
            yield return null;
        }
    }
}
