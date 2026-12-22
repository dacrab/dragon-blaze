using System.Collections.Generic;
using UnityEngine;
using Core.Constants;
using Core.Events;

namespace Environment.Platforms
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class StickyPlatform : MonoBehaviour
    {
        readonly Dictionary<Transform, Transform?> riders = new();

        void OnEnable() => EventBus.Subscribe<PlayerRespawnEvent>(DetachAll);

        void OnDisable()
        {
            EventBus.Unsubscribe<PlayerRespawnEvent>(DetachAll);
            // Riders must not remain children of a platform that is being disabled or destroyed.
            DetachAll(default);
        }

        void OnTriggerEnter2D(Collider2D collision)
        {
            if (!collision.CompareTag(GameConstants.Tags.Player) || !HasUniformScale()) return;
            // Parent the rider to the platform so it inherits the platform's motion; remember where it came from.
            if (riders.TryAdd(collision.transform, collision.transform.parent))
                collision.transform.SetParent(transform, true);
        }

        void OnTriggerExit2D(Collider2D collision)
        {
            if (collision.CompareTag(GameConstants.Tags.Player)) Detach(collision.transform);
        }

        void Detach(Transform rider)
        {
            if (rider != null && riders.Remove(rider, out var originalParent))
                rider.SetParent(originalParent, true);
        }

        void DetachAll(PlayerRespawnEvent _)
        {
            foreach (var pair in riders)
                if (pair.Key != null) pair.Key.SetParent(pair.Value, true);
            riders.Clear();
        }

        // A rider parented under a scaled platform inherits that scale, distorting its collider and ground checks.
        // Only an identity scale is safe.
        bool HasUniformScale()
        {
            var s = transform.localScale;
            return Mathf.Approximately(s.x, 1f) && Mathf.Approximately(s.y, 1f) && Mathf.Approximately(s.z, 1f);
        }
    }
}
