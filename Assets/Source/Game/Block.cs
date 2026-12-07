using System.Collections;
using UnityEngine;

/// <summary>
/// A physics block spawned from a BlockDefinition. It takes damage from hard
/// impacts and breaks when its health runs out, reports knocks for feedback, and
/// tells the game once when it has been knocked out of place.
/// </summary>
[RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
public class Block : MonoBehaviour
{
    const float kMinImpactSpeed = 1.6f;
    const float kMaxImpactSpeed = 16f;
    const float kImpactCooldown = 0.12f;

    static readonly int kBaseColorId = Shader.PropertyToID("_BaseColor");
    static readonly int kEmissionId = Shader.PropertyToID("_EmissionColor");
    static MaterialPropertyBlock sBlock;

    public BlockDefinition Definition { get; private set; }
    public Rigidbody Body { get; private set; }
    public bool Toppled { get; private set; }
    public bool Broken { get; private set; }
    /// <summary>1 when untouched, 0 when about to break.</summary>
    public float HealthFraction { get { return Mathf.Clamp01(mHealth / mMaxHealth); } }

    Vector3 mHomePosition;
    Quaternion mHomeRotation;
    float mNextImpactTime;
    float mHealth;
    float mMaxHealth;
    Renderer mRenderer;
    Color mBaseColor;
    Coroutine mFlash;

    /// <summary>Builds a block for <paramref name="definition"/> at the given pose.</summary>
    public static Block Spawn(BlockDefinition definition, Vector3 position, Quaternion rotation, Transform parent)
    {
        var go = new GameObject(definition.name);
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(position, rotation);

        BlockMaterialDefinition material = definition.material;
        go.AddComponent<MeshFilter>().sharedMesh = definition.mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material.material;

        var box = go.AddComponent<BoxCollider>();
        box.size = definition.size;
        box.sharedMaterial = material.physicsMaterial;

        var body = go.AddComponent<Rigidbody>();
        body.mass = definition.Mass;
        body.interpolation = RigidbodyInterpolation.Interpolate;

        var block = go.AddComponent<Block>();
        block.Definition = definition;
        block.Body = body;
        block.mRenderer = renderer;
        block.mBaseColor = material.material.GetColor(kBaseColorId);
        block.mHomePosition = position;
        block.mHomeRotation = rotation;
        block.mMaxHealth = block.mHealth = definition.Health;
        // Stacks are placed exactly touching; start asleep so they stand until something hits them.
        body.Sleep();
        return block;
    }

    /// <summary>True once the block has moved or tipped far enough to count as knocked down.</summary>
    public bool CheckToppled()
    {
        if (Toppled || Broken) return false;
        bool moved = (transform.position - mHomePosition).sqrMagnitude > 1f;
        bool tipped = Quaternion.Angle(transform.rotation, mHomeRotation) > 35f;
        if (!moved && !tipped) return false;
        Toppled = true;
        return true;
    }

    void OnCollisionEnter(Collision collision)
    {
        if (Broken) return;
        var flow = GameFlow.Instance;
        if (flow == null) return;

        Rigidbody other = collision.rigidbody;
        Projectile projectile = other != null ? other.GetComponent<Projectile>() : null;
        ContactPoint contact = collision.GetContact(0);

        // Damage first: a block that breaks needs no knock sound of its own.
        BlockMaterialDefinition material = Definition.material;
        if (!material.unbreakable)
        {
            float damage = collision.impulse.magnitude - material.damageThreshold;
            if (projectile != null) damage *= projectile.DamageScale;
            if (damage > 0f)
            {
                mHealth -= damage;
                if (mHealth <= 0f)
                {
                    Break(contact.point, projectile);
                    return;
                }
                ShowDamage();
            }
        }

        if (Time.time < mNextImpactTime) return;
        // The projectile reports its own hits; of two blocks, only one reports.
        if (projectile != null) return;
        if (other != null && other.GetComponent<Block>() != null && other.GetHashCode() < Body.GetHashCode()) return;

        float speed = collision.relativeVelocity.magnitude;
        if (speed < kMinImpactSpeed) return;
        mNextImpactTime = Time.time + kImpactCooldown;

        flow.ReportImpact(new ImpactInfo
        {
            point = contact.point,
            normal = contact.normal,
            strength = Mathf.InverseLerp(kMinImpactSpeed, kMaxImpactSpeed, speed) * Mathf.Clamp01(Definition.Mass / 1.5f),
            surface = other == null ? Surface.Of(collision.collider) : Definition.Surface,
            material = other == null ? null : material,
            fromProjectile = false
        });
    }

    void Break(Vector3 at, Projectile projectile)
    {
        Broken = true;
        // Destroy only takes effect at the end of the frame; stop being solid now, so nothing
        // collides with a block that has already gone.
        Body.detectCollisions = false;
        mRenderer.enabled = false;
        GameFlow.Instance.ReportBlockBroken(this, at, projectile != null);
        if (projectile != null) projectile.OnBrokeBlock(this);
        Destroy(gameObject);
    }

    // A damaged block darkens in steps and flashes when hit, so the player can read how close it is.
    void ShowDamage()
    {
        if (mFlash != null) StopCoroutine(mFlash);
        mFlash = StartCoroutine(Flash());
    }

    IEnumerator Flash()
    {
        Apply(0.55f);
        yield return new WaitForSeconds(0.07f);
        Apply(0f);
        mFlash = null;
    }

    void Apply(float flash)
    {
        if (sBlock == null) sBlock = new MaterialPropertyBlock();
        int stage = HealthFraction > 0.66f ? 0 : HealthFraction > 0.33f ? 1 : 2;
        Color color = Color.Lerp(mBaseColor, mBaseColor * 0.62f, stage * 0.5f);
        color.a = 1f;
        sBlock.SetColor(kBaseColorId, color);
        sBlock.SetColor(kEmissionId, new Color(flash, flash, flash, 1f));
        mRenderer.SetPropertyBlock(sBlock);
    }
}
