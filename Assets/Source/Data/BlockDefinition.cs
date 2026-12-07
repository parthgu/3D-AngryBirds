using UnityEngine;

/// <summary>What a block makes when something hits it.</summary>
public enum SurfaceKind { Wood, Stone, Ground, Metal, Soft }

/// <summary>
/// One kind of building block: its shape, weight and look. Levels place blocks by
/// referring to these, so a new material or shape is a new asset, not new code.
/// </summary>
[CreateAssetMenu(menuName = "Game/Block Definition", fileName = "Block")]
public class BlockDefinition : ScriptableObject
{
    [Tooltip("Stable id used by saved or shared level data.")]
    public string id = "block";
    [Tooltip("Width, height and depth in metres. The collider is this exact box.")]
    public Vector3 size = Vector3.one;
    public float mass = 1f;
    [Tooltip("Rounded-box mesh built for this size.")]
    public Mesh mesh;
    public Material material;
    public PhysicsMaterial physicsMaterial;
    public SurfaceKind surface = SurfaceKind.Wood;
    [Tooltip("Points for knocking this block out of place.")]
    public int toppleScore = 50;
}
