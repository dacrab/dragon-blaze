using UnityEngine;

namespace Gameplay.FX
{
    /// <summary>Short-lived fading sprite copy left behind during a dash; destroys itself when faded.</summary>
    public sealed class Afterimage : MonoBehaviour
    {
        SpriteRenderer? renderer;
        Color startColor;
        float lifetime = 0.18f;
        float elapsed;

        public static void Spawn(SpriteRenderer source, Vector3 position, Vector3 scale, Quaternion rotation, float lifetime = 0.18f, float alpha = 0.5f)
        {
            if (source == null || source.sprite == null) return;
            var go = new GameObject("Afterimage");
            go.transform.SetPositionAndRotation(position, rotation);
            go.transform.localScale = scale;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = source.sprite;
            sr.sortingLayerID = source.sortingLayerID;
            sr.sortingOrder = source.sortingOrder - 1;
            sr.flipX = source.flipX;
            sr.flipY = source.flipY;
            sr.color = new Color(source.color.r, source.color.g, source.color.b, source.color.a * alpha);
            var image = go.AddComponent<Afterimage>();
            image.renderer = sr;
            image.startColor = sr.color;
            image.lifetime = lifetime;
        }

        void Update()
        {
            elapsed += Time.deltaTime;
            float k = 1f - Mathf.Clamp01(elapsed / lifetime);
            if (renderer != null)
            {
                var c = startColor;
                c.a = startColor.a * k;
                renderer.color = c;
            }
            if (elapsed >= lifetime) Destroy(gameObject);
        }
    }
}
