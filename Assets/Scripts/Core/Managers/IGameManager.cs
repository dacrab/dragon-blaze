namespace Core.Managers
{
    /// <summary>Contract implemented by the persistent GameManager.</summary>
    public interface IGameManager
    {
        int TotalCoins { get; }
        /// <summary>Highest levelOrder index the player may select (never below 1).</summary>
        int UnlockedLevelIndex { get; }
        int RunDeaths { get; }
        float RunTime { get; }
        void AddCoins(int value);
        void ResetCoins();
        void StartNewRun();
        bool IsLevelUnlocked(string sceneName);
        void SaveGame(bool isNewGame = false);
        bool SaveDataExists();
        string GetLastSavedLevelName();
    }
}
