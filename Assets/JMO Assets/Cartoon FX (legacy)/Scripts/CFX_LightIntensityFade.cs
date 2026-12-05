using UnityEngine;

// Cartoon FX - (c) 2015 Jean Moreno

/// <summary>Fades a light from its authored intensity to a target value.</summary>
[RequireComponent(typeof(Light))]
public class CFX_LightIntensityFade : MonoBehaviour
{
    public float duration = 1f;
    public float delay;
    public float finalIntensity;
    public bool autodestruct;

    Light lightSource;
    float baseIntensity;
    float lifetime;
    float remainingDelay;

    void Awake() => lightSource = GetComponent<Light>();

    void Start() => baseIntensity = lightSource.intensity;

    void OnEnable()
    {
        lifetime = 0f;
        remainingDelay = delay;
        if (delay > 0f) lightSource.enabled = false;
    }

    void Update()
    {
        if (remainingDelay > 0f)
        {
            remainingDelay -= Time.deltaTime;
            if (remainingDelay <= 0f) lightSource.enabled = true;
            return;
        }

        if (lifetime / duration < 1f)
        {
            lightSource.intensity = Mathf.Lerp(baseIntensity, finalIntensity, lifetime / duration);
            lifetime += Time.deltaTime;
        }
        else if (autodestruct)
        {
            Destroy(gameObject);
        }
    }
}
