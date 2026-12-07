using UnityEngine;

/// <summary>
/// The visible answer to everything that happens: dust and sparks on impact, a burst
/// when a bot is knocked out, a puff at launch, confetti on a win. Each effect is one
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

    void OnEnable()
    {
        flow.Impact += OnImpact;
        flow.EnemyDefeated += OnEnemyDefeated;
        flow.PhaseChanged += OnPhaseChanged;
        launcher.Fired += OnFired;
        launcher.Loading += OnLoading;
    }

    void OnDisable()
    {
        flow.Impact -= OnImpact;
        flow.EnemyDefeated -= OnEnemyDefeated;
        flow.PhaseChanged -= OnPhaseChanged;
        launcher.Fired -= OnFired;
        launcher.Loading -= OnLoading;
    }

    void OnImpact(ImpactInfo info)
    {
        if (info.strength < 0.05f) return;
        Color tint;
        switch (info.surface)
        {
            case SurfaceKind.Ground: tint = Color.Lerp(Palette.Ground, Palette.BlockLight, 0.55f); break;
            case SurfaceKind.Metal: tint = Palette.EnemyGlow; break;
            default: tint = Palette.BlockLight; break;
        }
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
        Burst(shards, at, 14, Palette.Enemy, 1f);
        Burst(shards, at, 6, Palette.EnemyDark, 0.8f);
        Burst(sparks, at, 16, Palette.EnemyGlow, 1.2f);
        Burst(glow, at, 1, Palette.EnemyGlow, 1f);
        Burst(ring, at, 1, Palette.EnemyGlow, 1.6f);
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
