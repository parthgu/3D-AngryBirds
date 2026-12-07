using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GamePhase
{
    /// <summary>Main menu over the live level.</summary>
    Title,
    /// <summary>A projectile is loaded and the player can aim.</summary>
    Aiming,
    /// <summary>A shot is in the air or still bouncing.</summary>
    Flying,
    /// <summary>The shot is spent; waiting for the structure to stop moving.</summary>
    Settling,
    Won,
    Lost
}

/// <summary>A collision worth reacting to, already reduced to what feedback needs.</summary>
public struct ImpactInfo
{
    public Vector3 point;
    public Vector3 normal;
    /// <summary>0 for a tap, 1 for the hardest hit the game expects.</summary>
    public float strength;
    public SurfaceKind surface;
    /// <summary>The block material that was hit, when a block was involved.</summary>
    public BlockMaterialDefinition material;
    public bool fromProjectile;
}

/// <summary>
/// The single owner of run state: phase, shots, score, pause and time scale.
/// Gameplay objects report to it; UI, audio, camera and effects subscribe to its events
/// and never reach into each other.
/// </summary>
[DefaultExecutionOrder(-100)]
public class GameFlow : MonoBehaviour
{
    public static GameFlow Instance { get; private set; }

    /// <summary>Set before a scene reload so Retry drops straight into play instead of the menu.</summary>
    static bool sSkipTitleOnLoad;
    /// <summary>Set before a scene reload so the menu opens on the level list.</summary>
    static bool sOpenLevelsOnLoad;
    /// <summary>Which level to build. Survives the scene reload; -1 until the first load picks one.</summary>
    static int sLevelIndex = -1;

    [SerializeField] LevelCatalog catalog;
    [SerializeField] LevelBuilder builder;
    [SerializeField] Launcher launcher;

    [Header("Scoring")]
    [Tooltip("Extra points for each further enemy knocked out by the same shot.")]
    [SerializeField] int chainBonus = 250;

    [Header("Pacing")]
    [Tooltip("A shot that has landed is over after this long if nothing in the level is moving.")]
    [SerializeField] float missSeconds = 1f;
    [SerializeField] float settleMinSeconds = 0.9f;
    [SerializeField] float settleMaxSeconds = 5f;
    [SerializeField] float endBeatSeconds = 1.1f;
    [SerializeField] float leaveFadeSeconds = 0.35f;

    public GamePhase Phase { get; private set; } = GamePhase.Title;
    public bool Paused { get; private set; }
    public LevelCatalog Catalog { get { return catalog; } }
    public int LevelIndex { get; private set; }
    public LevelDefinition Level { get { return catalog[LevelIndex]; } }
    public bool HasNextLevel { get { return LevelIndex + 1 < catalog.Count; } }
    /// <summary>True when the menu should open straight on the level list (coming back from a level).</summary>
    public bool OpenLevelsOnStart { get; private set; }
    public int BlocksBroken { get; private set; }
    public int Score { get; private set; }
    public int ShotsLeft { get; private set; }
    public int ShotsTotal { get; private set; }
    public int EnemiesLeft { get; private set; }
    public int EnemiesTotal { get; private set; }
    public int Stars { get; private set; }
    public bool NewBest { get; private set; }
    public int ShotBonus { get; private set; }
    public Projectile ActiveProjectile { get; private set; }

    public event Action<GamePhase> PhaseChanged;
    public event Action<bool> PausedChanged;
    /// <summary>Total score, the points just added, and where in the world they were earned.</summary>
    public event Action<int, int, Vector3, bool> ScoreAdded;
    public event Action ShotsChanged;
    public event Action EnemiesChanged;
    public event Action<Projectile> ShotFired;
    public event Action<ImpactInfo> Impact;
    /// <summary>Enemy, points awarded, and its place in this shot's chain (1 = first).</summary>
    public event Action<Enemy, int, int> EnemyDefeated;
    /// <summary>The block, where it broke, and whether the projectile broke it.</summary>
    public event Action<Block, Vector3, bool> BlockBroken;
    public event Action<Projectile> AbilityUsed;
    /// <summary>Raised just before the scene is reloaded, so the UI can fade out.</summary>
    public event Action Leaving;

