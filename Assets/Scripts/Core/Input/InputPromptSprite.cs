using UnityEngine;

namespace Core.Input
{
    /// <summary>Swaps a world-space prompt sprite between keyboard and gamepad glyphs based on the last device used.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class InputPromptSprite : MonoBehaviour
    {
        [SerializeField] Sprite keyboardSprite;
        [SerializeField] Sprite gamepadSprite;

        SpriteRenderer spriteRenderer;

        void Awake() => spriteRenderer = GetComponent<SpriteRenderer>();

        void OnEnable()
        {
            InputReader.DeviceChanged += OnDeviceChanged;
            Apply(InputReader.UsingGamepad);
        }

        void OnDisable() => InputReader.DeviceChanged -= OnDeviceChanged;

        void OnDeviceChanged(bool gamepad) => Apply(gamepad);

        void Apply(bool gamepad)
        {
            if (spriteRenderer == null) return;
            var sprite = gamepad && gamepadSprite != null ? gamepadSprite : keyboardSprite;
            if (sprite != null && spriteRenderer.sprite != sprite) spriteRenderer.sprite = sprite;
        }
    }
}
