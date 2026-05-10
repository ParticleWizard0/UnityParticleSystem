using UnityEngine;


[CreateAssetMenu(fileName = "ParticleAppearance", menuName = "VFX/Particle Appearance")]

public class AppearanceModule : ScriptableObject
{

    [Header("Texture")]
    public Texture2D particleTexture;

    [Header("Colour")]
    public Color startColour = Color.white;
    public Color endColour = new Color(1f, 1f, 1f, 0f);

}