    int mChain;
    float mScheduledAbility = -1f;
    float mHitStopUntil;
    float mSlowMoUntil;
    bool mLeaving;
    Coroutine mShotRoutine;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        if (sLevelIndex < 0) sLevelIndex = Mathf.Min(SaveData.LastLevel, HighestUnlocked());
        LevelIndex = Mathf.Clamp(sLevelIndex, 0, catalog.Count - 1);
        ShotsTotal = ShotsLeft = Level.shots.Count;
        OpenLevelsOnStart = sOpenLevelsOnLoad;
        sOpenLevelsOnLoad = false;
    }

    void Start()
    {
        builder.Build(Level);
        EnemiesTotal = EnemiesLeft = builder.EnemyCount;
        EnemiesChanged?.Invoke();
        ShotsChanged?.Invoke();

        bool skip = sSkipTitleOnLoad;
        sSkipTitleOnLoad = false;
        if (skip) StartRun();
        else PhaseChanged?.Invoke(Phase);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        Time.timeScale = 1f;
    }

    void Update()
    {
        float scale = 1f;
        float now = Time.unscaledTime;
        if (TimeScaleOverride > 0f) scale = TimeScaleOverride;
        if (now < mSlowMoUntil) scale = 0.3f;
        if (now < mHitStopUntil) scale = 0.05f;
        if (Paused) scale = 0f;
        Time.timeScale = scale;
    }

    // ---- Transitions -------------------------------------------------------

    /// <summary>Leaves the menu and hands the player the first shot.</summary>
    public void StartRun()
    {
        if (Phase != GamePhase.Title) return;
        LoadNextShot();
    }

    public void Pause()
    {
        if (Paused || Phase == GamePhase.Title || Phase == GamePhase.Won || Phase == GamePhase.Lost) return;
        Paused = true;
        PausedChanged?.Invoke(true);
    }

    public void Resume()
    {
        if (!Paused) return;
        Paused = false;
        PausedChanged?.Invoke(false);
    }

    public void TogglePause()
    {
        if (Paused) Resume();
        else Pause();
    }

    /// <summary>Reloads the level and goes straight back into play.</summary>
    public void Restart() { Leave(true, false); }

    /// <summary>Reloads the level and shows the menu.</summary>
    public void GoToTitle() { Leave(false, false); }

    /// <summary>Reloads and shows the menu with the level list open.</summary>
    public void GoToLevels() { Leave(false, true); }

    /// <summary>Starts the given level, reloading the scene if it is not the one already built.</summary>
    public void PlayLevel(int index)
    {
        if (!IsUnlocked(index)) return;
        if (index == LevelIndex && Phase == GamePhase.Title)
        {
            SaveData.LastLevel = index;
            StartRun();
            return;
        }
        sLevelIndex = index;
        SaveData.LastLevel = index;
        Leave(true, false);
    }

    public void NextLevel()
    {
        if (HasNextLevel) PlayLevel(LevelIndex + 1);
    }

    /// <summary>The first level is always open; each later one opens when the one before it is cleared.</summary>
    public bool IsUnlocked(int index)
    {
        if (index <= 0) return index == 0;
        if (index >= catalog.Count) return false;
        return SaveData.BestStars(catalog[index - 1].id) > 0;
    }

    public int HighestUnlocked()
    {
        int index = 0;
        while (index + 1 < catalog.Count && SaveData.BestStars(catalog[index].id) > 0) index++;
        return index;
    }

    public void Win()
    {
        if (Phase == GamePhase.Won || Phase == GamePhase.Lost || Phase == GamePhase.Title) return;
        ShotBonus = ShotsLeft * Level.unusedShotBonus;
        Score += ShotBonus;
        Stars = Level.StarsFor(Score, true);
        NewBest = SaveData.RecordResult(Level.id, Score, Stars);
        SetPhase(GamePhase.Won);
    }

    public void Lose()
    {
        if (Phase == GamePhase.Won || Phase == GamePhase.Lost || Phase == GamePhase.Title) return;
        Stars = 0;
        NewBest = false;
        SetPhase(GamePhase.Lost);
    }

    void Leave(bool skipTitle, bool openLevels)
    {
        if (mLeaving) return;
        mLeaving = true;
        sSkipTitleOnLoad = skipTitle;
        sOpenLevelsOnLoad = openLevels;
        if (sLevelIndex < 0) sLevelIndex = LevelIndex;
        StartCoroutine(LeaveRoutine());
    }

    IEnumerator LeaveRoutine()
    {
        Leaving?.Invoke();
        yield return Ease.Wait(leaveFadeSeconds);
        Paused = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void SetPhase(GamePhase phase)
    {
        if (Phase == phase) return;
        Phase = phase;
        PhaseChanged?.Invoke(phase);
    }

    // ---- The shot loop ------------------------------------------------------

    void LoadNextShot()
    {
        int index = ShotsTotal - ShotsLeft;
        launcher.Load(Level.shots[index]);
        SetPhase(GamePhase.Aiming);
    }

    /// <summary>Called by the launcher the moment a projectile leaves it.</summary>
    public void NotifyLaunched(Projectile projectile)
    {
        if (Phase != GamePhase.Aiming) return;
        ActiveProjectile = projectile;
        projectile.WorldQuiet = () => builder.IsSettled;
        projectile.QuietSeconds = missSeconds;
        ShotsLeft--;
        mChain = 0;
        ShotsChanged?.Invoke();
        SetPhase(GamePhase.Flying);
        ShotFired?.Invoke(projectile);
        mShotRoutine = StartCoroutine(ShotRoutine(projectile));
    }

    IEnumerator ShotRoutine(Projectile projectile)
    {
        // The projectile decides when it is spent, on the physics step.
        while (projectile != null && !projectile.IsSpent && EnemiesLeft > 0) yield return null;

        SetPhase(GamePhase.Settling);
        float waited = 0f;
        while (waited < settleMaxSeconds && EnemiesLeft > 0)
        {
            waited += Time.deltaTime;
            if (waited >= settleMinSeconds && builder.IsSettled) break;
            yield return null;
        }

        if (EnemiesLeft <= 0)
        {
            yield return new WaitForSeconds(endBeatSeconds);
            Win();
        }
        else if (ShotsLeft <= 0)
        {
            yield return new WaitForSeconds(endBeatSeconds * 0.6f);
            // A late topple can still clear the level during the beat.
            if (EnemiesLeft <= 0) Win();
            else Lose();
        }
        else
        {
            if (projectile != null) projectile.Retire();
            ActiveProjectile = null;
            LoadNextShot();
        }
        mShotRoutine = null;
    }

    // ---- Reports from gameplay objects ---------------------------------------

    public void ReportImpact(ImpactInfo info)
    {
        Impact?.Invoke(info);
    }

    public void ReportEnemyDefeated(Enemy enemy, Vector3 at)
    {
        if (Phase == GamePhase.Won || Phase == GamePhase.Lost) return;
        mChain++;
        EnemiesLeft = Mathf.Max(0, EnemiesLeft - 1);
        int points = enemy.Definition.score + chainBonus * (mChain - 1);
        Score += points;
        EnemiesChanged?.Invoke();
        EnemyDefeated?.Invoke(enemy, points, mChain);
        ScoreAdded?.Invoke(Score, points, at, true);

        if (EnemiesLeft == 0) SlowMo(0.9f);
        else HitStop(0.07f);

        // Enemies can fall after the shot loop has moved on (while aiming the next shot).
        if (EnemiesLeft == 0 && mShotRoutine == null) StartCoroutine(LateWin());
    }

    IEnumerator LateWin()
    {
        yield return new WaitForSeconds(endBeatSeconds);
        Win();
    }

    public void ReportBlockBroken(Block block, Vector3 at, bool byProjectile)
    {
        BlockBroken?.Invoke(block, at, byProjectile);
        if (Phase == GamePhase.Title || Phase == GamePhase.Won || Phase == GamePhase.Lost) return;
        BlocksBroken++;
        int points = block.Definition.material.breakScore;
        if (points <= 0) return;
        Score += points;
        ScoreAdded?.Invoke(Score, points, at, false);
        if (byProjectile) HitStop(0.035f);
    }

    public void ReportBlockToppled(Block block)
    {
        if (Phase == GamePhase.Title || Phase == GamePhase.Won || Phase == GamePhase.Lost) return;
        int points = block.Definition.material.toppleScore;
        if (points <= 0) return;
        Score += points;
        ScoreAdded?.Invoke(Score, points, block.transform.position, false);
    }

    // ---- The ability ----------------------------------------------------------

    /// <summary>Uses the flying projectile's ability. A tap during flight calls this.</summary>
    public bool TriggerAbility()
    {
        if (Paused || Phase != GamePhase.Flying || ActiveProjectile == null) return false;
        if (!ActiveProjectile.UseAbility()) return false;
        AbilityUsed?.Invoke(ActiveProjectile);
        return true;
    }

    /// <summary>
    /// Uses the ability once the shot now on the tee has flown for the given time. It is applied on
    /// the physics step, so a recorded shot plays back the same way every time.
    /// </summary>
    public void ScheduleAbility(float flightSeconds)
    {
        mScheduledAbility = flightSeconds;
    }

    void FixedUpdate()
    {
        if (mScheduledAbility < 0f || Phase != GamePhase.Flying || ActiveProjectile == null) return;
        if (ActiveProjectile.FlightTime < mScheduledAbility) return;
        mScheduledAbility = -1f;
        TriggerAbility();
    }

    // ---- Time ---------------------------------------------------------------

    /// <summary>While above zero, the game runs at this speed: slow while a tap is being taught, fast for the level prover.</summary>
    public float TimeScaleOverride { get; set; }

    /// <summary>Freezes the action for a few frames so a hit lands.</summary>
    public void HitStop(float seconds)
    {
        mHitStopUntil = Mathf.Max(mHitStopUntil, Time.unscaledTime + seconds);
    }

    public void SlowMo(float seconds)
    {
        mSlowMoUntil = Mathf.Max(mSlowMoUntil, Time.unscaledTime + seconds);
    }
}
