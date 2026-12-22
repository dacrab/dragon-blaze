using UnityEngine;
using UnityEngine.UI;

namespace UI.HUD
{
    /// <summary>Switches between two UI panels on click (used for options/controls sub-panels).</summary>
    [RequireComponent(typeof(Button))]
    public sealed class PanelToggleButton : MonoBehaviour
    {
        [SerializeField] GameObject showPanel;
        [SerializeField] GameObject hidePanel;

        void Awake()
        {
            var button = GetComponent<Button>();
            button.onClick.AddListener(OnClick);
        }

        void OnClick()
        {
            if (showPanel != null) showPanel.SetActive(true);
            if (hidePanel != null) hidePanel.SetActive(false);
        }
    }
}
