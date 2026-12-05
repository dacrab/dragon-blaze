using UnityEngine;

// Cartoon FX - (c) 2015 Jean Moreno

/// <summary>Flickers a light with Perlin noise.</summary>
[RequireComponent(typeof(Light))]
public class CFX_LightFlicker : MonoBehaviour
{
    public bool loop;
    public float smoothFactor = 1f;
    public float addIntensity = 1f;

    Light lightSource;
    float minIntensity;
    float maxIntensity;

    void Awake() => lightSource = GetComponent<Light>();

    void OnEnable()
    {
        minIntensity = lightSource.intensity;
        maxIntensity = minIntensity + addIntensity;
    }

    void Update()
    {
        float noise = Mathf.PerlinNoise(Time.time * smoothFactor, 0f);
        lightSource.intensity = Mathf.Lerp(minIntensity, maxIntensity, noise);
    }
}
