using System;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using Core.Constants;
using Core.Events;
using Core.Persistence;
using Core.Services;
using Core.State;

namespace Core.Managers
{
    /// <summary>
    /// Persistent cross-scene state: coins, saves, last-level tracking, level unlocks and run stats.
    /// Self-bootstraps before the first scene so no scene placement is required.
    /// </summary>
    public sealed class GameManager : MonoBehaviour, IGameManager
    {
        static GameManager? instance;

        SaveService? saveService;

        /// <summary>Level to resume from "Continue"; excludes the menu and the credits roll.</summary>
        string? lastLevel;

        int totalCoins;
        int unlockedLevelIndex = 1;
        int runDeaths;
        float runTime;

        public int TotalCoins => totalCoins;
        public int UnlockedLevelIndex => unlockedLevelIndex;
        public int RunDeaths => runDeaths;
        public float RunTime => runTime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            if (instance != null) return;
            _ = new GameObject(nameof(GameManager)).AddComponent<GameManager>();
        }

        void Awake()
        {
            if (instance != null) { Destroy(gameObject); return; }
            instance = this;
            DontDestroyOnLoad(gameObject);
            saveService = new SaveService(Path.Combine(Application.persistentDataPath, GameConfig.Default.saveFileName));
            ServiceLocator.Register<IGameManager>(this);
            EventBus.Subscribe<LevelCompletedEvent>(OnLevelCompleted);
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
            Load();
        }

        void OnDestroy()
        {
            if (instance != this) return;
            EventBus.Unsubscribe<LevelCompletedEvent>(OnLevelCompleted);
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
            ServiceLocator.Unregister<IGameManager>();
            instance = null;
        }

        void Update()
        {
            // Time scale is zero while paused/game over, so deltaTime naturally tracks only active play.
            if (GameStateManager.IsCurrentlyPlaying) runTime += Time.deltaTime;
        }

        void OnApplicationQuit()
        {
            if (instance == this) SaveGame();
        }

        void OnPlayerDied(PlayerDiedEvent _) => runDeaths++;

        void OnLevelCompleted(LevelCompletedEvent _)
        {
            // Remember the level just finished before the credits take over the active scene.
            string? completed = PlayableLevelOr(SceneManager.GetActiveScene().name) ?? lastLevel;
            lastLevel = completed;
            UnlockAfter(completed);
            SaveGame(false);
        }

        public void StartNewRun()
        {
            runDeaths = 0;
            runTime = 0f;
        }

        public void AddCoins(int value)
        {
            if (value <= 0) return;
            totalCoins += value;
            EventBus.Raise(new ScoreChangedEvent(totalCoins));
        }

        public void ResetCoins()
        {
            totalCoins = 0;
            EventBus.Raise(new ScoreChangedEvent(totalCoins));
        }

        public void SaveGame(bool isNewGame = false)
        {
            // Keep the last real level: quitting from the menu or credits must not break "Continue".
            if (isNewGame) lastLevel = GameConfig.Default.FirstLevelSceneName;
            else lastLevel = PlayableLevelOr(SceneManager.GetActiveScene().name) ?? lastLevel;

            saveService?.Save(new SaveData
            {
                totalCoins = totalCoins,
                levelName = lastLevel,
                unlockedLevelIndex = unlockedLevelIndex,
                runDeaths = runDeaths,
                runTime = runTime,
            });
        }

        public bool SaveDataExists() => saveService != null && saveService.SaveDataExists();

        public bool IsLevelUnlocked(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return false;
            var config = GameConfig.Default;
            int index = Array.IndexOf(config.levelOrder, sceneName);
            if (index <= 0 || config.IsMenuScene(sceneName)) return false;
            return index <= unlockedLevelIndex;
        }

        void Load()
        {
            if (saveService == null) return;
            var data = saveService.Load();
            if (data == null) return;
            totalCoins = Mathf.Max(0, data.totalCoins);
            lastLevel = data.levelName;
            unlockedLevelIndex = Mathf.Clamp(data.unlockedLevelIndex, 1, Mathf.Max(1, LastPlayableIndex()));
            runDeaths = Mathf.Max(0, data.runDeaths);
            runTime = Mathf.Max(0f, data.runTime);
            EventBus.Raise(new ScoreChangedEvent(totalCoins));
        }

        public string GetLastSavedLevelName()
        {
            return PlayableLevelOr(lastLevel) ?? GameConfig.Default.FirstLevelSceneName ?? string.Empty;
        }

        void UnlockAfter(string? completedLevel)
        {
            if (string.IsNullOrEmpty(completedLevel)) return;
            var order = GameConfig.Default.levelOrder;
            int completedIndex = Array.IndexOf(order, completedLevel);
            if (completedIndex <= 0) return;
            int next = Math.Min(completedIndex + 1, Math.Max(1, LastPlayableIndex()));
            if (next > unlockedLevelIndex) unlockedLevelIndex = next;
        }

        static int LastPlayableIndex()
        {
            var config = GameConfig.Default;
            var order = config.levelOrder;
            for (int i = order.Length - 1; i >= 1; i--)
                if (!config.IsMenuScene(order[i])) return i;
            return 1;
        }

        /// <summary>Returns <paramref name="levelName"/> when it is a real playable level, otherwise null.</summary>
        static string? PlayableLevelOr(string? levelName)
        {
            if (string.IsNullOrEmpty(levelName)) return null;
            var config = GameConfig.Default;
            var order = config.levelOrder;
            // Index 0 is the main menu; resuming into it would be useless.
            int index = Array.IndexOf(order, levelName);
            if (index <= 0) return null;
            // Credits/outro scenes sort after the levels but are not resumable.
            return config.IsMenuScene(levelName) ? null : levelName;
        }
    }
}
