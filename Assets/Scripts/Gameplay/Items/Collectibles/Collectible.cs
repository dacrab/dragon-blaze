using UnityEngine;
using Core.Constants;
using Core.GameFeel;
using Core.Managers;
using Core.Pooling;
using Core.Services;

namespace Gameplay.Items.Collectibles
{
    /// <summary>Pickup that delegates its behaviour to a `CollectibleEffect` asset.</summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class Collectible : MonoBehaviour
    {
        [SerializeField] CollectibleEffect effect;
        [SerializeField] AudioClip pickupSound;
        [SerializeField] ParticleSystem pickupEffect;

        void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag(GameConstants.Tags.Player)) return;
            if (effect == null || !effect.CanApply(other.gameObject)) return;

            effect.Apply(other.gameObject);
            ServiceLocator.Get<IAudioManager>()?.PlaySound(pickupSound);
            VfxPool.Spawn(pickupEffect?.gameObject, transform.position, Quaternion.identity);
            GameFeel.CoinSparkle(transform.position);
            gameObject.SetActive(false);
        }
    }
}
