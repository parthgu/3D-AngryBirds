using UnityEngine;

/// <summary>
/// The dotted arc shown while aiming. It steps the same integration the physics
/// engine uses, so the dots are where the projectile will actually go, and stops
/// at the first thing in the way, where it drops a landing ring.
/// </summary>
[DefaultExecutionOrder(50)]
public class TrajectoryPreview : MonoBehaviour
{
    [SerializeField] Launcher launcher;
    [SerializeField] Mesh dotMesh;
    [SerializeField] Material dotMaterial;
    [SerializeField] Transform landingMarker;

    [SerializeField] int maxDots = 36;
    [SerializeField] float dotSpacing = 1.7f;
    [SerializeField] float flowSpeed = 2.2f;
    [SerializeField] float nearSize = 0.36f;
    [SerializeField] float farSize = 0.16f;
    [SerializeField] float castRadius = 0.55f;
    [SerializeField] float maxSeconds = 6f;

    Transform[] mDots;
    float mVisibility;

    void Awake()
    {
        mDots = new Transform[maxDots];
        for (int i = 0; i < maxDots; i++)
        {
            var dot = new GameObject("Dot");
            dot.transform.SetParent(transform, false);
            dot.AddComponent<MeshFilter>().sharedMesh = dotMesh;
            var renderer = dot.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = dotMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            dot.SetActive(false);
            mDots[i] = dot.transform;
        }
        if (landingMarker != null) landingMarker.gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        bool show = launcher.Aiming && launcher.Power >= launcher.MinPowerToFire * 0.5f;
        mVisibility = Mathf.MoveTowards(mVisibility, show ? 1f : 0f, Time.unscaledDeltaTime * 8f);
        if (mVisibility <= 0.001f)
        {
            Hide();
            return;
        }
        Draw();
    }

    void Hide()
    {
        for (int i = 0; i < mDots.Length; i++)
            if (mDots[i].gameObject.activeSelf) mDots[i].gameObject.SetActive(false);
        if (landingMarker != null && landingMarker.gameObject.activeSelf) landingMarker.gameObject.SetActive(false);
    }

    void Draw()
    {
        Vector3 position = launcher.TeePosition;
        Vector3 velocity = launcher.LaunchVelocity;
        Vector3 gravity = Physics.gravity;
        float dt = Time.fixedDeltaTime;
        int steps = Mathf.CeilToInt(maxSeconds / dt);
        float radius = launcher.LoadedDefinition != null ? launcher.LoadedDefinition.radius * 0.8f : castRadius;

        float travelled = 0f;
        float nextDotAt = Mathf.Repeat(Time.unscaledTime * flowSpeed, dotSpacing) + 1.2f;
        float reach = dotSpacing * maxDots;
        int used = 0;
        bool landed = false;
        RaycastHit hit = default;

        for (int i = 0; i < steps && used < maxDots; i++)
        {
            // Semi-implicit Euler, the order PhysX integrates in.
            velocity += gravity * dt;
            Vector3 step = velocity * dt;
            float length = step.magnitude;

            if (travelled > 2.5f && Physics.SphereCast(position, radius, step / length, out hit, length, ~0, QueryTriggerInteraction.Ignore))
            {
                landed = true;
                break;
            }

            while (nextDotAt <= travelled + length && used < maxDots)
            {
                Vector3 at = position + step * ((nextDotAt - travelled) / length);
                float along = Mathf.Clamp01(nextDotAt / reach);
                Transform dot = mDots[used++];
                if (!dot.gameObject.activeSelf) dot.gameObject.SetActive(true);
                dot.position = at;
                // Fade in at the muzzle so flowing dots do not pop into view.
                float fadeIn = Mathf.Clamp01((nextDotAt - 1.2f) / dotSpacing);
                dot.localScale = Vector3.one * (Mathf.Lerp(nearSize, farSize, along) * mVisibility * fadeIn);
                nextDotAt += dotSpacing;
            }

            position += step;
            travelled += length;
            if (position.y < -2f) break;
        }

        for (int i = used; i < mDots.Length; i++)
            if (mDots[i].gameObject.activeSelf) mDots[i].gameObject.SetActive(false);

        if (landingMarker == null) return;
        if (landed)
        {
            if (!landingMarker.gameObject.activeSelf) landingMarker.gameObject.SetActive(true);
            landingMarker.position = hit.point + hit.normal * 0.06f;
            landingMarker.rotation = Quaternion.LookRotation(hit.normal) * Quaternion.Euler(0f, 0f, Time.unscaledTime * 60f);
            float pulse = 1f + 0.08f * Mathf.Sin(Time.unscaledTime * 6f);
            landingMarker.localScale = Vector3.one * (mVisibility * pulse);
        }
        else if (landingMarker.gameObject.activeSelf)
        {
            landingMarker.gameObject.SetActive(false);
        }
    }
}
