using Unity.Cinemachine;
using UnityEngine;

/// <summary>
/// Chooses the shot. Four Cinemachine cameras, one live at a time, and the brain
/// blends between them: a slow orbit for the menu, an over-the-shoulder view for
/// aiming, a chase view for the flight, and a three-quarter view that settles on
/// whatever the shot hit. Screen shake goes through a Cinemachine impulse.
/// </summary>
[DefaultExecutionOrder(40)]
public class CameraDirector : MonoBehaviour
{
    [SerializeField] GameFlow flow;
    [SerializeField] Launcher launcher;
    [SerializeField] LevelBuilder builder;
    [SerializeField] Camera mainCamera;
    [SerializeField] CinemachineBrain brain;
    [SerializeField] CinemachineCamera titleCamera;
    [SerializeField] CinemachineCamera aimCamera;
    [SerializeField] CinemachineCamera followCamera;
    [SerializeField] CinemachineCamera resultCamera;
    [SerializeField] CinemachineImpulseSource impulse;

    [Header("Lens")]
    [Tooltip("Vertical field of view on a 16:9 screen.")]
    [SerializeField] float fieldOfView = 44f;
    [Tooltip("Narrower screens widen the lens until at least this much is visible side to side.")]
    [SerializeField] float minHorizontalFov = 58f;
    [SerializeField] float maxFieldOfView = 82f;
    [Tooltip("The aim view zooms in on small levels, but never tighter than this.")]
    [SerializeField] float minAimFieldOfView = 34f;
    [Tooltip("How much wider than the level the aim view is kept.")]
    [SerializeField] float aimFill = 1.5f;

    [Header("Title")]
    [SerializeField] float titleOrbitSpeed = 5f;
    [SerializeField] Vector3 titleOffset = new Vector3(-36f, 13f, -32f);
    [SerializeField] float titleLookHeight = 9f;

    [Header("Aim")]
    [Tooltip("Camera position relative to the launcher: x back along the range, y up, z to the left.")]
    [SerializeField] Vector3 aimOffset = new Vector3(-17f, 10.5f, 5.5f);
    [SerializeField] Vector3 aimLookOffset = new Vector3(26f, 2.5f, 0f);
    [Tooltip("How much of the aim's turn the camera follows.")]
    [SerializeField] float aimYawFollow = 0.6f;

    [Header("Follow")]
    [SerializeField] Vector3 followOffset = new Vector3(-11f, 4.4f, 2.6f);
    [SerializeField] float followSharpness = 7f;
    [SerializeField] float followLookAhead = 5f;

    [Header("Result")]
    [SerializeField] float resultDistance = 30f;
    [SerializeField] float resultHeight = 0.44f;
    [SerializeField] float resultDriftSpeed = 3f;
    [SerializeField] float endOrbitSpeed = 7f;

    [Header("Shake")]
    [SerializeField] float shakeScale = 1.1f;

    Projectile mProjectile;
    Vector3 mShotDirection = Vector3.right;
    Vector3 mResultFocus;
    float mResultAngle;
    float mResultDistance;
    float mTitleAngle;
    bool mResultLocked;
    CinemachineCamera mLive;

    void OnEnable()
    {
        flow.PhaseChanged += OnPhaseChanged;
        flow.ShotFired += OnShotFired;
        flow.Impact += OnImpact;
        flow.EnemyDefeated += OnEnemyDefeated;
    }

    void OnDisable()
    {
        flow.PhaseChanged -= OnPhaseChanged;
        flow.ShotFired -= OnShotFired;
        flow.Impact -= OnImpact;
        flow.EnemyDefeated -= OnEnemyDefeated;
    }

    void Start()
    {
        mTitleAngle = 0f;
        Bounds bounds = builder.ContentBounds;
        mResultFocus = bounds.center;
        UpdateTitle(0f);
        UpdateAim(1000f);
        if (mLive == null) Cut(titleCamera);
    }

    // ---- Which camera is live -------------------------------------------------

