using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Remembers the path of the last shot and draws it as a faint dotted line while
/// the player lines up the next one, so they can adjust from where the last one went.
/// </summary>
[DefaultExecutionOrder(60)]
public class ShotGhost : MonoBehaviour
{
    [SerializeField] GameFlow flow;
    [SerializeField] Mesh dotMesh;
    [SerializeField] Material dotMaterial;
    [Tooltip("Shown where the last shot's ability was used.")]
    [SerializeField] Transform abilityMarker;

    [SerializeField] int maxDots = 44;
    [SerializeField] float spacing = 1.5f;
    [SerializeField] float dotSize = 0.2f;

    readonly List<Vector3> mRecording = new List<Vector3>();
    readonly List<Vector3> mPath = new List<Vector3>();
    Transform[] mDots;
    Projectile mTracked;
    bool mHasAbilityPoint;
    Vector3 mAbilityPoint;
    bool mRecordedAbility;
    Vector3 mRecordedAbilityPoint;
    float mVisibility;

    /// <summary>The last shot's flight, from the tee to its first hit. Empty before the first shot.</summary>
    public IReadOnlyList<Vector3> Path { get { return mPath; } }

    void Awake()
    {
        mDots = new Transform[maxDots];
        for (int i = 0; i < maxDots; i++)
        {
            var dot = new GameObject("GhostDot");
            dot.transform.SetParent(transform, false);
            dot.AddComponent<MeshFilter>().sharedMesh = dotMesh;
            var renderer = dot.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = dotMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            dot.SetActive(false);
            mDots[i] = dot.transform;
        }
        if (abilityMarker != null) abilityMarker.gameObject.SetActive(false);
    }

    void OnEnable()
    {
        flow.ShotFired += OnShotFired;
        flow.AbilityUsed += OnAbilityUsed;
    }

    void OnDisable()
    {
        flow.ShotFired -= OnShotFired;
        flow.AbilityUsed -= OnAbilityUsed;
    }

    void OnShotFired(Projectile projectile)
    {
        mTracked = projectile;
        mRecording.Clear();
        mRecording.Add(projectile.transform.position);
        mRecordedAbility = false;
    }

    void OnAbilityUsed(Projectile projectile)
    {
        if (projectile != mTracked) return;
        mRecordedAbility = true;
        mRecordedAbilityPoint = projectile.transform.position;
        mRecording.Add(mRecordedAbilityPoint);
    }

    void FixedUpdate()
    {
        if (mTracked == null) return;
        Vector3 position = mTracked.Body.position;
        if (mTracked.HasHit || mTracked.IsSpent)
        {
            // The flight is over: this becomes the ghost.
            mRecording.Add(position);
            mPath.Clear();
            mPath.AddRange(mRecording);
            mHasAbilityPoint = mRecordedAbility;
            mAbilityPoint = mRecordedAbilityPoint;
            mTracked = null;
            return;
        }
        if ((position - mRecording[mRecording.Count - 1]).sqrMagnitude >= spacing * spacing && mRecording.Count < maxDots - 1)
            mRecording.Add(position);
    }

    void LateUpdate()
    {
        bool show = flow.Phase == GamePhase.Aiming && !flow.Paused && mPath.Count > 1;
        mVisibility = Mathf.MoveTowards(mVisibility, show ? 1f : 0f, Time.unscaledDeltaTime * 4f);

        for (int i = 0; i < mDots.Length; i++)
        {
            bool on = mVisibility > 0.001f && i < mPath.Count;
            if (mDots[i].gameObject.activeSelf != on) mDots[i].gameObject.SetActive(on);
            if (!on) continue;
            mDots[i].position = mPath[i];
            mDots[i].localScale = Vector3.one * (dotSize * mVisibility);
        }

        if (abilityMarker == null) return;
        bool marker = mVisibility > 0.001f && mHasAbilityPoint;
        if (abilityMarker.gameObject.activeSelf != marker) abilityMarker.gameObject.SetActive(marker);
        if (marker)
        {
            abilityMarker.position = mAbilityPoint;
            abilityMarker.localScale = Vector3.one * (dotSize * 3.2f * mVisibility);
        }
    }
}
