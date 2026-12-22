using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using Core.Constants;
using Environment.Interactables;
using Gameplay.Combat;

namespace DragonBlaze.Tests
{
    public sealed class ProjectileOwnerTests
    {
        [Test]
        public void ResolveOwner_IgnoresUntaggedContainerWithScript()
        {
            var container = new GameObject("SceneContainer");
            container.AddComponent<LevelExit>();
            var projectileGo = new GameObject("Projectile");
            projectileGo.AddComponent<BoxCollider2D>();
            projectileGo.transform.SetParent(container.transform, false);
            try
            {
                var projectile = projectileGo.AddComponent<ProjectileBase>();
                Assert.AreSame(projectileGo.transform, GetOwner(projectile),
                    "an arbitrary container MonoBehaviour must not become the projectile owner");
            }
            finally
            {
                Object.DestroyImmediate(container);
            }
        }

        [Test]
        public void ResolveOwner_FindsTaggedActorRoot()
        {
            var actor = new GameObject("EnemyActor") { tag = GameConstants.Tags.Enemy };
            var holder = new GameObject("Fireballs");
            holder.transform.SetParent(actor.transform, false);
            var projectileGo = new GameObject("Projectile");
            projectileGo.AddComponent<BoxCollider2D>();
            projectileGo.transform.SetParent(holder.transform, false);
            try
            {
                var projectile = projectileGo.AddComponent<ProjectileBase>();
                Assert.AreSame(actor.transform, GetOwner(projectile),
                    "projectile should resolve to its actor root, not the plain holder");
            }
            finally
            {
                Object.DestroyImmediate(actor);
            }
        }

        static Transform GetOwner(ProjectileBase projectile)
        {
            var field = typeof(ProjectileBase).GetField("owner", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "ProjectileBase.owner missing");
            return (Transform)field!.GetValue(projectile)!;
        }
    }
}
