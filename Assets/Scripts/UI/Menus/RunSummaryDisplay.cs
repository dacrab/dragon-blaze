using TMPro;
using UnityEngine;
using Core.Managers;
using Core.Services;

namespace UI.Menus
{
    /// <summary>Fills the credits summary text with the finished run's time, coins and deaths.</summary>
    public sealed class RunSummaryDisplay : MonoBehaviour
    {
        [SerializeField] TMP_Text? summaryText;

        void OnEnable()
        {
            if (summaryText == null) summaryText = GetComponent<TMP_Text>();
            if (summaryText == null) return;
            var gameManager = ServiceLocator.Get<IGameManager>();
            if (gameManager == null)
            {
                summaryText.text = string.Empty;
                return;
            }
            int seconds = Mathf.Max(0, Mathf.RoundToInt(gameManager.RunTime));
            summaryText.text = $"TIME {seconds / 60:00}:{seconds % 60:00}   -   COINS {gameManager.TotalCoins}   -   DEATHS {gameManager.RunDeaths}";
        }
    }
}
