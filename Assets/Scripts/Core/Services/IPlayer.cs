using UnityEngine;

namespace Core.Services
{
    /// <summary>Contract implemented by the scene Player component.</summary>
    public interface IPlayer
    {
        Transform Transform { get; }
        float Damage { get; }
        bool HasCheckpoint();
        void AddModifier(PlayerStat stat, float factor, float duration);
    }
}
