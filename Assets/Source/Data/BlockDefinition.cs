using UnityEngine;

/// <summary>What a collision is made of, for choosing dust colour and default sounds.</summary>
public enum SurfaceKind { Wood, Stone, Ground, Metal, Soft, Brittle }

/// <summary>
/// One kind of building block: a shape made of a material. Levels place blocks by
/// referring to these, so a new shape or material is a new asset, not new code.
/// </summary>
[CreateAssetMenu(menuName = "Game/Block Definition", fileName = "Block")]
public class BlockDefinition : ScriptableObject
{
    [Tooltip("Stable id used by saved or shared level data.")]
    public string id = "block";
    [Tooltip("Width, height and depth in metres. The collider is this exact box.")]
    public Vector3 size = Vector3.one;
    [Tooltip("Rounded-box mesh built for this size.")]
    public Mesh mesh;
    public BlockMaterialDefinition material;

    public float Volume { get { return size.x * size.y * size.z; } }
    public float Mass { get { return Mathf.Max(0.05f, Volume * material.density); } }
    /// <summary>Damage the block takes before breaking. Grows with size, but slower than volume.</summary>
    public float Health { get { return material.strength * Mathf.Sqrt(Volume); } }
    public SurfaceKind Surface { get { return material.surface; } }
}
