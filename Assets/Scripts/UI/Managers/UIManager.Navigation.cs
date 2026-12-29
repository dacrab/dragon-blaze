using UnityEngine;
using UnityEngine.SceneManagement;
using Core.Constants;
using Core.Events;
using Core.Managers;
using Core.Services;
using Core.State;

namespace UI.Managers
{
    public sealed partial class UIManager
    {
        public void NewGame()
        {
            var gameManager = ServiceLocator.Get<IGameManager>();
            gameManager?.ResetCoins();
            gameManager?.StartNewRun();
            gameManager?.SaveGame(true);
            ServiceLocator.Get<ISceneLoader>()?.LoadScene(GameConfig.Default.FirstLevelSceneName);
        }

        /// <summary>UnityEvent/level-select entry point; refuses locked levels.</summary>
        public void LoadLevel(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return;
            var gameManager = ServiceLocator.Get<IGameManager>();
            if (gameManager != null && !gameManager.IsLevelUnlocked(sceneName)) return;
            ServiceLocator.Get<ISceneLoader>()?.LoadScene(sceneName);
        }

        public void ContinueGame() =>
            ServiceLocator.Get<ISceneLoader>()?.LoadScene(
                ServiceLocator.Get<IGameManager>()?.GetLastSavedLevelName() ?? GameConfig.Default.FirstLevelSceneName);

        public void Restart()
        {
            var player = ServiceLocator.Get<IPlayer>();
            var stateManager = ServiceLocator.Get<IGameStateManager>();
            // A checkpoint respawn only makes sense from game over; otherwise reload the scene from scratch.
            if (player != null && player.HasCheckpoint() && stateManager?.CurrentState == GameState.GameOver)
            {
                DismissPause();
                HideGameOver();
                EventBus.Raise(new PlayerRespawnEvent());
                return;
            }
            DismissPause();
            ServiceLocator.Get<ISceneLoader>()?.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void MainMenu() =>
            ServiceLocator.Get<ISceneLoader>()?.LoadScene(GameConfig.Default.MainMenuSceneName);

        public void Quit()
        {
            // GameManager.OnApplicationQuit persists coins/level; saving here too would just write twice.
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void TogglePause()
        {
            if (pauseScreen == null) return;
            // Never let pause resume a death screen (would set timeScale back to 1 behind it).
            if (gameOverScreen is { activeInHierarchy: true }) return;
            if (!pauseScreen.activeInHierarchy) PauseGame();
            else ResumeGame();
        }

        /// <summary>UnityEvent-friendly pause entry point (used by the pause screen button).</summary>
        public void PauseGame()
        {
            // Nothing to pause without a pause screen, or while game over owns the screen.
            if (pauseScreen == null || pauseScreen.activeInHierarchy || gameOverScreen is { activeInHierarchy: true }) return;

            pauseScreen.SetActive(true);
            EventBus.Raise(new GamePausedEvent(true));
        }

        public void ResumeGame()
        {
            if (pauseScreen == null || !pauseScreen.activeInHierarchy) return;

            pauseScreen.SetActive(false);
            EventBus.Raise(new GamePausedEvent(false));
        }
    }
}
