using UnityEngine;

[CreateAssetMenu(fileName = "ParticleSystemPreset", menuName = "VFX/Particle System Preset")]
public class ParticleSystemPreset : ScriptableObject
{

    [Header("Core")]
    //Fixed particle pool system, its allocated once, particles are only ever reused
    public int particleCount = 1000;
    public ComputeShader computeShader;
    public Material renderMaterial;

    [Header("Modules")]
    public AppearanceModule appearanceModule;
    public LifetimeModule lifetimeModule;
    public EmissionModule emissionModule;
    public DirectionModule directionModule;
    public ForcesModule forcesModule;

    [Header("Startup")]
    public int prewarmSteps = 5;


}

