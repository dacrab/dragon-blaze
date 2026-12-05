using UnityEngine;
using Core.Managers;
using Core.Services;

namespace Gameplay.Items.Collectibles
{
    [CreateAssetMenu(fileName = "CoinEffect", menuName = "DragonBlaze/Collectibles/Coin")]
    public sealed class CoinEffect : CollectibleEffect
    {
        [Min(1)] public int amount = 1;

        public override bool CanApply(GameObject collector) => true;

        public override void Apply(GameObject collector) =>
            ServiceLocator.Get<IGameManager>()?.AddCoins(amount);
    }
}
