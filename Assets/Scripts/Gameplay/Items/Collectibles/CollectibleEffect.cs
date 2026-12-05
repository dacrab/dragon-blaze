using UnityEngine;

namespace Gameplay.Items.Collectibles
{
    /// <summary>Extensible pickup behaviour. Add a subtype and an asset; no pickup code needs editing.</summary>
    public abstract class CollectibleEffect : ScriptableObject
    {
        /// <summary>False leaves the pickup in the world, e.g. a health pickup at full health.</summary>
        public abstract bool CanApply(GameObject collector);

        public abstract void Apply(GameObject collector);
    }
}
