using UnityEngine;

public enum DirectionMode
{

    Random = 0,
    Up = 1,
    Outward = 2,
    Cone = 3

}

[CreateAssetMenu(fileName = "ParticleDirection", menuName = "VFX/Particle Direction")]
public class DirectionModule : ScriptableObject
{
    public DirectionMode directionMode = DirectionMode.Random;

    [Header("Speed")]
    public float speed = 5f;
    public float speedRandomness = 0f;

    [Header("Direction")]
    public Vector3 baseDirection = Vector3.up;

    [Header("Cone")]
    [Tooltip("Good for fountains, jets, smoke plumes, sparks")]
    [Range(0f, 89f)] public float coneAngle = 25f;

}
