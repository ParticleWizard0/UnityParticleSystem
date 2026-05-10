using UnityEngine;

public enum DirectionMode
{

    Random,
    Up,
    Outward,
    Cone

}

[CreateAssetMenu(fileName = "ParticleDirection", menuName = "VFX/Particle Direction")]
public class DirectionModule : ScriptableObject
{
    public DirectionMode directionMode = DirectionMode.Random;
    public float speed = 5f;
    public float randomSpread = 0.5f;
    public Vector3 baseDirection = Vector3.up;
    public float coneAngle = 25f;
}
