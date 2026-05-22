using UnityEngine;

public enum EmissionShape
{

    Point,
    Box,
    Sphere,
    Cone

}

[CreateAssetMenu(fileName = "Particle Emission", menuName = "VFX/Particle Emission")]
public class EmissionModule : ScriptableObject
{

    [Header("Shape")]
    [Tooltip("Simplest emitter, everything spawns at one point")]
    public EmissionShape shape = EmissionShape.Point;

    [Header("Box")]
    [Tooltip("Good for fog volumes, dust, magic areas")]
    public Vector3 boxSize = new Vector3(1f,1f, 1f);

    [Header("Sphere")]
    [Tooltip("Good for explosions, spherical auras, bursts")]
    public float sphereRadius = 1f;    

}
