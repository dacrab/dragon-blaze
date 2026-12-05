namespace Core.Managers
{
    /// <summary>Contract implemented by the persistent GameManager.</summary>
    public interface IGameManager
    {
        void AddCoins(int value);
        void ResetCoins();
        void SaveGame(bool isNewGame = false);
        bool SaveDataExists();
        string GetLastSavedLevelName();
    }
}
