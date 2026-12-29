using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Core.Events;
using Environment.Platforms;
using Gameplay.Characters.Player;

namespace DragonBlaze.Tests
{
    public class GameplayFixesTests
    {
        static readonly FieldInfo CheckpointField = typeof(Player).GetField("checkpoint",
            BindingFlags.Instance | BindingFlags.NonPublic)!;

        [UnityTest]
        public IEnumerator PlayerRespawn_KeepsCheckpointAcrossDeaths_AndClearsVelocity()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player/Player.prefab");
            Assert.IsNotNull(prefab, "Player.prefab missing");
            var playerGo = Object.Instantiate(prefab);
            var player = playerGo.GetComponent<Player>();
            Assert.IsNotNull(player, "Player component missing on prefab");
            playerGo.transform.position = new Vector3(50f, 50f, 0f);
            try
            {
                yield return null;
                var checkpoint = new Vector3(30f, 10f, 0f);
                CheckpointField.SetValue(player, checkpoint);
                var rb = playerGo.GetComponent<Rigidbody2D>();
                rb.linearVelocity = new Vector2(4f, -6f);

                EventBus.Raise(new PlayerRespawnEvent());
                Assert.AreEqual(checkpoint, playerGo.transform.position, "Respawn should use the armed checkpoint");
                Assert.AreEqual(Vector2.zero, rb.linearVelocity, "Respawn must clear carried momentum");

                // A second death without touching another checkpoint must still return to the same spot,
                // not fall back to the level spawn.
                EventBus.Raise(new PlayerRespawnEvent());
                Assert.AreEqual(checkpoint, playerGo.transform.position,
                    "Checkpoint must remain armed for every later respawn in the level");
            }
            finally
            {
                Object.Destroy(playerGo);
            }
        }

        [UnityTest]
        public IEnumerator FallingPlatform_ResetsOnPlayerRespawn_AndSelfResolvesBody()
        {
            var go = new GameObject("FallingPlatformTest");
            go.transform.position = new Vector3(70f, 70f, 0f);
            var rb = go.AddComponent<Rigidbody2D>();
            go.AddComponent<BoxCollider2D>();
            var platform = go.AddComponent<FallingPlatform>();
            try
            {
                // rb is intentionally left unwired in this test; Awake must bind it from the GameObject.
                yield return null;
                var serialized = new UnityEditor.SerializedObject(platform);
                serialized.FindProperty("fallDelay").floatValue = 0.05f;
                serialized.FindProperty("destroyDelay").floatValue = 0.05f;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                typeof(FallingPlatform).GetField("falling", BindingFlags.Instance | BindingFlags.NonPublic)!
                    .SetValue(platform, true);

                float deadline = Time.realtimeSinceStartup + 2f;
                while (go.activeSelf && Time.realtimeSinceStartup < deadline) yield return null;
                Assert.IsFalse(go.activeSelf, "Platform should deactivate after falling");

                EventBus.Raise(new PlayerRespawnEvent());
                yield return null;
                Assert.IsTrue(go.activeSelf, "Falling platform must come back on respawn");
                Assert.AreEqual(new Vector3(70f, 70f, 0f), go.transform.position);
                Assert.AreEqual(RigidbodyType2D.Static, rb.bodyType, "Restored platform must be solid again");
            }
            finally
            {
                Object.Destroy(go);
            }
        }
    }
}
