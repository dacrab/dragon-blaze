using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Core.Events;
using Gameplay.Combat;
using Gameplay.Items.Collectibles;

namespace DragonBlaze.Tests
{
    public class HealthTests
    {
        GameObject go = null!;
        Health health = null!;

        [SetUp]
        public void Setup()
        {
            go = new GameObject("TestEntity");
            go.AddComponent<SpriteRenderer>();
            go.AddComponent<Animator>();
            health = go.AddComponent<Health>();
        }

        [TearDown]
        public void Teardown() => Object.DestroyImmediate(go);

        static FieldInfo FieldOf<T>(string name) =>
            typeof(T).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new System.MissingFieldException(typeof(T).Name, name);

        static void SetField<T>(T target, string name, object value) => FieldOf<T>(name).SetValue(target, value);

        static TValue GetField<T, TValue>(T target, string name) => (TValue)FieldOf<T>(name).GetValue(target)!;

        [Test]
        public void Health_StartsAtMax()
        {
            Assert.AreEqual(health.MaxHealth, health.CurrentHealth);
            Assert.IsTrue(health.IsAlive);
        }

        [Test]
        public void TakeDamage_ReducesHealth()
        {
            health.TakeDamage(30f);
            Assert.AreEqual(health.MaxHealth - 30f, health.CurrentHealth);
        }

        [Test]
        public void TakeDamage_IgnoresNonPositiveAmount()
        {
            health.TakeDamage(0f);
            health.TakeDamage(-10f);
            Assert.AreEqual(health.MaxHealth, health.CurrentHealth);
            Assert.IsTrue(health.IsAlive);
        }

        [Test]
        public void TakeDamage_ClampsToZero()
        {
            health.TakeDamage(9999f);
            Assert.AreEqual(0f, health.CurrentHealth);
            Assert.IsFalse(health.IsAlive);
        }

        [Test]
        public void Heal_RestoresHealth()
        {
            health.TakeDamage(50f);
            health.Heal(25f);
            Assert.AreEqual(health.MaxHealth - 25f, health.CurrentHealth);
        }

        [Test]
        public void Heal_ClampsToMax()
        {
            health.TakeDamage(10f);
            health.Heal(9999f);
            Assert.AreEqual(health.MaxHealth, health.CurrentHealth);
        }

        [Test]
        public void Heal_DoesNotReviveDeadEntity()
        {
            health.TakeDamage(9999f);
            health.Heal(50f);
            Assert.AreEqual(0f, health.CurrentHealth);
            Assert.IsFalse(health.IsAlive);
        }

        [TestCase(0f, 5)]
        [TestCase(1f, 0)]
        [TestCase(0f, 0)]
        [TestCase(-1f, 5)]
        public void TakeDamage_WithoutIFrames_SkipsInvulnerabilityAndFlash(float duration, int flashes)
        {
            SetField(health, "iFramesDuration", duration);
            SetField(health, "flashCount", flashes);
            var renderer = go.GetComponent<SpriteRenderer>();

            health.TakeDamage(10f);

            Assert.AreEqual(health.MaxHealth - 10f, health.CurrentHealth);
            Assert.IsFalse(GetField<Health, bool>(health, "invulnerable"));
            Assert.AreEqual(Color.white, renderer.color);

            health.TakeDamage(10f);
            Assert.AreEqual(health.MaxHealth - 20f, health.CurrentHealth);
        }

        [UnityTest]
        public IEnumerator Respawn_CancelsOldIFrames_AndNewHitKeepsOwnership()
        {
            var player = new GameObject("Player") { tag = "Player" };
            try
            {
                var renderer = player.AddComponent<SpriteRenderer>();
                player.AddComponent<Animator>();
                player.AddComponent<BoxCollider2D>();
                var playerHealth = player.AddComponent<Health>();
                SetField(playerHealth, "iFramesDuration", 0.2f);
                SetField(playerHealth, "flashCount", 4);

                playerHealth.TakeDamage(10f);
                Assert.IsTrue(GetField<Health, bool>(playerHealth, "invulnerable"));

                yield return new WaitForSecondsRealtime(0.03f);
                EventBus.Raise(new PlayerRespawnEvent());

                Assert.AreEqual(playerHealth.MaxHealth, playerHealth.CurrentHealth);
                Assert.IsFalse(GetField<Health, bool>(playerHealth, "invulnerable"));
                Assert.AreEqual(Color.white, renderer.color);

                playerHealth.TakeDamage(20f);
                var cts = GetField<Health, System.Threading.CancellationTokenSource?>(playerHealth, "iframesCts");
                Assert.IsNotNull(cts);

                // Past the point where the canceled old loop's finally would run, but inside the new hit's window.
                yield return new WaitForSecondsRealtime(0.05f);
                Assert.IsTrue(GetField<Health, bool>(playerHealth, "invulnerable"),
                    "canceled old i-frames must not clear the newer hit's invulnerability");
                Assert.AreSame(cts, GetField<Health, System.Threading.CancellationTokenSource?>(playerHealth, "iframesCts"));

                // The flash runs one await per frame, so a fixed realtime slice is not enough on slow editor frames.
                float iframeDeadline = Time.realtimeSinceStartup + 3f;
                while (GetField<Health, bool>(playerHealth, "invulnerable") && Time.realtimeSinceStartup < iframeDeadline)
                    yield return null;
                Assert.IsFalse(GetField<Health, bool>(playerHealth, "invulnerable"));
                Assert.AreEqual(Color.white, renderer.color);
                Assert.IsNull(GetField<Health, System.Threading.CancellationTokenSource?>(playerHealth, "iframesCts"));
            }
            finally
            {
                Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void HealthEffect_OnlyAppliesWhenDamaged()
        {
            health.TakeDamage(10f);
            var effect = ScriptableObject.CreateInstance<HealthEffect>();
            effect.amount = 5f;
            float before = health.CurrentHealth;

            Assert.IsTrue(effect.CanApply(go));
            effect.Apply(go);
            Assert.AreEqual(before + 5f, health.CurrentHealth, 0.0001f);

            effect.amount = health.MaxHealth;
            effect.Apply(go);
            Assert.IsFalse(effect.CanApply(go));
            Assert.AreEqual(health.MaxHealth, health.CurrentHealth, 0.0001f);
            Object.DestroyImmediate(effect);
        }
    }
}
