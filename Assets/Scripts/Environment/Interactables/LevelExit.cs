using UnityEngine;
using Core.Constants;
using Core.Events;
using Core.Input;
using Core.Pooling;
using Core.Services;
using Core.State;
using Gameplay.Combat;

namespace Environment.Interactables
{
    /// <summary>End-of-level stone: interacting with it completes the level and loads the next one.</summary>
    public sealed class LevelExit : MonoBehaviour
    {
        [SerializeField] SpriteRenderer? indicatorSprite;
        [SerializeField] GameObject? interactParticleSystemPrefab;
        [Tooltip("Optional boss that must be defeated before the exit becomes usable.")]
        [SerializeField] Health? boss;

        InputReader? inputReader;
        bool playerInTrigger, used;

        bool BossDefeated => boss == null || !boss.IsAlive;

        // Awake, not Start: trigger callbacks can run before Start, and Start would then hide the indicator
        // while the player is already standing on the exit.
        void Awake() => SetIndicator(playerInTrigger);

        void OnEnable()
        {
            inputReader = InputReader.Instance;
            if (inputReader != null) inputReader.InteractEvent += OnInteract;
            EventBus.Subscribe<EnemyDefeatedEvent>(OnEnemyDefeated);
        }

        void OnDisable()
        {
            if (inputReader != null) inputReader.InteractEvent -= OnInteract;
            inputReader = null;
            EventBus.Unsubscribe<EnemyDefeatedEvent>(OnEnemyDefeated);
        }

        void OnEnemyDefeated(EnemyDefeatedEvent e)
        {
            if (boss != null && boss.gameObject.GetInstanceID() == e.EnemyInstanceId)
                SetIndicator(playerInTrigger && BossDefeated);
        }

        void OnTriggerEnter2D(Collider2D collision)
        {
            if (!collision.CompareTag(GameConstants.Tags.Player)) return;
            playerInTrigger = true;
            SetIndicator(BossDefeated);
        }

        void OnTriggerExit2D(Collider2D collision)
        {
            if (!collision.CompareTag(GameConstants.Tags.Player)) return;
            playerInTrigger = false;
            SetIndicator(false);
        }

        void OnInteract()
        {
            if (!GameStateManager.IsCurrentlyPlaying) return;
            if (!playerInTrigger || used) return;
            if (!BossDefeated) return;
            used = true;
            playerInTrigger = false;
            SetIndicator(false);

            PlayParticles();
            ServiceLocator.Get<ICameraJuice>()?.ZoomPunch();
            // LoadingManager and GameManager both listen: this saves progress and loads the next level.
            EventBus.Raise(new LevelCompletedEvent());
        }

        void PlayParticles() =>
            VfxPool.Spawn(interactParticleSystemPrefab, transform.position, Quaternion.identity);

        void SetIndicator(bool visible)
        {
            if (indicatorSprite != null) indicatorSprite.enabled = visible;
        }
    }
}
