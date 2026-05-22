using UnityEngine;

public enum ParticleBlendMode
{

    Alpha,
    Additive,
    AlphaAdditive

}

[CreateAssetMenu(fileName = "ParticleAppearance", menuName = "VFX/Particle Appearance")]
public class AppearanceModule : ScriptableObject
{
    [Header("Blend")]
    [Tooltip("Alpha for dust / smoke, additive for magic / energy, AA for sparks / explosions")]
    public ParticleBlendMode blendMode = ParticleBlendMode.Additive;

    [Header("Texture")]
    [Tooltip("Use textures with less transparent space for overdraw reduction")]
    public Texture2D particleTexture;
    public Vector2 textureScrollSpeed;

    [Header("Colour")]
    public Color startColour = Color.white;
    public Color endColour = new Color(1f, 1f, 1f, 0f);

    [Header("Size")]
    //Keep low to reduce overdraw
    public float minSize = 0.05f;
    public float maxSize = 0.15f;

    [Header("Stretching")]
    public bool stretchByVelocity = false;
    public float stretchAmount = 0.1f;
    public float maxStretch = 1.0f;


}
