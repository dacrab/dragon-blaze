using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Environment.Traps;

namespace DragonBlaze.Tests
{
    public sealed class FireTrapTests
    {
        [UnityTest]
        public IEnumerator StaleCancelledCycle_DoesNotResetNewCycle()
        {
            var controller = UnityEditor.AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                "Assets/Animation/Traps/FireTrap/FireTrap.controller");
            Assert.IsNotNull(controller, "FireTrap.controller missing");

            var trapGo = new GameObject("FireTrapTest") { active = false };
            var anim = trapGo.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;
            trapGo.AddComponent<SpriteRenderer>();
            var trap = trapGo.AddComponent<FireTrap>();
            SetField(trap, "activationDelay", 0.5f);
            SetField(trap, "activeTime", 5f);

            var player = new GameObject("Player") { tag = "Player" };
            var playerCollider = player.AddComponent<BoxCollider2D>();
            try
            {
                trapGo.SetActive(true);
                InvokeEnter(trap, playerCollider);
                Assert.IsTrue(GetBool(trap, "activating"), "first trigger should start a warning cycle");

                // Cancel cycle A and immediately start cycle B, like a rapid disable/re-enable.
                trapGo.SetActive(false);
                trapGo.SetActive(true);
                InvokeEnter(trap, playerCollider);
                Assert.IsTrue(GetBool(trap, "activating"), "new cycle should start");

                yield return new WaitForSecondsRealtime(0.15f);
                Assert.IsTrue(GetBool(trap, "activating"),
                    "cancelled cycle A must not clear cycle B's warning state when it resumes");

                float deadline = Time.realtimeSinceStartup + 2f;
                while (!GetBool(trap, "active") && Time.realtimeSinceStartup < deadline)
                    yield return null;
                Assert.IsTrue(GetBool(trap, "active"), "new cycle should still reach its active phase");
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(trapGo);
                Time.timeScale = 1f;
            }
        }

        static void InvokeEnter(FireTrap trap, Collider2D collision)
        {
            var method = typeof(FireTrap).GetMethod("OnTriggerEnter2D", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "FireTrap.OnTriggerEnter2D missing");
            method!.Invoke(trap, new object[] { collision });
        }

        static bool GetBool(object target, string name)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Missing field {name} on {target.GetType().Name}");
            return (bool)field!.GetValue(target)!;
        }

        static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Missing field {name} on {target.GetType().Name}");
            field!.SetValue(target, value);
        }
    }
}
