using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Core.Pooling;

namespace DragonBlaze.Tests
{
    public class VfxPoolTests
    {
        static readonly string[] CleanedPrefabPaths =
        {
            "Assets/JMO Assets/Cartoon FX (legacy)/CFX2 Prefabs/Pickup Items/CFX2_PickupStar.prefab",
            "Assets/JMO Assets/Cartoon FX (legacy)/CFX2 Prefabs/Pickup Items/CFX2_PickupHeart.prefab",
            "Assets/JMO Assets/Cartoon FX (legacy)/CFX3 Prefabs/Magic Misc/CFX3_MagicAura_D_Runic.prefab",
        };

        [Test]
        public void Prefabs_HaveNoLegacyAutoDestruct()
        {
            foreach (var path in CleanedPrefabPaths)
            {
                var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(prefab, $"Prefab missing: {path}");
                var hasLegacy = prefab.GetComponentsInChildren<MonoBehaviour>(true)
                    .Any(mb => mb != null && mb.GetType().Name == "CFX_AutoDestructShuriken");
                Assert.IsFalse(hasLegacy, $"Prefab still contains CFX_AutoDestructShuriken: {path}");
                foreach (var ps in prefab.GetComponentsInChildren<ParticleSystem>(true))
                    Assert.AreEqual(ParticleSystemStopAction.None, ps.main.stopAction, $"Unexpected stopAction in {path}");
            }
        }

        [UnityTest]
        public IEnumerator Spawn_CleanPrefab_IsRecycledAndReused()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(CleanedPrefabPaths[0]);
            Assert.IsNotNull(prefab, "Pickup star prefab missing");

            // Use a dedicated inactive source so the pool is isolated from VFX spawned by other tests.
            var source = Object.Instantiate(prefab);
            source.name = "VfxPoolTestSource";
            source.SetActive(false);
            try
            {
                var spawned = VfxPool.Spawn(source, Vector3.zero, Quaternion.identity);
                yield return null;
                Assert.IsNotNull(spawned);
                var instance = spawned!;

                yield return new WaitForSeconds(2f);
                Assert.IsTrue(instance != null, "Pooled VFX was destroyed");
                Assert.IsFalse(instance!.activeSelf, "Finished pooled VFX was not recycled");

                var again = VfxPool.Spawn(source, Vector3.zero, Quaternion.identity);
                Assert.AreSame(instance, again, "Pool did not reuse the recycled instance");
            }
            finally
            {
                Object.Destroy(source);
            }
        }
    }
}
