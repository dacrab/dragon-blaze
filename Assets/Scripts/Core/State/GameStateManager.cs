using System.Threading;
using UnityEngine;
using UnityEngine.SceneManagement;
using Core.Constants;
using Core.Events;
using Core.Services;

namespace Core.State
{
    public sealed class GameStateManager : MonoBehaviour, IGameStateManager
    {
        static GameStateManager? instance;

        bool dialogueOpen;
        CancellationTokenSource? deathDelayCts;

        public GameState CurrentState { get; private set; } = GameState.MainMenu;
        public bool IsPlaying => CurrentState == GameState.Gameplay;
        public static bool IsCurrentlyPlaying => instance is { IsPlaying: true };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetInstance() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            if (instance != null) return;
            _ = new GameObject(nameof(GameStateManager)).AddComponent<GameStateManager>();
        }

        void Awake()
        {
            if (instance != null) { Destroy(gameObject); return; }
            instance = this;
            DontDestroyOnLoad(gameObject);
            ServiceLocator.Register<IGameStateManager>(this);
            SceneManager.sceneLoaded += OnSceneLoaded;
            EventBus.Subscribe<GamePausedEvent>(OnPaused);
            EventBus.Subscribe<DialogueStateChangedEvent>(OnDialogue);
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Subscribe<PlayerRespawnEvent>(OnPlayerRespawn);
            CurrentState = GetStateForScene(SceneManager.GetActiveScene().name);
            ApplyState();
        }

        void OnDestroy()
        {
            if (instance != this) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            EventBus.Unsubscribe<GamePausedEvent>(OnPaused);
            EventBus.Unsubscribe<DialogueStateChangedEvent>(OnDialogue);
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Unsubscribe<PlayerRespawnEvent>(OnPlayerRespawn);
            CancelDeathDelay();
            ServiceLocator.Unregister<IGameStateManager>();
            instance = null;
        }

        void OnPlayerDied(PlayerDiedEvent _) => StartDeathDelay();
        void OnPlayerRespawn(PlayerRespawnEvent _)
        {
            CancelDeathDelay();
            ChangeState(GameState.Gameplay);
        }

        void StartDeathDelay()
        {
            CancelDeathDelay();
            deathDelayCts = new CancellationTokenSource();
            _ = DelayGameOverAsync(deathDelayCts.Token);
        }

        async Awaitable DelayGameOverAsync(CancellationToken token)
        {
            // Unscaled so a pending death delay still completes if another system pauses time.
            float end = Time.unscaledTime + GameConstants.DeathScreenDelay;
            while (Time.unscaledTime < end)
            {
                if (token.IsCancellationRequested) return;
                await Awaitable.NextFrameAsync();
            }
            if (!token.IsCancellationRequested) ChangeState(GameState.GameOver);
        }

        void CancelDeathDelay()
        {
            if (deathDelayCts == null) return;
            deathDelayCts.Cancel();
            deathDelayCts.Dispose();
            deathDelayCts = null;
        }

        void OnPaused(GamePausedEvent e)
        {
            // Unpausing while a dialogue is open returns to the dialogue, not to play.
            if (e.Paused) ChangeState(GameState.Paused);
            else ChangeState(dialogueOpen ? GameState.Dialogue : GameState.Gameplay);
        }

        void OnDialogue(DialogueStateChangedEvent e)
        {
            dialogueOpen = e.Open;
            if (CurrentState is GameState.Gameplay or GameState.Dialogue)
                ChangeState(e.Open ? GameState.Dialogue : GameState.Gameplay);
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            CancelDeathDelay();
            dialogueOpen = false;
            ChangeState(GetStateForScene(scene.name));
        }

        public void ChangeState(GameState newState)
        {
            if (CurrentState == newState) return;
            CurrentState = newState;
            ApplyState();
            EventBus.Raise(new GameStateChangedEvent(newState));
        }

        void ApplyState()
        {
            var settings = GameConfig.Default.GetStateSettings(CurrentState);
            Time.timeScale = settings.timeScale;
            Cursor.visible = settings.cursorVisible;
            Cursor.lockState = settings.cursorLocked ? CursorLockMode.Locked : CursorLockMode.None;
        }

        GameState GetStateForScene(string sceneName) => GameConfig.Default.IsMenuScene(sceneName)
            ? GameState.MainMenu
            : GameState.Gameplay;
    }
}
