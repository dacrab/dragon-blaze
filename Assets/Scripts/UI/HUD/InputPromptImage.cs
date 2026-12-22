using UnityEngine;
using UnityEngine.UI;
using Core.Input;

namespace UI.HUD
{
    /// <summary>Swaps a UI prompt image between keyboard and gamepad glyphs based on the last device used.</summary>
    [RequireComponent(typeof(Image))]
    public sealed class InputPromptImage : MonoBehaviour
    {
        [SerializeField] Sprite keyboardSprite;
        [SerializeField] Sprite gamepadSprite;

        Image image;

        void Awake() => image = GetComponent<Image>();

        void OnEnable()
        {
            InputReader.DeviceChanged += OnDeviceChanged;
            Apply(InputReader.UsingGamepad);
        }

        void OnDisable() => InputReader.DeviceChanged -= OnDeviceChanged;

        void OnDeviceChanged(bool gamepad) => Apply(gamepad);

        void Apply(bool gamepad)
        {
            if (image == null) return;
            var sprite = gamepad && gamepadSprite != null ? gamepadSprite : keyboardSprite;
            if (sprite != null && image.sprite != sprite) image.sprite = sprite;
        }
    }
}
