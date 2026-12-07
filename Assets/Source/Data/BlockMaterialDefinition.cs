using UnityEngine;

/// <summary>
/// What a block is made of: how heavy and how tough it is, what it looks and sounds
/// like, and what breaking it is worth. A block is a shape made of one of these.
/// </summary>
[CreateAssetMenu(menuName = "Game/Block Material", fileName = "BlockMaterial")]
public class BlockMaterialDefinition : ScriptableObject
{
    [Tooltip("Stable id used by saved or shared level data.")]
    public string id = "wood";
    public string displayName = "Wood";

    [Header("Look and sound")]
    public Material material;
    [Tooltip("Colour of the pieces it breaks into.")]
    public Color debrisColor = Color.white;
    public SurfaceKind surface = SurfaceKind.Wood;
    public AudioClip[] impactSounds;
    public AudioClip breakSound;

    [Header("Physics")]
    [Tooltip("Mass in kilograms per cubic metre of block.")]
    public float density = 0.64f;
    public PhysicsMaterial physicsMaterial;

    [Header("Damage")]
    [Tooltip("Blocks of this material never break.")]
    public bool unbreakable;
    [Tooltip("Damage a one cubic metre block takes before it breaks. Bigger blocks take more.")]
    public float strength = 45f;
    [Tooltip("Impacts with less impulse than this do no damage.")]
    public float damageThreshold = 5f;
    [Tooltip("Share of its speed a projectile keeps when it breaks a block of this material.")]
    [Range(0f, 1f)] public float punchThrough = 0.45f;

    [Header("Score")]
    public int breakScore = 150;
    public int toppleScore = 50;
}
