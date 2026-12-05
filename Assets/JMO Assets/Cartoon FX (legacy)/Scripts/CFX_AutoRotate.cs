using UnityEngine;

// Cartoon FX - (c) 2015 Jean Moreno

/// <summary>Rotates an effect at a constant speed.</summary>
public class CFX_AutoRotate : MonoBehaviour
{
    public Vector3 rotation;
    public Space space = Space.Self;

    void Update() => transform.Rotate(rotation * Time.deltaTime, space);
}
