using UnityEngine;

namespace Core.GameFeel
{
    /// <summary>
    /// Lightweight built-in pipeline post-processing for the gameplay cameras: soft bloom, per-biome
    /// color grading, vignette and film grain, all composited in one image-effect pass chain.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class PostFx : MonoBehaviour
    {
        static readonly int BloomTexId = Shader.PropertyToID("_BloomTex");
        static readonly int BloomThresholdId = Shader.PropertyToID("_BloomThreshold");
        static readonly int BloomKneeId = Shader.PropertyToID("_BloomKnee");
        static readonly int BloomIntensityId = Shader.PropertyToID("_BloomIntensity");
        static readonly int BloomRadiusId = Shader.PropertyToID("_BloomRadius");
        static readonly int ExposureId = Shader.PropertyToID("_Exposure");
        static readonly int ContrastId = Shader.PropertyToID("_Contrast");
        static readonly int SaturationId = Shader.PropertyToID("_Saturation");
        static readonly int VignetteId = Shader.PropertyToID("_Vignette");
        static readonly int VignetteSoftnessId = Shader.PropertyToID("_VignetteSoftness");
        static readonly int GrainId = Shader.PropertyToID("_Grain");
        static readonly int GrainSeedId = Shader.PropertyToID("_GrainSeed");
        static readonly int TintId = Shader.PropertyToID("_Tint");
        static readonly int LiftId = Shader.PropertyToID("_Lift");
        static readonly int VignetteColorId = Shader.PropertyToID("_VignetteColor");

        [SerializeField] Shader? shader;

        [Header("Bloom")]
        [SerializeField] bool bloom = true;
        [SerializeField, Range(0f, 2f)] float bloomThreshold = 0.78f;
        [SerializeField, Range(0.01f, 1f)] float bloomKnee = 0.25f;
        [SerializeField, Range(0f, 3f)] float bloomIntensity = 0.55f;
        [SerializeField, Range(0.5f, 4f)] float bloomRadius = 1.4f;

        [Header("Color Grading")]
        [SerializeField, Range(0.5f, 2f)] float exposure = 1f;
        [SerializeField, Range(0.5f, 2f)] float contrast = 1.05f;
        [SerializeField, Range(0f, 2f)] float saturation = 1.05f;
        [SerializeField] Color tint = Color.white;
        [SerializeField] Color lift = Color.black;

        [Header("Vignette & Grain")]
        [SerializeField, Range(0f, 1f)] float vignette = 0.3f;
        [SerializeField, Range(0.05f, 1f)] float vignetteSoftness = 0.6f;
        [SerializeField] Color vignetteColor = new(0.02f, 0.02f, 0.05f, 1f);
        [SerializeField, Range(0f, 0.2f)] float grain = 0.025f;

        Material? material;
        Camera? cam;

        void OnEnable()
        {
            cam = GetComponent<Camera>();
            var sh = shader != null ? shader : Shader.Find("Hidden/DragonBlaze/PostFx");
            if (sh == null || !sh.isSupported) return;
            material = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
        }

        void OnDisable()
        {
            if (material != null) Destroy(material);
            material = null;
        }

        void OnRenderImage(RenderTexture source, RenderTexture destination)
        {
            if (material == null || !Core.Settings.AccessibilitySettings.PostFx)
            {
                Graphics.Blit(source, destination);
                return;
            }

            material.SetFloat(BloomThresholdId, bloomThreshold);
            material.SetFloat(BloomKneeId, bloomKnee);
            material.SetFloat(BloomIntensityId, bloom ? bloomIntensity : 0f);
            material.SetFloat(BloomRadiusId, bloomRadius);
            material.SetFloat(ExposureId, exposure);
            material.SetFloat(ContrastId, contrast);
            material.SetFloat(SaturationId, saturation);
            material.SetColor(TintId, tint);
            material.SetColor(LiftId, lift);
            material.SetFloat(VignetteId, vignette);
            material.SetFloat(VignetteSoftnessId, vignetteSoftness);
            material.SetColor(VignetteColorId, vignetteColor);
            material.SetFloat(GrainId, grain);
            material.SetFloat(GrainSeedId, (Time.unscaledTime * 37.13f) % 100f);

            if (!bloom)
            {
                material.SetTexture(BloomTexId, Texture2D.blackTexture);
                Graphics.Blit(source, destination, material, 3);
                return;
            }

            int halfW = Mathf.Max(1, source.width / 2);
            int halfH = Mathf.Max(1, source.height / 2);
            int quarterW = Mathf.Max(1, halfW / 2);
            int quarterH = Mathf.Max(1, halfH / 2);

            var bright = RenderTexture.GetTemporary(halfW, halfH, 0, RenderTextureFormat.Default);
            var blurA = RenderTexture.GetTemporary(quarterW, quarterH, 0, RenderTextureFormat.Default);
            var blurB = RenderTexture.GetTemporary(quarterW, quarterH, 0, RenderTextureFormat.Default);
            bright.filterMode = FilterMode.Bilinear;
            blurA.filterMode = FilterMode.Bilinear;
            blurB.filterMode = FilterMode.Bilinear;

            Graphics.Blit(source, bright, material, 0);
            Graphics.Blit(bright, blurA, material, 1);
            Graphics.Blit(blurA, blurB, material, 2);
            // Two extra blur iterations widen the halo so bright pixels glow softly rather than sharply.
            Graphics.Blit(blurB, blurA, material, 1);
            Graphics.Blit(blurA, blurB, material, 2);
            Graphics.Blit(blurB, blurA, material, 1);
            Graphics.Blit(blurA, blurB, material, 2);

            material.SetTexture(BloomTexId, blurB);
            Graphics.Blit(source, destination, material, 3);

            RenderTexture.ReleaseTemporary(bright);
            RenderTexture.ReleaseTemporary(blurA);
            RenderTexture.ReleaseTemporary(blurB);
        }
    }
}