    void OnPhaseChanged(GamePhase phase)
    {
        switch (phase)
        {
            case GamePhase.Title:
                Cut(titleCamera);
                break;
            case GamePhase.Aiming:
                Go(aimCamera, mLive == titleCamera ? 1.6f : 1.1f);
                break;
            case GamePhase.Won:
            case GamePhase.Lost:
                // Pull back to take in the whole field for the end screen.
                Bounds bounds = builder.ContentBounds;
                mResultFocus = bounds.center;
                mResultDistance = Mathf.Max(resultDistance * 1.5f, bounds.extents.magnitude * 1.7f);
                mResultLocked = true;
                Go(resultCamera, 1.8f);
                break;
        }
    }

    void OnShotFired(Projectile projectile)
    {
        mProjectile = projectile;
        Vector3 velocity = projectile.Body.linearVelocity;
        velocity.y = 0f;
        mShotDirection = velocity.sqrMagnitude > 0.01f ? velocity.normalized : Vector3.right;
        mResultLocked = false;

        // Start the chase camera where the aim camera is, so the blend has nowhere to jump.
        followCamera.transform.SetPositionAndRotation(aimCamera.transform.position, aimCamera.transform.rotation);
        Go(followCamera, 0.45f);
        if (SaveData.ScreenShake) impulse.GenerateImpulseWithForce(0.35f * shakeScale);
    }

    void OnImpact(ImpactInfo info)
    {
        if (info.fromProjectile && !mResultLocked && flow.Phase == GamePhase.Flying)
        {
            // First contact: settle on what was hit, or on where a miss came down.
            mResultLocked = true;
            Bounds town = builder.ContentBounds;
            town.Expand(6f);
            if (info.material == null && !town.Contains(info.point)) ShowMiss(info.point);
            else ChooseResultShot(info.point);
            UpdateResult(0f);
            Go(resultCamera, 0.9f);
        }

        if (SaveData.ScreenShake && info.strength > 0.12f)
        {
            float force = info.strength * (info.fromProjectile ? 1f : 0.45f) * shakeScale;
            impulse.GenerateImpulseWithForce(force);
        }
    }

    void OnEnemyDefeated(Enemy enemy, int points, int chain)
    {
        if (SaveData.ScreenShake) impulse.GenerateImpulseWithForce(0.6f * shakeScale);
    }

    static readonly float[] sResultAngles = { 35f, -35f, 60f, -60f, 12f, -12f, 85f, -85f };
    static readonly RaycastHit[] sHits = new RaycastHit[16];

    // Picks where the result camera stands: outside the structures, on the launcher's side,
    // from whichever angle has the fewest things between the lens and what was hit.
    void ChooseResultShot(Vector3 hitPoint)
    {
        Bounds bounds = builder.ContentBounds;
        Vector3 focus = Vector3.Lerp(bounds.ClosestPoint(hitPoint), bounds.center, 0.15f);
        focus.y = Mathf.Clamp(hitPoint.y * 0.8f, 3f, bounds.max.y * 0.55f);

        float towardLauncher = Mathf.Atan2(-mShotDirection.z, -mShotDirection.x) * Mathf.Rad2Deg;
        float bestScore = float.MaxValue;
        float bestAngle = towardLauncher;
        float bestDistance = resultDistance;
        for (int i = 0; i < sResultAngles.Length; i++)
        {
            float angle = towardLauncher + sResultAngles[i];
            Vector3 flat = Quaternion.Euler(0f, -angle, 0f) * Vector3.right;
            float distance = Mathf.Max(resultDistance, ExitDistance(bounds, focus, flat) + 8f);
            Vector3 position = focus + flat * distance + Vector3.up * (distance * resultHeight);
            // Count what stands between the lens and the target: along the line of sight, and
            // along lines to its foot and above it, so a cluttered foreground loses too.
            int blockers = Blockers(position, focus) + Blockers(position, new Vector3(focus.x, 1.5f, focus.z)) + Blockers(position, focus + Vector3.up * 5f);
            float score = blockers * 6f + Mathf.Abs(sResultAngles[i]) * 0.04f + distance * 0.15f;
            if (score < bestScore)
            {
                bestScore = score;
                bestAngle = angle;
                bestDistance = distance;
            }
        }
        mResultFocus = focus;
        mResultAngle = bestAngle;
        mResultDistance = bestDistance;
    }

