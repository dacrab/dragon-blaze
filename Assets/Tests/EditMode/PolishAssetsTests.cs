using NUnit.Framework;
using UnityEngine;
using Core.GameFeel;

namespace DragonBlaze.Tests
{
    public class PolishAssetsTests
    {
        [Test]
        public void PostFxShader_IsPresentAndSupported()
        {
            var shader = UnityEditor.AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shaders/PostFx.shader");
            Assert.IsNotNull(shader, "PostFx shader missing");
            Assert.IsTrue(shader.isSupported, "PostFx shader is not supported on this platform");
            Assert.AreEqual(4, shader.passCount, "PostFx shader should have bright, blur H, blur V and composite passes");
        }

        [Test]
        public void GameFeelConfig_HasAllVfxPrefabs()
        {
            var cfg = UnityEditor.AssetDatabase.LoadAssetAtPath<GameFeelConfig>("Assets/Resources/GameFeelConfig.asset");
            Assert.IsNotNull(cfg, "GameFeelConfig asset missing from Resources");
            foreach (var prefab in new[] { cfg.landDust, cfg.runDust, cfg.hitSpark, cfg.deathBurst, cfg.coinSparkle, cfg.checkpointPulse })
            {
                Assert.IsNotNull(prefab, "GameFeelConfig has an unassigned VFX prefab");
                Assert.IsNotNull(prefab.GetComponent<ParticleSystem>(), prefab.name + " needs a root ParticleSystem for VfxPool pooling");
            }
        }

        [Test]
        public void SquashStretch_PreservesFacingSignAndSquashesXy()
        {
            var go = new GameObject("SquashTarget");
            go.transform.localScale = new Vector3(-2f, 2f, 1f);
            var squash = go.AddComponent<SquashStretch>();
            squash.Kick(1.25f, 0.75f, 0.18f);
            var s = go.transform.localScale;
            Assert.Less(s.x, 0f, "squash must keep the sprite's facing sign");
            Assert.AreEqual(2f * 1.25f, Mathf.Abs(s.x), 0.001f);
            Assert.AreEqual(2f * 0.75f, s.y, 0.001f);
            Object.DestroyImmediate(go);
        }
    }
}
