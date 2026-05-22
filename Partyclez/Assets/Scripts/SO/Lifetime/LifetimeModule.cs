using UnityEngine;


[CreateAssetMenu(fileName = "ParticleLifetime", menuName = "VFX/Particle Lifetime")]

public class LifetimeModule : ScriptableObject
{

    [Header("Lifetime")]
    [Tooltip("How long particles live before recycle, keep MIN and MAX correct way around")]
    public float minLifetime = 1f;
    public float maxLifetime = 5f;

    [Header("Recycle")]
    [Tooltip("Controls repeated recycling")]
    public bool respawn = true;

    [Header("Initial Age")]
    [Tooltip("Will particles start already staggered in time? Good to avoid visual sync")]
    public bool randomiseInitialAge = true;
    [Tooltip("Can be used like an explosion, controls initial particle age")]
    public bool burstOnStart = false;

}
