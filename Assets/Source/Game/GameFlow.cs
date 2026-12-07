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

    [SerializeField] LevelDefinition level;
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
    public LevelDefinition Level { get { return level; } }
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
    /// <summary>Raised just before the scene is reloaded, so the UI can fade out.</summary>
    public event Action Leaving;

    int mChain;
    float mHitStopUntil;
    float mSlowMoUntil;
    bool mLeaving;
    Coroutine mShotRoutine;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        ShotsTotal = ShotsLeft = level.shots.Count;
    }

    void Start()
    {
        builder.Build(level);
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
    public void Restart() { Leave(true); }

    /// <summary>Reloads the level and shows the menu.</summary>
    public void GoToTitle() { Leave(false); }

    public void Win()
    {
        if (Phase == GamePhase.Won || Phase == GamePhase.Lost || Phase == GamePhase.Title) return;
        ShotBonus = ShotsLeft * level.unusedShotBonus;
        Score += ShotBonus;
        Stars = level.StarsFor(Score, true);
        NewBest = SaveData.RecordResult(level.id, Score, Stars);
        SetPhase(GamePhase.Won);
    }

    public void Lose()
    {
        if (Phase == GamePhase.Won || Phase == GamePhase.Lost || Phase == GamePhase.Title) return;
        Stars = 0;
        NewBest = false;
        SetPhase(GamePhase.Lost);
    }

    void Leave(bool skipTitle)
    {
        if (mLeaving) return;
        mLeaving = true;
        sSkipTitleOnLoad = skipTitle;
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
        launcher.Load(level.shots[index]);
        SetPhase(GamePhase.Aiming);
    }

    /// <summary>Called by the launcher the moment a projectile leaves it.</summary>
    public void NotifyLaunched(Projectile projectile)
    {
        if (Phase != GamePhase.Aiming) return;
        ActiveProjectile = projectile;
        ShotsLeft--;
        mChain = 0;
        ShotsChanged?.Invoke();
        SetPhase(GamePhase.Flying);
        ShotFired?.Invoke(projectile);
        mShotRoutine = StartCoroutine(ShotRoutine(projectile));
    }

    IEnumerator ShotRoutine(Projectile projectile)
    {
        // The shot is over when the projectile is spent, or sooner if it has landed and
        // nothing it could still affect is moving (a miss rolling away across the grass).
        while (projectile != null && !projectile.IsSpent && EnemiesLeft > 0)
        {
            if (projectile.TimeSinceHit > missSeconds && builder.IsSettled) break;
            yield return null;
        }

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

    public void ReportBlockToppled(Block block)
    {
        if (Phase == GamePhase.Title || Phase == GamePhase.Won || Phase == GamePhase.Lost) return;
        int points = block.Definition.toppleScore;
        if (points <= 0) return;
        Score += points;
        ScoreAdded?.Invoke(Score, points, block.transform.position, false);
    }

    // ---- Time ---------------------------------------------------------------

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
