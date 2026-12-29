using UnityEngine;
using Core.Services;
using Unity.Cinemachine;

namespace Gameplay.Cameras
{
    /// <summary>
    /// Cinematic camera feedback: forwards shakes to the player's impulse source and animates the
    /// CinemachineCamera lens for punch-ins. Lives on the CinemachineCamera and registers in ServiceLocator.
    /// </summary>
    public sealed class CameraJuice : MonoBehaviour, ICameraJuice
    {
        [SerializeField] CinemachineCamera? vcam;

        float restSize;
        float punchTimer;
        float punchDuration = 0.35f;
        float punchStrength = 0.85f;

        void Awake()
        {
            if (vcam == null) vcam = GetComponent<CinemachineCamera>();
            if (vcam != null) restSize = vcam.Lens.OrthographicSize;
            ServiceLocator.Register<ICameraJuice>(this);
        }

        void OnDestroy()
        {
            if (ReferenceEquals(ServiceLocator.Get<ICameraJuice>(), this)) ServiceLocator.Unregister<ICameraJuice>();
        }

        public void Shake(float force)
        {
            if (force <= 0f || !Core.Settings.AccessibilitySettings.ScreenShake) return;
            var player = ServiceLocator.Get<IPlayer>();
            var source = player?.Transform != null ? player.Transform.GetComponentInParent<CinemachineImpulseSource>() : null;
            if (source != null) source.GenerateImpulseWithForce(force);
        }

        public void ZoomPunch(float strength = 0.85f, float duration = 0.35f)
        {
            if (vcam == null) return;
            // Capture the resting size only when no punch is already animating, so chain punches don't stack.
            if (punchTimer <= 0f) restSize = vcam.Lens.OrthographicSize;
            punchStrength = Mathf.Clamp(strength, 0.5f, 1f);
            punchDuration = Mathf.Max(0.05f, duration);
            punchTimer = punchDuration;
        }

        void LateUpdate()
        {
            if (vcam == null || punchTimer <= 0f) return;

            // Unscaled: the exit punch runs while the loading manager is about to pause/replace the scene.
            punchTimer -= Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(punchTimer / punchDuration);
            var lens = vcam.Lens;
            lens.OrthographicSize = restSize * Mathf.Lerp(1f, punchStrength, k * k);
            vcam.Lens = lens;
            if (punchTimer <= 0f) punchTimer = 0f;
        }
    }
}
