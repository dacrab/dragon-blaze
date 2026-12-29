using NUnit.Framework;
using UnityEngine;
using Core.Managers;
using Core.Services;
using Gameplay.Items.Collectibles;

namespace DragonBlaze.Tests
{
    public class CollectibleEffectTests
    {
        sealed class GameManagerStub : IGameManager
        {
            public int Coins;
            public int TotalCoins => Coins;
            public int UnlockedLevelIndex => 1;
            public int RunDeaths => 0;
            public float RunTime => 0f;

            public void AddCoins(int value) => Coins += value;
            public void ResetCoins() => Coins = 0;
            public void StartNewRun() { }
            public bool IsLevelUnlocked(string sceneName) => true;
            public void SaveGame(bool isNewGame = false) { }
            public bool SaveDataExists() => false;
            public string GetLastSavedLevelName() => "Level1";
        }

        GameObject collector = null!;

        [SetUp]
        public void Setup() => collector = new GameObject("Collector");

        [TearDown]
        public void Teardown()
        {
            Object.DestroyImmediate(collector);
            ServiceLocator.Unregister<IGameManager>();
        }

        [Test]
        public void CoinEffect_AddsConfiguredAmount()
        {
            var game = new GameManagerStub();
            ServiceLocator.Register<IGameManager>(game);
            var effect = ScriptableObject.CreateInstance<CoinEffect>();
            effect.amount = 3;

            effect.Apply(collector);

            Assert.AreEqual(3, game.Coins);
            Object.DestroyImmediate(effect);
        }
    }
}
