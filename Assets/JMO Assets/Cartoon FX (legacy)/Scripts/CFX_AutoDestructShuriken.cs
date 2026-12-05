using System.Collections;
using UnityEngine;

// Cartoon FX - (c) 2015 Jean Moreno

/// <summary>Removes a finished one-shot particle effect, or deactivates it when pooled.</summary>
[RequireComponent(typeof(ParticleSystem))]
public class CFX_AutoDestructShuriken : MonoBehaviour
{
    // If true, deactivate the object instead of destroying it.
    public bool OnlyDeactivate;

    void OnEnable() => StartCoroutine(CheckIfAlive());

    IEnumerator CheckIfAlive()
    {
        var particles = GetComponent<ParticleSystem>();
        while (particles != null)
        {
            yield return new WaitForSeconds(0.5f);
            if (particles.IsAlive(true)) continue;

            if (OnlyDeactivate) gameObject.SetActive(false);
            else Destroy(gameObject);
            yield break;
        }
    }
}
