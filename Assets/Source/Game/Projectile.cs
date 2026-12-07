using System.Collections;
using UnityEngine;

/// <summary>
/// The thing the launcher throws. It waits on the tee, flies nose-first, reports
/// what it hits, and says when the shot is spent.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class Projectile : MonoBehaviour
{
    const float kMinImpactSpeed = 1.2f;
    const float kMaxImpactSpeed = 26f;
    const float kRestSpeed = 1f;
    const float kRestSeconds = 0.4f;
    const float kMaxSecondsAfterHit = 3.5f;
    const float kMaxFlightSeconds = 9f;
    const float kOutOfWorldY = -8f;

    [SerializeField] Transform visual;
    [SerializeField] TrailRenderer trail;
    [SerializeField] ParticleSystem flightSparks;

    public Rigidbody Body { get; private set; }
    public ProjectileDefinition Definition { get; private set; }
    public bool Launched { get; private set; }
    public bool HasHit { get; private set; }
    /// <summary>True once the shot can do no more: it has come to rest, left the world, or timed out.</summary>
    public bool IsSpent { get; private set; }
    public float Speed { get { return Body.linearVelocity.magnitude; } }
    /// <summary>Seconds since the first thing it hit; zero while still in the air.</summary>
    public float TimeSinceHit { get { return mTimeSinceHit; } }

    float mFlightTime;
    float mTimeSinceHit;
    float mRestTime;
    float mNextImpactTime;
    Coroutine mSquash;

    void Awake()
    {
        Body = GetComponent<Rigidbody>();
        Body.isKinematic = true;
        Body.interpolation = RigidbodyInterpolation.Interpolate;
        Body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        if (trail != null) trail.emitting = false;
    }

    public void Init(ProjectileDefinition definition)
    {
        Definition = definition;
        Body.mass = definition.mass;
        StartCoroutine(PopIn());
    }

    IEnumerator PopIn()
    {
        if (visual == null) yield break;
        yield return Ease.Tween(0.35f, t => visual.localScale = Vector3.one * t, Ease.OutBack, false);
    }

    /// <summary>Lets go of the tee with the given velocity.</summary>
    public void Launch(Vector3 velocity)
    {
        Launched = true;
        Body.isKinematic = false;
        Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        Body.linearVelocity = velocity;
        transform.rotation = Quaternion.LookRotation(velocity.normalized, Vector3.up);
        if (trail != null)
        {
            trail.Clear();
            trail.emitting = true;
        }
        if (flightSparks != null) flightSparks.Play();
        Squash(new Vector3(0.75f, 0.75f, 1.5f), 0.25f);
    }

    void FixedUpdate()
    {
        if (!Launched || IsSpent) return;
        mFlightTime += Time.fixedDeltaTime;
        Vector3 velocity = Body.linearVelocity;

        if (!HasHit)
        {
            // Fly nose-first along the arc until the first hit; after that physics tumbles it.
            if (velocity.sqrMagnitude > 0.01f)
                Body.MoveRotation(Quaternion.LookRotation(velocity.normalized, Vector3.up));
        }
        else
        {
            mTimeSinceHit += Time.fixedDeltaTime;
            mRestTime = velocity.magnitude < kRestSpeed ? mRestTime + Time.fixedDeltaTime : 0f;
        }

        if (mRestTime >= kRestSeconds || mTimeSinceHit >= kMaxSecondsAfterHit ||
            mFlightTime >= kMaxFlightSeconds || transform.position.y < kOutOfWorldY)
        {
            IsSpent = true;
            if (flightSparks != null) flightSparks.Stop();
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        if (!Launched) return;
        if (!HasHit)
        {
            HasHit = true;
            if (flightSparks != null) flightSparks.Stop();
        }

        float speed = collision.relativeVelocity.magnitude;
        if (speed < kMinImpactSpeed || Time.time < mNextImpactTime) return;
        mNextImpactTime = Time.time + 0.06f;

        ContactPoint contact = collision.GetContact(0);
        float strength = Mathf.InverseLerp(kMinImpactSpeed, kMaxImpactSpeed, speed);
        GameFlow.Instance?.ReportImpact(new ImpactInfo
        {
            point = contact.point,
            normal = contact.normal,
            strength = strength,
            surface = Surface.Of(collision.collider),
            fromProjectile = true
        });
        Squash(Vector3.Lerp(Vector3.one, new Vector3(1.3f, 0.65f, 1.3f), strength), 0.22f);
    }

    void Squash(Vector3 from, float seconds)
    {
        if (visual == null) return;
        if (mSquash != null) StopCoroutine(mSquash);
        mSquash = StartCoroutine(Ease.Tween(seconds, t => visual.localScale = Vector3.LerpUnclamped(from, Vector3.one, t), Ease.OutElastic, false));
    }

    /// <summary>Takes the spent projectile off the field with a little shrink.</summary>
    public void Retire()
    {
        if (trail != null) trail.emitting = false;
        StartCoroutine(RetireRoutine());
    }

    IEnumerator RetireRoutine()
    {
        Vector3 start = transform.localScale;
        yield return Ease.Tween(0.25f, t => transform.localScale = start * (1f - t), Ease.InCubic, false);
        Destroy(gameObject);
    }
}
