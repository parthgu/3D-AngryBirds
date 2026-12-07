using UnityEngine;

/// <summary>Marks a collider that is not a block (ground, launcher) with what it is made of.</summary>
public class Surface : MonoBehaviour
{
    public SurfaceKind kind = SurfaceKind.Ground;

    /// <summary>What the other side of a collision is made of.</summary>
    public static SurfaceKind Of(Collider collider)
    {
        if (collider == null) return SurfaceKind.Ground;
        if (collider.TryGetComponent(out Block block)) return block.Definition.surface;
        if (collider.TryGetComponent(out Surface surface)) return surface.kind;
        if (collider.GetComponentInParent<Enemy>() != null) return SurfaceKind.Metal;
        return SurfaceKind.Ground;
    }
}
