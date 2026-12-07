using UnityEngine;

/// <summary>
/// A tin bot. It is knocked out by a direct hit from the projectile or by any
/// impact hard enough (a fall, a block landing on it).
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class Enemy : MonoBehaviour
{
    const float kBumpSpeed = 1.5f;
    const float kOutOfWorldY = -6f;

    [Tooltip("The part that bobs and looks around while the bot is standing still.")]
    [SerializeField] Transform visual;
    [SerializeField] Transform antenna;

    public EnemyDefinition Definition { get; private set; }
    public Rigidbody Body { get; private set; }
    public bool Defeated { get; private set; }

    float mPhase;
    float mWobble;
    Vector3 mVisualHome;

    void Awake()
    {
        Body = GetComponent<Rigidbody>();
        Body.interpolation = RigidbodyInterpolation.Interpolate;
        mPhase = Random.value * 10f;
        if (visual != null) mVisualHome = visual.localPosition;
    }

    public void Init(EnemyDefinition definition)
    {
        Definition = definition;
        Body.Sleep();
    }

    void Update()
    {
        if (Defeated) return;
        if (transform.position.y < kOutOfWorldY)
        {
            Defeat(transform.position);
            return;
        }
        Animate();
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
        if (antenna != null)
            antenna.localRotation = Quaternion.Euler(Mathf.Sin(t * 3.1f) * 6f + mWobble * 30f * Mathf.Sin(Time.time * 30f), 0f, Mathf.Cos(t * 2.3f) * 6f);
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
                surface = SurfaceKind.Metal,
                fromProjectile = false
            });
        }
    }

    public void Defeat(Vector3 at)
    {
        if (Defeated) return;
        Defeated = true;
        GameFlow.Instance?.ReportEnemyDefeated(this, at);
        Destroy(gameObject);
    }
}
