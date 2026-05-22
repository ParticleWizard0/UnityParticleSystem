using UnityEngine;

//Helpful ref, enumeration types as bit flags:
//https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/builtin-types/enum

//Enums represent one option, while flage can represent comnbinable options
[System.Flags] //Flags allows enum values to be combined using bitwise operations
public enum ForceType
{

    //In powers of two so each occupies unique bit
    None = 0,
    Gravity = 1 << 0,
    Wind = 1 << 1,
    Drag = 1 << 2,
    Noise = 1 << 3, //Future

}

[CreateAssetMenu(fileName = "ParticleForces", menuName = "VFX/Particle Forces")]
public class ForcesModule : ScriptableObject
{

    public ForceType activeForces;

    public float gravityStrength;
    public Vector3 windDirection;
    public float windStrength;
    public float drag;

}
