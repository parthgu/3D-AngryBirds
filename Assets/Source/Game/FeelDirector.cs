using UnityEngine;

/// <summary>
/// The visible answer to everything that happens: dust and sparks on impact, chunks
/// when a block breaks, a burst when a target is knocked out, a puff at launch and
/// when an ability is used, confetti on a win. Each effect is one
/// particle system reused through Emit, so nothing is instantiated per event.
/// </summary>
public class FeelDirector : MonoBehaviour
{
    [SerializeField] GameFlow flow;
    [SerializeField] Launcher launcher;
    [SerializeField] Camera mainCamera;

    [Header("Particle systems")]
    [SerializeField] ParticleSystem dust;
    [SerializeField] ParticleSystem sparks;
    [SerializeField] ParticleSystem shards;
    [SerializeField] ParticleSystem glow;
    [SerializeField] ParticleSystem ring;
    [SerializeField] ParticleSystem confetti;
    [Tooltip("Mesh particles tinted per block material.")]
    [SerializeField] ParticleSystem chunks;

    void OnEnable()
    {
        flow.Impact += OnImpact;
        flow.EnemyDefeated += OnEnemyDefeated;
        flow.PhaseChanged += OnPhaseChanged;
        flow.BlockBroken += OnBlockBroken;
        flow.AbilityUsed += OnAbilityUsed;
        launcher.Fired += OnFired;
        launcher.Loading += OnLoading;
    }

    void OnDisable()
    {
        flow.Impact -= OnImpact;
        flow.EnemyDefeated -= OnEnemyDefeated;
        flow.PhaseChanged -= OnPhaseChanged;
        flow.BlockBroken -= OnBlockBroken;
        flow.AbilityUsed -= OnAbilityUsed;
        launcher.Fired -= OnFired;
        launcher.Loading -= OnLoading;
    }

    void OnImpact(ImpactInfo info)
    {
        if (info.strength < 0.05f) return;
        Color tint;
        if (info.material != null) tint = info.material.debrisColor;
        else if (info.surface == SurfaceKind.Ground) tint = Color.Lerp(Palette.Ground, Palette.Balsa, 0.55f);
        else if (info.surface == SurfaceKind.Soft) tint = Palette.TargetLight;
        else tint = Palette.Balsa;
        int puffs = Mathf.RoundToInt(Mathf.Lerp(3f, 14f, info.strength));
        Burst(dust, info.point + info.normal * 0.15f, puffs, tint, Mathf.Lerp(0.6f, 1.4f, info.strength));

        if (info.fromProjectile)
        {
            Burst(sparks, info.point, Mathf.RoundToInt(Mathf.Lerp(4f, 18f, info.strength)), Palette.Hero, 1f);
            if (info.strength > 0.3f) Burst(ring, info.point + info.normal * 0.2f, 1, Palette.Text, Mathf.Lerp(0.7f, 1.4f, info.strength));
        }
    }

    void OnEnemyDefeated(Enemy enemy, int points, int chain)
    {
        Vector3 at = enemy.transform.position;
        Burst(shards, at, 14, Palette.Target, 1f);
        Burst(shards, at, 6, Palette.TargetDark, 0.8f);
        Burst(sparks, at, 14, Palette.TargetLight, 1.2f);
        Burst(glow, at, 1, Palette.TargetLight, 1f);
        Burst(ring, at, 1, Palette.TargetLight, 1.6f);
    }

    // A broken block scatters chunks in its own colour, more of them for a bigger block.
    void OnBlockBroken(Block block, Vector3 at, bool byProjectile)
    {
        BlockDefinition definition = block.Definition;
        Color color = definition.material.debrisColor;
        Vector3 centre = block.transform.position;
        int pieces = Mathf.Clamp(Mathf.RoundToInt(3f + definition.Volume * 2.2f), 4, 12);
        Vector3 half = definition.size * 0.4f;
        for (int i = 0; i < pieces; i++)
        {
            Vector3 local = new Vector3(Random.Range(-half.x, half.x), Random.Range(-half.y, half.y), Random.Range(-half.z, half.z));
            Burst(chunks, centre + block.transform.rotation * local, 1, color, Random.Range(0.8f, 1.25f));
        }
        Burst(dust, centre, 6, Color.Lerp(color, Color.white, 0.25f), 1.2f);
        if (byProjectile) Burst(ring, at, 1, Color.Lerp(color, Color.white, 0.4f), 1f);
    }

    void OnAbilityUsed(Projectile projectile)
    {
        Vector3 at = projectile.transform.position;
        switch (projectile.Definition.ability)
        {
            case AbilityKind.Flap:
                Burst(dust, at + Vector3.down * 0.4f, 7, Palette.TargetLight, 0.9f);
                Burst(ring, at, 1, Palette.TargetLight, 0.9f);
                break;
            case AbilityKind.Drill:
                Burst(ring, at, 1, Palette.Hero, 1.1f);
                Burst(sparks, at, 12, Palette.Hero, 1f);
                break;
            case AbilityKind.Dive:
                Burst(ring, at, 1, Palette.Good, 1.2f);
                Burst(sparks, at, 8, Palette.TargetLight, 1f);
                break;
        }
    }

    void Update()
    {
        // A drilling projectile throws sparks for as long as it bores.
        Projectile projectile = flow.ActiveProjectile;
        if (projectile != null && projectile.Drilling && Time.timeScale > 0f)
            Burst(sparks, projectile.transform.position, 1, Palette.Hero, 0.8f);
    }

    void OnFired(Projectile projectile, Vector3 velocity)
    {
        Vector3 at = projectile.transform.position;
        Burst(dust, at, 8, Palette.Text, 0.9f);
        Burst(ring, at, 1, Palette.Hero, 1f);
        Burst(sparks, at, 8, Palette.Hero, 1f);
    }

    void OnLoading(Projectile projectile)
    {
        Burst(glow, projectile.transform.position, 1, Palette.Hero, 0.6f);
    }

    void OnPhaseChanged(GamePhase phase)
    {
        if (phase == GamePhase.Won && confetti != null) confetti.Play();
    }

    static void Burst(ParticleSystem system, Vector3 at, int count, Color color, float sizeScale)
    {
        if (system == null || count <= 0) return;
        var emit = new ParticleSystem.EmitParams
        {
            position = at,
            applyShapeToPosition = true,
            startColor = color
        };
        if (Mathf.Approximately(sizeScale, 1f))
        {
            system.Emit(emit, count);
            return;
        }
        ParticleSystem.MinMaxCurve size = system.main.startSize;
        for (int i = 0; i < count; i++)
        {
            emit.startSize = Random.Range(size.constantMin, size.constantMax) * sizeScale;
            system.Emit(emit, 1);
        }
    }
}
