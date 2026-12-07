using UnityEngine;

/// <summary>
/// A target. It is knocked out by a direct hit from the projectile, by any impact
/// hard enough (a fall, a block landing on it), or by being knocked well clear of
/// where it stood. What it looks like is the prefab; this script only needs the
/// parts it animates.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class Enemy : MonoBehaviour
{
    const float kBumpSpeed = 1.5f;
    const float kOutOfWorldY = -6f;
    /// <summary>A target sent this far from where it stood is out, so none survives by rolling off out of reach.</summary>
    const float kSentPackingDistance = 3.5f;

    [Tooltip("The part that bobs and looks around while standing still.")]
    [SerializeField] Transform visual;
    [Tooltip("Optional: something that sways, such as a tail.")]
    [SerializeField] Transform sway;

    public EnemyDefinition Definition { get; private set; }
    public Rigidbody Body { get; private set; }
    public bool Defeated { get; private set; }

    float mPhase;
    float mWobble;
    Vector3 mVisualHome;
    Vector3 mHome;
    Quaternion mSwayHome = Quaternion.identity;

    void Awake()
    {
        Body = GetComponent<Rigidbody>();
        Body.interpolation = RigidbodyInterpolation.Interpolate;
        mPhase = Random.value * 10f;
        if (visual != null) mVisualHome = visual.localPosition;
        if (sway != null) mSwayHome = sway.localRotation;
    }

    public void Init(EnemyDefinition definition)
    {
        Definition = definition;
        mHome = Body.position;
        Body.Sleep();
    }

    // On the physics step, so the same shot always knocks out the same targets at the same moment.
    void FixedUpdate()
    {
        if (Defeated || Definition == null || Body.IsSleeping()) return;
        Vector3 position = Body.position;
        if (position.y < kOutOfWorldY || (position - mHome).sqrMagnitude > kSentPackingDistance * kSentPackingDistance)
            Defeat(position);
    }

    void Update()
    {
        if (!Defeated) Animate();
    }

    // Idle life: a slow breathing bob, a glance left and right, and a wobble after a knock.
    void Animate()
    {
        if (visual == null) return;
        float t = Time.time + mPhase;
        mWobble = Ease.Damp(mWobble, 0f, 4f, Time.deltaTime);
        bool calm = Body.IsSleeping() || Body.linearVelocity.sqrMagnitude < 0.05f;
        float bob = calm ? Mathf.Sin(t * 2.2f) * 0.02f : 0f;
        float squash = 1f + bob - mWobble * 0.18f * Mathf.Sin(Time.time * 38f);
        visual.localPosition = mVisualHome + Vector3.up * bob;
        visual.localScale = new Vector3(2f - squash, squash, 2f - squash);
        if (calm) visual.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * 0.7f) * 14f, 0f);
        if (sway != null)
            sway.localRotation = mSwayHome * Quaternion.Euler(mWobble * 20f * Mathf.Sin(Time.time * 30f), Mathf.Sin(t * 1.9f) * 16f, Mathf.Cos(t * 2.3f) * 5f);
    }

    void OnCollisionEnter(Collision collision)
    {
        if (Defeated || Definition == null) return;
        float speed = collision.relativeVelocity.magnitude;
        bool byProjectile = collision.rigidbody != null && collision.rigidbody.GetComponent<Projectile>() != null;
        float needed = byProjectile ? Definition.projectileKnockoutSpeed : Definition.knockoutSpeed;
        Vector3 point = collision.GetContact(0).point;

        if (speed >= needed)
        {
            Defeat(point);
        }
        else if (speed >= kBumpSpeed)
        {
            mWobble = 1f;
            GameFlow.Instance?.ReportImpact(new ImpactInfo
            {
                point = point,
                normal = collision.GetContact(0).normal,
                strength = Mathf.InverseLerp(kBumpSpeed, needed, speed) * 0.5f,
                surface = SurfaceKind.Soft,
                fromProjectile = false
            });
        }
    }

    public void Defeat(Vector3 at)
    {
        if (Defeated) return;
        Defeated = true;
        // Gone from the physics world at once, not at the end of the frame.
        Body.detectCollisions = false;
        GameFlow.Instance?.ReportEnemyDefeated(this, at);
        Destroy(gameObject);
    }
}
