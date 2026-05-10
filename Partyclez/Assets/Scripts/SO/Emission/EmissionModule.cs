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
    [Tooltip("Simplest emitter, everyone spawns at one point")]
    public EmissionShape shape = EmissionShape.Point;

    [Header("Box")]
    [Tooltip("Good for fog volumes, dust, magic areas")]
    public Vector3 boxSize = new Vector3(1f,1f, 1f);

    [Header("Sphere")]
    [Tooltip("Good for explosions, spherical auras, bursts")]
    public float sphereRadius = 1f;

    [Header("Cone")]
    [Tooltip("Good for fountains, jets, smoke plumes, sparks")]
    [Range(0f, 89f)] public float coneAngle = 25f;
    public float coneSpeed = 10f;

    [Header("General Velocity")]
    public float randomSpeed = 2f;

}
