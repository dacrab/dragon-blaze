using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Core.Managers;
using Core.Services;

namespace UI.Menus
{
    /// <summary>Refreshes level-select buttons and labels against saved unlock progress.</summary>
    public sealed class LevelSelectPanel : MonoBehaviour
    {
        [Serializable]
        public sealed class Entry
        {
            public string sceneName = string.Empty;
            public string displayName = string.Empty;
            public Button? button;
            public TMP_Text? label;
        }

        [SerializeField] Entry[] entries = Array.Empty<Entry>();

        void OnEnable() => Refresh();

        public void Refresh()
        {
            var gameManager = ServiceLocator.Get<IGameManager>();
            foreach (var entry in entries)
            {
                if (entry == null) continue;
                bool unlocked = gameManager == null || gameManager.IsLevelUnlocked(entry.sceneName);
                if (entry.button != null) entry.button.interactable = unlocked;
                if (entry.label != null)
                {
                    string title = string.IsNullOrEmpty(entry.displayName) ? entry.sceneName : entry.displayName;
                    entry.label.text = unlocked ? title : title + "  -  LOCKED";
                }
            }
        }
    }
}