    // A miss: look at where the shot landed from behind it, far enough back that the
    // nearest structure is in frame too, so the player can see how far off they were.
    void ShowMiss(Vector3 landing)
    {
        Bounds bounds = builder.ContentBounds;
        Vector3 nearest = bounds.ClosestPoint(landing);
        float gap = Vector3.Distance(new Vector3(landing.x, 0f, landing.z), new Vector3(nearest.x, 0f, nearest.z));
        Vector3 focus = Vector3.Lerp(landing, nearest, 0.35f);
        focus.y = 2f;

        // Stand on the far side of the landing spot from the town, so both are in view.
        Vector3 away = landing - nearest;
        away.y = 0f;
        if (away.sqrMagnitude < 1f) away = -mShotDirection;
        away.Normalize();
        Vector3 blend = (away * 0.6f - mShotDirection * 0.4f).normalized;

        mResultFocus = focus;
        mResultAngle = Mathf.Atan2(blend.z, blend.x) * Mathf.Rad2Deg;
        mResultDistance = Mathf.Clamp(gap * 0.9f + 18f, 22f, 60f);
    }

    static int Blockers(Vector3 from, Vector3 to)
    {
        Vector3 line = to - from;
        float length = line.magnitude;
        return Physics.SphereCastNonAlloc(from, 0.7f, line / length, sHits, Mathf.Max(0f, length - 7f), ~0, QueryTriggerInteraction.Ignore);
    }

    // How far from a point inside the level you must go, in a flat direction, to leave it.
    static float ExitDistance(Bounds bounds, Vector3 from, Vector3 flat)
    {
        const float far = 500f;
        Vector3 level = new Vector3(from.x, bounds.center.y, from.z);
        var ray = new Ray(level + flat * far, -flat);
        return bounds.IntersectRay(ray, out float hit) ? Mathf.Max(0f, far - hit) : 0f;
    }

