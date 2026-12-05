using UnityEngine;
using UnityEngine.UI;
using Core.Constants;
using Core.Managers;
using Core.Services;

namespace UI.HUD
{
    /// <summary>Plays one configurable click sound through the audio service; no multi-clip UI events.</summary>
    [RequireComponent(typeof(Button))]
    public sealed class UiButtonSound : MonoBehaviour
    {
        [SerializeField] AudioClip? clip;

        Button button;

        void Awake()
        {
            button = GetComponent<Button>();
            button.onClick.AddListener(Play);
        }

        void OnDestroy()
        {
            if (button != null) button.onClick.RemoveListener(Play);
        }

        void Play()
        {
            var sound = clip != null ? clip : GameConfig.Default.uiClickSound;
            if (sound != null) ServiceLocator.Get<IAudioManager>()?.PlaySound(sound);
        }
    }
}
