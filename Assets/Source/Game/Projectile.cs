using System.Collections;
using UnityEngine;

/// <summary>
/// The thing the launcher throws. It waits on the tee, flies nose-first, can use
/// its one ability when the player taps, reports what it hits, and says when the
/// shot is spent. What it looks like is the prefab; how it behaves is its definition.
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

    [Tooltip("The part that squashes, spins and pops in.")]
    [SerializeField] Transform visual;
    [Tooltip("Optional: these flap while it flies.")]
    [SerializeField] Transform[] wings;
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
    public float FlightTime { get { return mFlightTime; } }
    public bool AbilityUsed { get; private set; }
    /// <summary>Set by the game: true when nothing in the level is moving.</summary>
    public System.Func<bool> WorldQuiet { get; set; }
    /// <summary>How long after landing a shot waits before a quiet level ends it.</summary>
    public float QuietSeconds { get; set; } = 1f;
    /// <summary>True while a tap would do something.</summary>
    public bool AbilityAvailable
    {
        get { return Launched && !AbilityUsed && !HasHit && !IsSpent && Definition != null && Definition.ability != AbilityKind.None; }
    }
    public bool Drilling { get { return mDrillTime > 0f; } }
    /// <summary>Multiplier on the damage this projectile's impacts do to blocks right now.</summary>
    public float DamageScale
    {
        get
        {
            float scale = Definition != null ? Definition.impactDamage : 1f;
            if (mDrillTime > 0f) scale *= Definition.drillDamage;
            else if (mDiving) scale *= Definition.diveDamage;
            return scale;
        }
    }

    float mFlightTime;
    float mTimeSinceHit;
    float mRestTime;
    float mNextImpactTime;
    float mDrillTime;
    bool mDiving;
    float mSpin;
    float mFlap;
    Vector3 mVelocityBeforeStep;
    Vector3 mDrillVelocity;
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
        mVelocityBeforeStep = velocity;
        transform.rotation = Quaternion.LookRotation(velocity.normalized, Vector3.up);
        if (trail != null)
        {
            trail.Clear();
            trail.emitting = true;
        }
        if (flightSparks != null) flightSparks.Play();
        Squash(new Vector3(0.75f, 0.75f, 1.5f), 0.25f);
    }

    // ---- The ability -----------------------------------------------------------

    /// <summary>Uses the one ability, if it has one left. Returns true if something happened.</summary>
    public bool UseAbility()
    {
        if (!AbilityAvailable) return false;
        AbilityUsed = true;
        Vector3 velocity = AbilityMath.VelocityAfter(Definition, Body.linearVelocity);
        Body.linearVelocity = velocity;
        mVelocityBeforeStep = velocity;

        switch (Definition.ability)
        {
            case AbilityKind.Flap:
                mFlap = 1f;
                Squash(new Vector3(1.25f, 0.8f, 1f), 0.3f);
                break;
            case AbilityKind.Drill:
                mDrillTime = Definition.drillSeconds;
                mDrillVelocity = velocity;
                Body.useGravity = false;
                break;
            case AbilityKind.Dive:
                mDiving = true;
                Squash(new Vector3(0.7f, 0.7f, 1.6f), 0.3f);
                break;
        }
        return true;
    }

    /// <summary>Called by a block this projectile has just broken: carry on through it.</summary>
    public void OnBrokeBlock(Block block)
    {
        float keep = mDrillTime > 0f ? Definition.drillPunchThrough : block.Definition.material.punchThrough;
        Vector3 through = (mDrillTime > 0f ? mDrillVelocity : mVelocityBeforeStep) * keep;
        Body.linearVelocity = through;
        Body.angularVelocity *= 0.3f;
        mVelocityBeforeStep = through;
        if (mDrillTime > 0f) mDrillVelocity = through;
    }

    void EndDrill()
    {
        if (mDrillTime <= 0f) return;
        mDrillTime = 0f;
        Body.useGravity = true;
    }

    // ---- Flight ------------------------------------------------------------------

    void FixedUpdate()
    {
        if (!Launched || IsSpent) return;
        mFlightTime += Time.fixedDeltaTime;
        Vector3 velocity = Body.linearVelocity;
        mVelocityBeforeStep = velocity;

        if (mDrillTime > 0f)
        {
            mDrillTime -= Time.fixedDeltaTime;
            if (mDrillTime <= 0f || velocity.magnitude < 6f) EndDrill();
        }

        if (!HasHit || mDrillTime > 0f)
        {
            // Fly nose-first along the arc until the first hit; after that physics tumbles it.
            if (velocity.sqrMagnitude > 0.01f)
                Body.MoveRotation(Quaternion.LookRotation(velocity.normalized, Vector3.up));
        }
        if (HasHit)
        {
            mTimeSinceHit += Time.fixedDeltaTime;
            mRestTime = velocity.magnitude < kRestSpeed ? mRestTime + Time.fixedDeltaTime : 0f;
        }

        // A shot that has landed is also over once nothing it could still affect is moving
        // (a miss rolling away across the grass).
        bool quiet = HasHit && mTimeSinceHit > QuietSeconds && WorldQuiet != null && WorldQuiet();
        if (quiet || mRestTime >= kRestSeconds || mTimeSinceHit >= kMaxSecondsAfterHit ||
            mFlightTime >= kMaxFlightSeconds || transform.position.y < kOutOfWorldY)
        {
            IsSpent = true;
            EndDrill();
            if (flightSparks != null) flightSparks.Stop();
            // A spent projectile leaves the physics world here, on the physics step, so the same
            // shot always leaves the pile in the same state whatever the frame rate.
            Body.detectCollisions = false;
            Body.isKinematic = true;
        }
    }

    // Look only: wings beat in flight, the body spins while drilling.
    void Update()
    {
        if (!Launched) return;
        float dt = Time.deltaTime;
        if (visual != null)
        {
            mSpin = mDrillTime > 0f ? mSpin + 1400f * dt : Mathf.MoveTowardsAngle(mSpin, 0f, 900f * dt);
            visual.localRotation = Quaternion.Euler(0f, 0f, mSpin);
        }
        if (wings != null && wings.Length > 0)
        {
            mFlap = Mathf.MoveTowards(mFlap, 0f, dt * 2.5f);
            bool folded = HasHit || mDiving || mDrillTime > 0f;
            float beat = folded ? 0f : Mathf.Sin(Time.time * 34f) * (18f + 50f * mFlap) + 12f;
            for (int i = 0; i < wings.Length; i++)
            {
                if (wings[i] == null) continue;
                float side = i % 2 == 0 ? 1f : -1f;
                wings[i].localRotation = Quaternion.Euler(0f, 0f, side * beat);
            }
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
        mDiving = false;

        float speed = collision.relativeVelocity.magnitude;
        if (speed < kMinImpactSpeed || Time.time < mNextImpactTime) return;
        mNextImpactTime = Time.time + 0.06f;

        // Drilling only keeps going through things that break.
        Block block = collision.collider.GetComponent<Block>();
        if (mDrillTime > 0f && (block == null || block.Definition.material.unbreakable)) EndDrill();

        ContactPoint contact = collision.GetContact(0);
        float strength = Mathf.InverseLerp(kMinImpactSpeed, kMaxImpactSpeed, speed);
        GameFlow.Instance?.ReportImpact(new ImpactInfo
        {
            point = contact.point,
            normal = contact.normal,
            strength = strength,
            surface = Surface.Of(collision.collider),
            material = block != null ? block.Definition.material : null,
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
        Body.detectCollisions = false;
        Body.isKinematic = true;
        StartCoroutine(RetireRoutine());
    }

    IEnumerator RetireRoutine()
    {
        Vector3 start = transform.localScale;
        yield return Ease.Tween(0.25f, t => transform.localScale = start * (1f - t), Ease.InCubic, false);
        Destroy(gameObject);
    }
}