    void Go(CinemachineCamera camera, float blendSeconds)
    {
        brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, blendSeconds);
        SetLive(camera);
    }

    void Cut(CinemachineCamera camera)
    {
        brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.Cut, 0f);
        SetLive(camera);
    }

    void SetLive(CinemachineCamera camera)
    {
        mLive = camera;
        titleCamera.Priority = camera == titleCamera ? 10 : 0;
        aimCamera.Priority = camera == aimCamera ? 10 : 0;
        followCamera.Priority = camera == followCamera ? 10 : 0;
        resultCamera.Priority = camera == resultCamera ? 10 : 0;
    }

    // ---- Where each camera sits -----------------------------------------------

    void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        if (flow.Paused) dt = 0f;

        UpdateLens();
        UpdateTitle(dt);
        UpdateAim(dt);
        UpdateFollow(Time.deltaTime);
        UpdateResult(dt);
    }

    void UpdateLens()
    {
        float aspect = mainCamera.aspect;
        float horizontal = Camera.VerticalToHorizontalFieldOfView(fieldOfView, aspect);
        float vertical = fieldOfView;
        if (horizontal < minHorizontalFov)
            vertical = Mathf.Min(maxFieldOfView, Camera.HorizontalToVerticalFieldOfView(minHorizontalFov, aspect));

        titleCamera.Lens.FieldOfView = vertical;
        // A small level is drawn larger: narrow the aim lens until the level fills the view,
        // without going so tight that the top of a lobbed arc leaves the frame.
        Bounds bounds = builder.ContentBounds;
        float distance = Vector3.Distance(aimCamera.transform.position, bounds.center);
        float needed = 2f * Mathf.Atan(bounds.extents.magnitude * aimFill / Mathf.Max(1f, distance)) * Mathf.Rad2Deg;
        float fitted = Mathf.Max(Camera.HorizontalToVerticalFieldOfView(needed, aspect), minAimFieldOfView);
        aimCamera.Lens.FieldOfView = Mathf.Min(vertical, fitted);
        followCamera.Lens.FieldOfView = vertical + 5f;
        resultCamera.Lens.FieldOfView = vertical;
    }

    void UpdateTitle(float dt)
    {
        mTitleAngle += titleOrbitSpeed * dt;
        Vector3 centre = Vector3.Lerp(launcher.BasePosition, builder.ContentBounds.center, 0.62f);
        centre.y = 4.5f;
        // A narrow screen sees less to the sides, so the orbit stands further out.
        float reach = Mathf.Lerp(1.45f, 1f, Mathf.InverseLerp(0.6f, 1.6f, mainCamera.aspect));
        Vector3 position = centre + Quaternion.Euler(0f, mTitleAngle, 0f) * (titleOffset * reach);
        // Look above the action so it sits in the lower half and the title has open sky behind it.
        Vector3 lookAt = centre + Vector3.up * titleLookHeight;
        titleCamera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(lookAt - position, Vector3.up));
    }

    void UpdateAim(float dt)
    {
        Quaternion turn = Quaternion.Euler(0f, launcher.Yaw * aimYawFollow, 0f);
        Vector3 basePosition = launcher.BasePosition;
        Vector3 position = basePosition + turn * new Vector3(aimOffset.x, aimOffset.y, aimOffset.z);
        // Look toward the middle of the level rather than a fixed point down the range.
        Vector3 toLevel = builder.ContentBounds.center - basePosition;
        Vector3 look = new Vector3(Mathf.Lerp(aimLookOffset.x, toLevel.x, 0.6f), aimLookOffset.y, 0f);
        Vector3 lookAt = basePosition + Quaternion.Euler(0f, launcher.Yaw * 0.85f, 0f) * look;
        Quaternion rotation = Quaternion.LookRotation(lookAt - position, Vector3.up);

        Transform t = aimCamera.transform;
        float k = 1f - Mathf.Exp(-9f * dt);
        t.SetPositionAndRotation(Vector3.Lerp(t.position, position, k), Quaternion.Slerp(t.rotation, rotation, k));
    }

    void UpdateFollow(float dt)
    {
        if (mProjectile == null || mLive != followCamera) return;
        Vector3 target = mProjectile.transform.position;
        Vector3 left = Vector3.Cross(mShotDirection, Vector3.up);
        Vector3 position = target + mShotDirection * followOffset.x + Vector3.up * followOffset.y + left * followOffset.z;
        position.y = Mathf.Max(position.y, 2f);

        Transform t = followCamera.transform;
        Vector3 smoothed = Ease.Damp(t.position, position, followSharpness, dt);
        Vector3 lookAt = target + mShotDirection * followLookAhead;
        Quaternion rotation = Quaternion.LookRotation(lookAt - smoothed, Vector3.up);
        t.SetPositionAndRotation(smoothed, Quaternion.Slerp(t.rotation, rotation, 1f - Mathf.Exp(-10f * dt)));
    }

    void UpdateResult(float dt)
    {
        bool ended = flow.Phase == GamePhase.Won || flow.Phase == GamePhase.Lost;
        mResultAngle += (ended ? endOrbitSpeed : resultDriftSpeed) * dt;
        float distance = mResultDistance <= 0f ? resultDistance : mResultDistance;
        // A narrow screen sees less to the sides, so stand further back.
        distance *= Mathf.Lerp(1.35f, 1f, Mathf.InverseLerp(0.6f, 1.6f, mainCamera.aspect));

        Vector3 flat = Quaternion.Euler(0f, -mResultAngle, 0f) * Vector3.right;
        Vector3 position = mResultFocus + flat * distance + Vector3.up * (distance * resultHeight);
        resultCamera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(mResultFocus - position, Vector3.up));
    }
}
