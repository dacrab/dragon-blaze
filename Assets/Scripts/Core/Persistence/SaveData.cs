namespace Core.Persistence
{
    [System.Serializable]
    public sealed class SaveData
    {
        public int totalCoins;
        public string? levelName;
        /// <summary>Highest levelOrder index the player has unlocked (1 = only the first playable level).</summary>
        public int unlockedLevelIndex;
        public int runDeaths;
        public float runTime;
    }
}
