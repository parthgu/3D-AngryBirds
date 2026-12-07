using UnityEngine;

/// <summary>
/// A physics block spawned from a BlockDefinition. Reports hard knocks for feedback
/// and tells the game once when it has been knocked out of place.
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
public class Block : MonoBehaviour
{
    const float kMinImpactSpeed = 1.6f;
    const float kMaxImpactSpeed = 16f;
    const float kImpactCooldown = 0.12f;

    public BlockDefinition Definition { get; private set; }
    public Rigidbody Body { get; private set; }
    public bool Toppled { get; private set; }

    Vector3 mHomePosition;
    Quaternion mHomeRotation;
    float mNextImpactTime;

    /// <summary>Builds a block for <paramref name="definition"/> at the given pose.</summary>
    public static Block Spawn(BlockDefinition definition, Vector3 position, Quaternion rotation, Transform parent)
    {
        var go = new GameObject(definition.name);
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(position, rotation);

        go.AddComponent<MeshFilter>().sharedMesh = definition.mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = definition.material;

        var box = go.AddComponent<BoxCollider>();
        box.size = definition.size;
        box.sharedMaterial = definition.physicsMaterial;

        var body = go.AddComponent<Rigidbody>();
        body.mass = definition.mass;
        body.interpolation = RigidbodyInterpolation.Interpolate;

        var block = go.AddComponent<Block>();
        block.Definition = definition;
        block.Body = body;
        block.mHomePosition = position;
        block.mHomeRotation = rotation;
        // Stacks are placed exactly touching; start asleep so they stand until something hits them.
        body.Sleep();
        return block;
    }

    /// <summary>True once the block has moved or tipped far enough to count as knocked down.</summary>
    public bool CheckToppled()
    {
        if (Toppled) return false;
        bool moved = (transform.position - mHomePosition).sqrMagnitude > 1f;
        bool tipped = Quaternion.Angle(transform.rotation, mHomeRotation) > 35f;
        if (!moved && !tipped) return false;
        Toppled = true;
        return true;
    }

    void OnCollisionEnter(Collision collision)
    {
        if (Time.time < mNextImpactTime) return;
        var flow = GameFlow.Instance;
        if (flow == null) return;

        // The projectile reports its own hits; of two blocks, only one reports.
        Rigidbody other = collision.rigidbody;
        if (other != null)
        {
            if (other.GetComponent<Projectile>() != null) return;
            if (other.GetComponent<Block>() != null && other.GetHashCode() < Body.GetHashCode()) return;
        }

        float speed = collision.relativeVelocity.magnitude;
        if (speed < kMinImpactSpeed) return;
        mNextImpactTime = Time.time + kImpactCooldown;

        ContactPoint contact = collision.GetContact(0);
        flow.ReportImpact(new ImpactInfo
        {
            point = contact.point,
            normal = contact.normal,
            strength = Mathf.InverseLerp(kMinImpactSpeed, kMaxImpactSpeed, speed) * Mathf.Clamp01(Definition.mass / 1.5f),
            surface = other == null ? Surface.Of(collision.collider) : Definition.surface,
            fromProjectile = false
        });
    }
}
