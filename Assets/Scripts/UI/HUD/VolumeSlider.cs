using UnityEngine;
using UnityEngine.UI;
using Core.Managers;
using Core.Services;

namespace UI.HUD
{
    /// <summary>Binds a UI slider to one audio channel; no scene wiring beyond the channel choice.</summary>
    [RequireComponent(typeof(Slider))]
    public sealed class VolumeSlider : MonoBehaviour
    {
        public enum Channel { Music, Sound }

        [SerializeField] Channel channel;

        Slider slider;

        void Awake()
        {
            slider = GetComponent<Slider>();
            var audio = ServiceLocator.Get<IAudioManager>();
            slider.SetValueWithoutNotify(channel == Channel.Music
                ? audio?.MusicVolume ?? 0f
                : audio?.SoundVolume ?? 0f);
            slider.onValueChanged.AddListener(OnChanged);
        }

        void OnDestroy() => slider.onValueChanged.RemoveListener(OnChanged);

        void OnChanged(float value)
        {
            var audio = ServiceLocator.Get<IAudioManager>();
            if (channel == Channel.Music) audio?.SetMusicVolume(value);
            else audio?.SetSoundVolume(value);
        }
    }
}
