using UnityEngine;

namespace Core.GameFeel
{
    /// <summary>
    /// Scale-based squash & stretch that keeps the sprite's facing sign (Player flips via localScale.x).
    /// Attach at runtime; no scene wiring required.
    /// </summary>
    public sealed class SquashStretch : MonoBehaviour
    {
        Vector3 baseScale = Vector3.one;
        bool initialized;
        float timer;
        float duration;
        Vector2 target = Vector2.one;
        Vector2 current = Vector2.one;

        /// <summary>Current scale multiplier (x, y) for tests and debugging.</summary>
        public Vector2 CurrentMultiplier => current;

        public void Kick(float scaleX, float scaleY, float durationSeconds)
        {
            EnsureInit();
            target = new Vector2(Mathf.Max(0.05f, scaleX), Mathf.Max(0.05f, scaleY));
            duration = Mathf.Max(0.01f, durationSeconds);
            timer = duration;
            current = target;
            Apply();
        }

        void EnsureInit()
        {
            if (initialized) return;
            baseScale = transform.localScale;
            if (baseScale.x == 0f) baseScale.x = 1f;
            if (baseScale.y == 0f) baseScale.y = 1f;
            initialized = true;
        }

        void OnEnable() => EnsureInit();

        void OnDisable()
        {
            if (initialized) ResetScale();
        }

        void LateUpdate()
        {
            if (!initialized) return;
            if (timer <= 0f) return;

            timer -= Time.deltaTime;
            float k = Mathf.Clamp01(timer / duration);
            // Ease-out: overshoot decays quickly, settling back at 1.
            Vector2 want = Vector2.Lerp(Vector2.one, target, k * k);
            current = Vector2.Lerp(current, want, 1f - Mathf.Exp(-Time.deltaTime * 28f));
            if (timer <= 0f) current = Vector2.one;
            Apply();
            if (timer <= 0f) ResetScale();
        }

        void Apply()
        {
            float sign = Mathf.Sign(transform.localScale.x);
            if (sign == 0f) sign = Mathf.Sign(baseScale.x);
            if (sign == 0f) sign = 1f;
            transform.localScale = new Vector3(Mathf.Abs(baseScale.x) * current.x * sign, Mathf.Abs(baseScale.y) * current.y, baseScale.z);
        }

        void ResetScale()
        {
            float sign = Mathf.Sign(transform.localScale.x);
            if (sign == 0f) sign = Mathf.Sign(baseScale.x);
            if (sign == 0f) sign = 1f;
            transform.localScale = new Vector3(Mathf.Abs(baseScale.x) * sign, Mathf.Abs(baseScale.y), baseScale.z);
        }
    }
}
