using UnityEngine;
using UnityEngine.UI;
using Core.Input;

namespace UI.HUD
{
    /// <summary>Clears all saved rebinds and refreshes the rebind labels in the same panel.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class KeybindResetButton : MonoBehaviour
    {
        void Awake() => GetComponent<Button>().onClick.AddListener(OnClick);

        void OnClick()
        {
            InputReader.Instance?.ResetBindingOverrides();
            var parent = transform.parent;
            if (parent != null)
                foreach (var rebind in parent.GetComponentsInChildren<RebindButton>(true))
                    rebind.RefreshLabel();
        }
    }
}
