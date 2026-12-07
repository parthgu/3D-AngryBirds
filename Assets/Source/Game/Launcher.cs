using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// The striker: a jointed arm built from the project's own SceneNode hierarchy, on a
/// turntable. Aiming turns the turntable node and winds the arm's joints back;
/// releasing whips the arm forward and the hammer knocks the projectile off its tee.
/// This class only sets node rotations. TheWorld composes the matrices and NodeShader draws them.
/// </summary>
[DefaultExecutionOrder(-50)]
public class Launcher : MonoBehaviour
{
    [Header("Scene nodes")]
    [Tooltip("The turntable. Its Y rotation is the aim direction.")]
    [SerializeField] SceneNode turntable;
    [Tooltip("The arm joints, base first. Each one bends back as the shot is wound up.")]
    [SerializeField] SceneNode[] joints;
    [Tooltip("Y rotation of the turntable when aiming straight down the range.")]
    [SerializeField] float turntableRestYaw = 90f;

    [Header("Tee")]
    [Tooltip("Where the projectile sits, in the turntable's space (z is forward).")]
    [SerializeField] Vector3 teeOffset = new Vector3(0f, 6.6f, 1.75f);
    [Tooltip("Projectile radius the tee height was set for; smaller or larger ones are seated to match.")]
    [SerializeField] float seatRadius = 0.75f;

    [Header("Aim")]
    [SerializeField] float maxYaw = 36f;
    [SerializeField] float minSpeed = 11f;
    [SerializeField] float maxSpeed = 33f;
    [Tooltip("Launch angle above the horizon at the lightest pull.")]
    [SerializeField] float softElevation = 47f;
    [Tooltip("Launch angle above the horizon at full pull.")]
    [SerializeField] float hardElevation = 20f;
    [Tooltip("Pulls weaker than this are treated as a cancelled shot.")]
    [SerializeField] float minPowerToFire = 0.12f;
    [SerializeField] float aimSharpness = 18f;

    [Header("Arm")]
    [Tooltip("Degrees each joint bends back at full power.")]
    [SerializeField] float maxBendPerJoint = 26f;
    [SerializeField] float swingSeconds = 0.11f;
    [SerializeField] float followThroughDegrees = 9f;

    public float Yaw { get; private set; }
    public float Power { get; private set; }
    public bool Aiming { get; private set; }
    public bool Swinging { get; private set; }
    public Projectile Loaded { get; private set; }
    /// <summary>What is on the tee, or what was last fired from it.</summary>
    public ProjectileDefinition LoadedDefinition { get; private set; }
    public float MaxYaw { get { return maxYaw; } }
    public float MinPowerToFire { get { return minPowerToFire; } }
    public bool CanAim { get { return Loaded != null && !Swinging; } }

    /// <summary>Raised whenever the aim moves, with yaw in degrees and power 0..1.</summary>
    public event Action<float, float> AimChanged;
    public event Action AimStarted;
    /// <summary>True when the pull was released hard enough to fire.</summary>
    public event Action<bool> AimEnded;
    public event Action<Projectile, Vector3> Fired;
    public event Action<Projectile> Loading;

    float mTargetYaw;
    float mTargetPower;
    float mBend;
    float mSeatLift;

    Quaternion AimRotation { get { return Quaternion.Euler(0f, Yaw, 0f); } }

    /// <summary>World position of the projectile on the tee for the current aim.</summary>
    public Vector3 TeePosition
    {
        get { return turntable.transform.position + AimRotation * new Vector3(teeOffset.z, teeOffset.y + mSeatLift, -teeOffset.x); }
    }

    /// <summary>Where the projectile would sit for a given aim direction in degrees.</summary>
    public Vector3 TeePositionFor(float yaw)
    {
        return turntable.transform.position + Quaternion.Euler(0f, yaw, 0f) * new Vector3(teeOffset.z, teeOffset.y + mSeatLift, -teeOffset.x);
    }

    /// <summary>Unit vector the range runs along when the aim is centred.</summary>
    public Vector3 RangeForward { get { return Vector3.right; } }

    public Vector3 BasePosition { get { return turntable.transform.position; } }

    /// <summary>Velocity the projectile would leave with for the given aim.</summary>
    public Vector3 VelocityFor(float yaw, float power)
    {
        float elevation = Mathf.Lerp(softElevation, hardElevation, power);
        float speed = Mathf.Lerp(minSpeed, maxSpeed, power);
        if (LoadedDefinition != null) speed *= LoadedDefinition.speedScale;
        Vector3 direction = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(0f, 0f, elevation) * Vector3.right;
        return direction * speed;
    }

