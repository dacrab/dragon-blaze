using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Core.Constants;
using Core.Events;
using Core.Services;
using Core.State;
using Gameplay.Characters.Enemies;

namespace DragonBlaze.Tests
{
    public class AnimationTests
    {
        [UnityTest]
        public IEnumerator PlayerController_RespawnLeavesDieState()
        {
            var controller = UnityEditor.AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(
                "Assets/Animation/Player/Player.controller");
            Assert.IsNotNull(controller, "Player.controller missing");

            var go = new GameObject("PlayerAnimTest");
            go.AddComponent<SpriteRenderer>();
            var anim = go.AddComponent<Animator>();
            anim.runtimeAnimatorController = controller;
            try
            {
                anim.SetBool("grounded", true);
                yield return null;
                Assert.IsTrue(anim.GetCurrentAnimatorStateInfo(0).IsName("Idle"), "grounded player should idle");
                anim.SetTrigger("die");
                yield return null;
                Assert.IsTrue(anim.GetCurrentAnimatorStateInfo(0).IsName("Die"), "die trigger should enter Die");

                anim.SetTrigger("respawn");
                yield return null;
                Assert.IsTrue(anim.GetCurrentAnimatorStateInfo(0).IsName("Idle"), "respawn trigger should return to Idle");
            }
            finally
            {
                Object.Destroy(go);
            }
        }

        [UnityTest]
        public IEnumerator Fireball_ExplosionDeactivatesAndReuseRestartsIdle()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Projectiles/Fireball.prefab");
            Assert.IsNotNull(prefab, "Fireball.prefab missing");

            var go = Object.Instantiate(prefab);
            try
            {
                go.transform.position = new Vector3(100f, 100f, 0f);
                go.SetActive(true);
                yield return null;
                var anim = go.GetComponent<Animator>();
                Assert.IsTrue(anim.GetCurrentAnimatorStateInfo(0).IsName("Fireball_Idle"), "fireball should start idle");

                anim.SetTrigger("explode");
                yield return new WaitForSeconds(0.55f);
                Assert.IsFalse(go.activeSelf, "explosion event should deactivate the fireball");

                go.transform.position = new Vector3(100f, 100f, 0f);
                go.SetActive(true);
                yield return null;
                Assert.IsTrue(anim.GetCurrentAnimatorStateInfo(0).IsName("Fireball_Idle"),
                    "pooled fireball should restart the idle animation");
            }
            finally
            {
                Object.Destroy(go);
            }
        }

        [UnityTest]
        public IEnumerator PlayerDeath_DelaysGameOverUntilDeathAnimationEnds()
        {
            var state = ServiceLocator.Get<IGameStateManager>();
            Assert.IsNotNull(state, "GameStateManager should be bootstrapped");
            state.ChangeState(GameState.Gameplay);
            try
            {
                EventBus.Raise(new PlayerDiedEvent());
                yield return new WaitForSecondsRealtime(0.25f);
                Assert.AreEqual(GameState.Gameplay, state.CurrentState, "GameOver should let the death animation play first");
                yield return new WaitForSecondsRealtime(1f);
                Assert.AreEqual(GameState.GameOver, state.CurrentState, "GameOver should arrive after the death animation");
            }
            finally
            {
                state.ChangeState(GameState.Gameplay);
            }
        }

        [UnityTest]
        public IEnumerator EnemyDie_DeactivatesAfterClip()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Enemy/MeleeEnemy.prefab");
            Assert.IsNotNull(prefab, "MeleeEnemy.prefab missing");
            Assert.IsNotNull(typeof(MeleeEnemy).GetMethod("DamagePlayer",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic),
                "MeleeAttack animation event DamagePlayer needs a receiver on MeleeEnemy");

            var go = Object.Instantiate(prefab);
            try
            {
                go.transform.position = new Vector3(80f, 80f, 0f);
                yield return null;
                var anim = go.GetComponent<Animator>();
                anim.SetTrigger("die");
                yield return new WaitForSeconds(0.8f);
                Assert.IsFalse(go.activeSelf, "enemy Die event should deactivate the corpse");
            }
            finally
            {
                Object.Destroy(go);
            }
        }
    }
}