    public Vector3 LaunchVelocity { get { return VelocityFor(Yaw, Power); } }

    void Start()
    {
        ApplyPose();
    }

    // ---- Loading ------------------------------------------------------------

    /// <summary>Puts a fresh projectile on the tee.</summary>
    public void Load(ProjectileDefinition definition)
    {
        mTargetYaw = 0f;
        mTargetPower = 0f;
        mSeatLift = definition.radius - seatRadius;
        Loaded = Instantiate(definition.prefab, TeePosition, AimRotation * Quaternion.LookRotation(Vector3.right));
        Loaded.Init(definition);
        LoadedDefinition = definition;
        Loading?.Invoke(Loaded);
    }

    // ---- Aiming (driven by AimPad, or by anything else that calls these) ------

    public void BeginAim()
    {
        if (!CanAim) return;
        Aiming = true;
        AimStarted?.Invoke();
    }

    /// <param name="yawAmount">-1 (full left) to 1 (full right).</param>
    /// <param name="power">0 to 1.</param>
    public void SetAim(float yawAmount, float power)
    {
        if (!Aiming) return;
        mTargetYaw = Mathf.Clamp(yawAmount, -1f, 1f) * maxYaw;
        mTargetPower = Mathf.Clamp01(power);
    }

    /// <summary>Lets go. Fires if the pull was strong enough, otherwise relaxes the arm.</summary>
    public bool Release()
    {
        if (!Aiming) return false;
        Aiming = false;
        bool fire = mTargetPower >= minPowerToFire && Loaded != null;
        AimEnded?.Invoke(fire);
        if (fire)
        {
            // Commit to exactly what the preview showed.
            Yaw = mTargetYaw;
            Power = mTargetPower;
            StartCoroutine(Swing());
        }
        else
        {
            mTargetPower = 0f;
        }
        return fire;
    }

    public void CancelAim()
    {
        if (!Aiming) return;
        Aiming = false;
        mTargetPower = 0f;
        AimEnded?.Invoke(false);
    }

    // ---- The swing ----------------------------------------------------------

    IEnumerator Swing()
    {
        Swinging = true;
        float startBend = Power * maxBendPerJoint;
        Vector3 velocity = LaunchVelocity;
        Projectile projectile = Loaded;

        // Whip forward; faster for a harder shot.
        float seconds = Mathf.Lerp(swingSeconds * 1.5f, swingSeconds, Power);
        yield return Ease.Tween(seconds, t => mBend = Mathf.Lerp(startBend, 0f, t), Ease.InCubic, false);

        Loaded = null;
        if (projectile != null)
        {
            projectile.transform.position = TeePosition;
            projectile.Launch(velocity);
            Fired?.Invoke(projectile, velocity);
            GameFlow.Instance?.NotifyLaunched(projectile);
        }

        // Follow through past upright, then spring back.
        float through = -followThroughDegrees * Mathf.Lerp(0.5f, 1f, Power);
        yield return Ease.Tween(0.06f, t => mBend = Mathf.Lerp(0f, through, t), Ease.OutCubic, false);
        yield return Ease.Tween(0.55f, t => mBend = Mathf.LerpUnclamped(through, 0f, t), Ease.OutElastic, false);

        mBend = 0f;
        mTargetPower = 0f;
        Power = 0f;
        Swinging = false;
    }

    void Update()
    {
        if (!Swinging)
        {
            float dt = Time.deltaTime;
            float yaw = Ease.Damp(Yaw, mTargetYaw, aimSharpness, dt);
            float power = Ease.Damp(Power, mTargetPower, Aiming ? aimSharpness : 9f, dt);
            if (Mathf.Abs(yaw - Yaw) > 0.0005f || Mathf.Abs(power - Power) > 0.0005f)
            {
                Yaw = yaw;
                Power = power;
                AimChanged?.Invoke(Yaw, Power);
            }
            mBend = Power * maxBendPerJoint;
        }

        ApplyPose();

        if (Loaded != null)
        {
            Loaded.transform.SetPositionAndRotation(TeePosition, Quaternion.LookRotation(LaunchVelocity.normalized, Vector3.up));
        }
    }

    void ApplyPose()
    {
        turntable.transform.localRotation = Quaternion.Euler(0f, turntableRestYaw + Yaw, 0f);
        for (int i = 0; i < joints.Length; i++)
        {
            joints[i].transform.localRotation = Quaternion.Euler(-mBend, 0f, 0f);
        }
    }
}
