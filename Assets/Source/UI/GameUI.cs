using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Every screen around the level: menu, level list, HUD, the first-shot and
/// first-ability hints, pause, settings and the win and lose screens. It only listens
/// to GameFlow and calls its public methods, so the screens can be driven (and
/// tested) without touching gameplay code.
/// </summary>
public class GameUI : MonoBehaviour
{
    [SerializeField] GameFlow flow;
    [SerializeField] Launcher launcher;
    [SerializeField] AudioDirector sound;

    [Header("Layers")]
    [SerializeField] CanvasGroup scrim;
    [SerializeField] CanvasGroup fade;

    [Header("Title")]
    [SerializeField] CanvasGroup titleScreen;
    [SerializeField] RectTransform titleLogo;
    [SerializeField] TextMeshProUGUI titleText;
    [SerializeField] TextMeshProUGUI taglineText;
    [SerializeField] TextMeshProUGUI titleStarsText;
    [SerializeField] GameObject titleStarsPanel;
    [SerializeField] Button playButton;
    [SerializeField] RectTransform playButtonRect;
    [SerializeField] Button titleSettingsButton;

    [Header("Level list")]
    [SerializeField] CanvasGroup levelsScreen;
    [SerializeField] RectTransform levelsGrid;
    [SerializeField] LevelCardView levelCardTemplate;
    [SerializeField] TextMeshProUGUI levelsStarsText;
    [SerializeField] Button levelsBackButton;

    [Header("HUD")]
    [SerializeField] CanvasGroup hud;
    [SerializeField] TextMeshProUGUI scoreText;
    [SerializeField] RectTransform scorePop;
    [SerializeField] TextMeshProUGUI bestText;
    [SerializeField] Image enemyIcon;
    [SerializeField] TextMeshProUGUI enemiesText;
    [SerializeField] RectTransform enemiesPop;
    [SerializeField] RectTransform shotsPanel;
    [SerializeField] RectTransform shotsRow;
    [SerializeField] Image shotIconTemplate;
    [SerializeField] float shotsPanelPadding = 150f;
    [SerializeField] float shotIconSpacing = 56f;
    [SerializeField] Button pauseButton;

    [Header("Level banner")]
    [SerializeField] CanvasGroup banner;
    [SerializeField] TextMeshProUGUI bannerNumber;
    [SerializeField] TextMeshProUGUI bannerName;
    [SerializeField] TextMeshProUGUI bannerTagline;

    [Header("Aim hint")]
    [SerializeField] CanvasGroup hint;
    [SerializeField] RectTransform hintHand;
    [SerializeField] RectTransform hintTrail;
    [SerializeField] TextMeshProUGUI hintText;

    [Header("Ability")]
    [SerializeField] CanvasGroup abilityPrompt;
    [SerializeField] TextMeshProUGUI abilityText;
    [SerializeField] RectTransform abilityRing;
    [SerializeField] CanvasGroup teachOverlay;
    [SerializeField] RectTransform teachFinger;
    [SerializeField] RectTransform teachRing;
    [SerializeField] TextMeshProUGUI teachText;
    [Tooltip("Seconds into a flight before a bird's ability is taught for the first time.")]
    [SerializeField] float teachDelay = 0.55f;
    [SerializeField] float teachTimeScale = 0.08f;

    [Header("Pause")]
    [SerializeField] CanvasGroup pauseScreen;
    [SerializeField] RectTransform pausePanel;
    [SerializeField] Button resumeButton;
    [SerializeField] Button pauseRestartButton;
    [SerializeField] Button pauseSettingsButton;
    [SerializeField] Button pauseLevelsButton;

    [Header("Settings")]
    [SerializeField] CanvasGroup settingsScreen;
    [SerializeField] RectTransform settingsPanel;
    [SerializeField] Slider musicSlider;
    [SerializeField] Slider sfxSlider;
    [SerializeField] Toggle shakeToggle;
    [SerializeField] Button settingsDoneButton;

    [Header("End")]
    [SerializeField] CanvasGroup endScreen;
    [SerializeField] RectTransform endPanel;
    [SerializeField] TextMeshProUGUI endLevelText;
    [SerializeField] TextMeshProUGUI endHeading;
    [SerializeField] Image[] endStars;
    [SerializeField] TextMeshProUGUI endScoreText;
    [SerializeField] TextMeshProUGUI endDetailText;
    [SerializeField] TextMeshProUGUI endBestText;
    [SerializeField] RectTransform newBestBadge;
    [SerializeField] Button nextButton;
    [SerializeField] Button retryButton;
    [SerializeField] Button endLevelsButton;

    readonly List<Image> mShotIcons = new List<Image>();
    readonly List<LevelCardView> mCards = new List<LevelCardView>();
    readonly Dictionary<CanvasGroup, Coroutine> mFades = new Dictionary<CanvasGroup, Coroutine>();
    float mShownScore;
    float mScorePop;
    float mEnemiesPop;
    bool mSettingsFromPause;
    bool mSettingsOpen;
    bool mLevelsOpen;
    bool mHintWanted;
    float mIdleTime;
    float mHintTime;
    bool mBannerShown;
    bool mAbilityShown;
    bool mTeaching;
    float mTeachTime;
    float mNextSliderBlip;

    // ---- Setup -----------------------------------------------------------------

    void Awake()
    {
        titleText.text = GameInfo.Title;
        taglineText.text = GameInfo.Tagline;

        playButton.onClick.AddListener(OnPlay);
        titleSettingsButton.onClick.AddListener(() => OpenSettings(false));
        levelsBackButton.onClick.AddListener(CloseLevels);
        pauseButton.onClick.AddListener(() => flow.Pause());
        resumeButton.onClick.AddListener(() => flow.Resume());
        pauseRestartButton.onClick.AddListener(() => flow.Restart());
        pauseSettingsButton.onClick.AddListener(() => OpenSettings(true));
        pauseLevelsButton.onClick.AddListener(() => flow.GoToLevels());
        settingsDoneButton.onClick.AddListener(CloseSettings);
        nextButton.onClick.AddListener(() => flow.NextLevel());
        retryButton.onClick.AddListener(() => flow.Restart());
        endLevelsButton.onClick.AddListener(() => flow.GoToLevels());

        musicSlider.SetValueWithoutNotify(SaveData.MusicVolume);
        sfxSlider.SetValueWithoutNotify(SaveData.SfxVolume);
        shakeToggle.SetIsOnWithoutNotify(SaveData.ScreenShake);
        musicSlider.onValueChanged.AddListener(v => sound.SetMusicGain(v));
        sfxSlider.onValueChanged.AddListener(OnSfxChanged);
        shakeToggle.onValueChanged.AddListener(v => SaveData.ScreenShake = v);

        foreach (CanvasGroup group in new[] { titleScreen, levelsScreen, hud, hint, banner, abilityPrompt, teachOverlay, pauseScreen, settingsScreen, endScreen, scrim })
            SetInstant(group, false);
        SetInstant(fade, true);
        shotIconTemplate.gameObject.SetActive(false);
        levelCardTemplate.gameObject.SetActive(false);
    }

    void OnEnable()
    {
        flow.PhaseChanged += OnPhaseChanged;
        flow.PausedChanged += OnPausedChanged;
        flow.ScoreAdded += OnScoreAdded;
        flow.ShotsChanged += RefreshShots;
        flow.EnemiesChanged += OnEnemiesChanged;
        flow.AbilityUsed += OnAbilityUsed;
        flow.Leaving += OnLeaving;
        launcher.Fired += OnFired;
    }

    void OnDisable()
    {
        flow.PhaseChanged -= OnPhaseChanged;
        flow.PausedChanged -= OnPausedChanged;
        flow.ScoreAdded -= OnScoreAdded;
        flow.ShotsChanged -= RefreshShots;
        flow.EnemiesChanged -= OnEnemiesChanged;
        flow.AbilityUsed -= OnAbilityUsed;
        flow.Leaving -= OnLeaving;
        launcher.Fired -= OnFired;
    }

    void Start()
    {
        LevelDefinition level = flow.Level;
        if (level.enemies.Count > 0 && level.enemies[0].enemy.icon != null) enemyIcon.sprite = level.enemies[0].enemy.icon;
        BuildShotQueue();
        BuildLevelCards();
        RefreshBest();
        RefreshShots();
        OnEnemiesChanged();
        scoreText.text = "0";
        Show(fade, false, 0.45f);
    }

    // ---- Game events -------------------------------------------------------------

    void OnPhaseChanged(GamePhase phase)
    {
        switch (phase)
        {
            case GamePhase.Title:
                Show(titleScreen, true, 0.5f);
                StartCoroutine(Ease.Tween(0.7f, t => titleLogo.localScale = Vector3.one * Mathf.LerpUnclamped(0.7f, 1f, t), Ease.OutBack));
                if (flow.OpenLevelsOnStart) OpenLevels();
                break;
            case GamePhase.Aiming:
                Show(titleScreen, false, 0.3f);
                if (mLevelsOpen)
                {
                    mLevelsOpen = false;
                    Show(levelsScreen, false, 0.2f);
                    Show(scrim, false, 0.2f);
                }
                Show(hud, true, 0.4f);
                mIdleTime = 0f;
                if (!mBannerShown) StartCoroutine(ShowBanner());
                break;
            case GamePhase.Won:
            case GamePhase.Lost:
                StartCoroutine(EndSequence(phase == GamePhase.Won));
                break;
        }
    }

    // The level's number, name and one line about it, shown as the level starts.
    IEnumerator ShowBanner()
    {
        mBannerShown = true;
        LevelDefinition level = flow.Level;
        bannerNumber.text = "LEVEL " + (flow.LevelIndex + 1);
        bannerName.text = level.displayName.ToUpperInvariant();
        bannerTagline.text = level.tagline;
        yield return Ease.Wait(0.5f);
        Show(banner, true, 0.35f, false);
        yield return Ease.Wait(2.6f);
        Show(banner, false, 0.5f, false);
    }

    void OnPausedChanged(bool paused)
    {
        if (paused)
        {
            Show(scrim, true, 0.2f);
            ShowPanel(pauseScreen, pausePanel, true);
        }
        else
        {
            if (mSettingsOpen) CloseSettingsInstant();
            Show(scrim, false, 0.2f);
            ShowPanel(pauseScreen, pausePanel, false);
        }
    }

    void OnScoreAdded(int total, int points, Vector3 at, bool major)
    {
        mScorePop = major ? 1f : Mathf.Max(mScorePop, 0.45f);
    }

    void OnEnemiesChanged()
    {
        enemiesText.text = flow.EnemiesLeft + "<size=60%><color=#A9ADD6> / " + flow.EnemiesTotal + "</color></size>";
        mEnemiesPop = 1f;
    }

    void OnFired(Projectile projectile, Vector3 velocity)
    {
        if (!SaveData.TutorialDone)
        {
            SaveData.TutorialDone = true;
            SaveData.Flush();
        }
    }

    void OnLeaving()
    {
        EndTeaching();
        Show(fade, true, 0.3f);
    }

    // ---- Shot queue ----------------------------------------------------------------

    // One icon per shot the level gives, in firing order.
    void BuildShotQueue()
    {
        foreach (ProjectileDefinition shot in flow.Level.shots)
        {
            Image icon = Instantiate(shotIconTemplate, shotsRow);
            icon.sprite = shot.icon;
            icon.gameObject.SetActive(true);
            mShotIcons.Add(icon);
        }
    }

    // Fired shots leave the queue; the one on the tee is drawn larger.
    void RefreshShots()
    {
        int used = flow.ShotsTotal - flow.ShotsLeft;
        // While a shot is on the tee it is still "left"; once fired, the next one steps up.
        for (int i = 0; i < mShotIcons.Count; i++)
        {
            bool waiting = i >= used;
            mShotIcons[i].gameObject.SetActive(waiting);
            if (!waiting) continue;
            bool next = i == used;
            mShotIcons[i].rectTransform.localScale = Vector3.one * (next ? 1.2f : 0.82f);
            mShotIcons[i].color = next ? Color.white : new Color(1f, 1f, 1f, 0.82f);
        }
        float width = shotsPanelPadding + Mathf.Max(1, flow.ShotsLeft) * shotIconSpacing;
        shotsPanel.sizeDelta = new Vector2(width, shotsPanel.sizeDelta.y);
    }

    // ---- Level list -----------------------------------------------------------------

    void BuildLevelCards()
    {
        LevelCatalog catalog = flow.Catalog;
        for (int i = 0; i < catalog.Count; i++)
        {
            LevelCardView card = Instantiate(levelCardTemplate, levelsGrid);
            card.gameObject.SetActive(true);
            mCards.Add(card);
        }
        RefreshLevelCards();
    }

    void RefreshLevelCards()
    {
        LevelCatalog catalog = flow.Catalog;
        int total = 0;
        for (int i = 0; i < mCards.Count; i++)
        {
            int index = i;
            int stars = SaveData.BestStars(catalog[i].id);
            total += stars;
            mCards[i].Set(i + 1, catalog[i].displayName, stars, flow.IsUnlocked(i), i == flow.LevelIndex, () => flow.PlayLevel(index));
        }
        string summary = total + " / " + catalog.Count * 3;
        levelsStarsText.text = summary;
        titleStarsText.text = summary;
        titleStarsPanel.SetActive(total > 0);
    }

    void OpenLevels()
    {
        if (mLevelsOpen) return;
        mLevelsOpen = true;
        RefreshLevelCards();
        Show(scrim, true, 0.25f);
        Show(titleScreen, false, 0.2f);
        Show(levelsScreen, true, 0.3f);
        for (int i = 0; i < mCards.Count; i++)
        {
            RectTransform rect = (RectTransform)mCards[i].transform;
            float delay = i * 0.035f;
            StartCoroutine(PopIn(rect, delay));
        }
    }

    IEnumerator PopIn(RectTransform rect, float delay)
    {
        rect.localScale = Vector3.one * 0.6f;
        yield return Ease.Wait(delay);
        yield return Ease.Tween(0.3f, t => rect.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, t), Ease.OutBack);
    }

    void CloseLevels()
    {
        if (!mLevelsOpen) return;
        mLevelsOpen = false;
        Show(levelsScreen, false, 0.2f);
        Show(scrim, false, 0.2f);
        Show(titleScreen, true, 0.25f);
    }

    void RefreshBest()
    {
        int best = SaveData.BestScore(flow.Level.id);
        bestText.text = best > 0 ? "BEST " + best.ToString("N0") : "";
    }

    // ---- Per frame -----------------------------------------------------------------

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        HandleKeys();

        // Counters count up; they never snap.
        if (!Mathf.Approximately(mShownScore, flow.Score))
        {
            mShownScore = Mathf.MoveTowards(mShownScore, flow.Score, Mathf.Max(600f, Mathf.Abs(flow.Score - mShownScore) * 6f) * dt);
            scoreText.text = Mathf.RoundToInt(mShownScore).ToString("N0");
        }
        mScorePop = Mathf.MoveTowards(mScorePop, 0f, dt * 4f);
        scorePop.localScale = Vector3.one * (1f + 0.22f * Ease.OutCubic(mScorePop));
        mEnemiesPop = Mathf.MoveTowards(mEnemiesPop, 0f, dt * 3.5f);
        enemiesPop.localScale = Vector3.one * (1f + 0.3f * Ease.OutCubic(mEnemiesPop));

        // The play button breathes so it reads as the thing to press.
        if (flow.Phase == GamePhase.Title)
            playButtonRect.localScale = Vector3.one * (1f + 0.035f * Mathf.Sin(Time.unscaledTime * 3.2f));

        UpdateHint(dt);
        UpdateAbility(dt);
    }

    void HandleKeys()
    {
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
        {
            if (mSettingsOpen) CloseSettings();
            else if (mLevelsOpen) CloseLevels();
            else flow.TogglePause();
        }
        if (Input.GetKeyDown(KeyCode.Space) && flow.Phase == GamePhase.Flying) flow.TriggerAbility();
        if (flow.Phase == GamePhase.Title && !mSettingsOpen && !mLevelsOpen && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)))
            OnPlay();
        if ((flow.Phase == GamePhase.Won || flow.Phase == GamePhase.Lost) && Input.GetKeyDown(KeyCode.R))
            flow.Restart();
    }

    // The how-to-play is taught on the first shot: a hand that drags back and lets go.
    // It comes back if the player sits on a loaded shot without touching anything.
    void UpdateHint(float dt)
    {
        bool waiting = flow.Phase == GamePhase.Aiming && !flow.Paused && launcher.CanAim && !launcher.Aiming;
        mIdleTime = waiting ? mIdleTime + dt : 0f;
        bool want = waiting && (!SaveData.TutorialDone ? mIdleTime > 0.8f : mIdleTime > 7f);
        if (want != mHintWanted)
        {
            mHintWanted = want;
            mHintTime = 0f;
            Show(hint, want, want ? 0.4f : 0.15f, false);
        }
        if (!want) return;

        // Loop: press, pull down and a little sideways, hold, release.
        mHintTime += dt;
        float t = Mathf.Repeat(mHintTime, 2.4f);
        float pull = t < 0.3f ? 0f : t < 1.3f ? Ease.InOutCubic((t - 0.3f) / 1f) : t < 1.8f ? 1f : 0f;
        float alpha = t < 0.3f ? t / 0.3f : t < 1.8f ? 1f : Mathf.Clamp01(1f - (t - 1.8f) / 0.25f);
        Vector2 start = new Vector2(0f, 300f);
        Vector2 end = new Vector2(-64f, 136f);
        hintHand.anchoredPosition = Vector2.Lerp(start, end, pull);
        hintHand.localScale = Vector3.one * (t > 0.2f && t < 1.8f ? 0.9f : 1.05f);
        Vector2 delta = hintHand.anchoredPosition - start;
        hintTrail.anchoredPosition = start;
        hintTrail.sizeDelta = new Vector2(delta.magnitude, hintTrail.sizeDelta.y);
        hintTrail.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        hintHand.GetComponent<CanvasGroup>().alpha = alpha;
        hintTrail.GetComponent<CanvasGroup>().alpha = alpha * 0.7f;
    }

    // ---- Abilities --------------------------------------------------------------------

    // While a tap would do something, say so. The first time a bird flies, the game
    // slows right down and shows the tap, so the ability is learned by doing it.
    void UpdateAbility(float dt)
    {
        Projectile projectile = flow.ActiveProjectile;
        bool available = flow.Phase == GamePhase.Flying && !flow.Paused && projectile != null && projectile.AbilityAvailable;
        if (available != mAbilityShown)
        {
            mAbilityShown = available;
            if (available) abilityText.text = "TAP  ·  " + projectile.Definition.abilityLabel;
            Show(abilityPrompt, available, 0.12f, false);
        }
        if (available) abilityRing.localScale = Vector3.one * (1f + 0.16f * Mathf.Sin(Time.unscaledTime * 11f));

        bool teach = available && flow.Level.abilityHints && !SaveData.Taught(projectile.Definition.id) && (mTeaching || TeachingMoment(projectile));
        if (teach && !mTeaching)
        {
            mTeaching = true;
            mTeachTime = 0f;
            flow.TimeScaleOverride = teachTimeScale;
            teachText.text = "TAP TO " + projectile.Definition.abilityLabel;
            Show(teachOverlay, true, 0.15f, false);
            sound.PlayPrompt();
        }
        if (!mTeaching) return;

        mTeachTime += dt;
        // A finger tapping: press, a ring spreading from it, lift.
        float t = Mathf.Repeat(mTeachTime, 0.9f) / 0.9f;
        teachFinger.localScale = Vector3.one * (t < 0.25f ? Mathf.Lerp(1.1f, 0.8f, t / 0.25f) : Mathf.Lerp(0.8f, 1.1f, (t - 0.25f) / 0.75f));
        teachRing.localScale = Vector3.one * Mathf.Lerp(0.6f, 1.8f, Ease.OutCubic(t));
        teachRing.GetComponent<CanvasGroup>().alpha = 1f - t;
        if (!available || mTeachTime > 6f) EndTeaching();
    }

    // The first-time prompt comes when the ability would do its job, not a fixed time after launch.
    bool TeachingMoment(Projectile projectile)
    {
        if (projectile.FlightTime < teachDelay) return false;
        Vector3 velocity = projectile.Body.linearVelocity;
        switch (projectile.Definition.ability)
        {
            case AbilityKind.Drill:
                // On the way down, pointing into the structures.
                return velocity.y < -3f;
            case AbilityKind.Dive:
                // Just as it comes over a target; failing that, well past the top of the arc.
                Vector3 ahead = projectile.transform.position + new Vector3(velocity.x, 0f, velocity.z) * 0.1f;
                foreach (Enemy enemy in FindObjectsByType<Enemy>())
                {
                    if (enemy.Defeated) continue;
                    Vector3 to = enemy.transform.position - ahead;
                    if (to.y < -2f && to.x * to.x + to.z * to.z < 1.5f * 1.5f) return true;
                }
                return velocity.y < -9f;
            default:
                // The flap: at the top of the arc.
                return velocity.y < 1f;
        }
    }

    void OnAbilityUsed(Projectile projectile)
    {
        string id = projectile.Definition.id;
        if (!SaveData.Taught(id)) SaveData.MarkTaught(id);
        EndTeaching();
    }

    void EndTeaching()
    {
        if (!mTeaching) return;
        mTeaching = false;
        flow.TimeScaleOverride = 0f;
        Show(teachOverlay, false, 0.15f, false);
    }

    // ---- Buttons ---------------------------------------------------------------------

    void OnPlay()
    {
        // With more than one level the menu leads to the level list.
        if (flow.Catalog.Count > 1) OpenLevels();
        else flow.StartRun();
    }

    void OpenSettings(bool fromPause)
    {
        mSettingsFromPause = fromPause;
        mSettingsOpen = true;
        if (fromPause) ShowPanel(pauseScreen, pausePanel, false);
        else
        {
            Show(scrim, true, 0.2f);
            Show(titleScreen, false, 0.2f);
        }
        ShowPanel(settingsScreen, settingsPanel, true);
    }

    void CloseSettings()
    {
        if (!mSettingsOpen) return;
        mSettingsOpen = false;
        SaveData.Flush();
        ShowPanel(settingsScreen, settingsPanel, false);
        if (mSettingsFromPause) ShowPanel(pauseScreen, pausePanel, true);
        else
        {
            Show(scrim, false, 0.2f);
            Show(titleScreen, true, 0.25f);
        }
    }

    void CloseSettingsInstant()
    {
        mSettingsOpen = false;
        SaveData.Flush();
        ShowPanel(settingsScreen, settingsPanel, false);
    }

    void OnSfxChanged(float value)
    {
        sound.SetSfxGain(value);
        // Let the slider be heard as it moves.
        if (Time.unscaledTime > mNextSliderBlip)
        {
            mNextSliderBlip = Time.unscaledTime + 0.12f;
            sound.PlayClick();
        }
    }

    // ---- End screens ---------------------------------------------------------------------

    IEnumerator EndSequence(bool won)
    {
        EndTeaching();
        Show(hud, false, 0.3f);
        Show(hint, false, 0.1f, false);
        Show(banner, false, 0.1f, false);
        yield return Ease.Wait(won ? 1.1f : 0.7f);

        endLevelText.text = "LEVEL " + (flow.LevelIndex + 1) + "  ·  " + flow.Level.displayName.ToUpperInvariant();
        endHeading.text = won ? (flow.HasNextLevel ? "LEVEL CLEARED" : "ALL CLEARED!") : "OUT OF SHOTS";
        endHeading.color = won ? Palette.Good : Palette.Bad;
        endScoreText.text = "0";
        endBestText.text = "";
        newBestBadge.gameObject.SetActive(false);
        nextButton.gameObject.SetActive(won && flow.HasNextLevel);
        if (won)
        {
            endDetailText.text = flow.ShotsLeft > 0
                ? flow.ShotsLeft + (flow.ShotsLeft == 1 ? " shot" : " shots") + " to spare   <color=#FFC83D>+" + flow.ShotBonus.ToString("N0") + "</color>"
                : "Cleared with the last shot";
        }
        else
        {
            endDetailText.text = flow.EnemiesLeft + (flow.EnemiesLeft == 1 ? " raccoon" : " raccoons") + " still standing";
        }
        for (int i = 0; i < endStars.Length; i++)
        {
            endStars[i].color = Palette.WithAlpha(Palette.Ink, 0.5f);
            endStars[i].rectTransform.localScale = Vector3.one * 0.85f;
        }

        Show(scrim, true, 0.35f);
        ShowPanel(endScreen, endPanel, true);
        yield return Ease.Wait(0.45f);

        // Stars land one at a time, each a little higher in pitch.
        for (int i = 0; i < flow.Stars && i < endStars.Length; i++)
        {
            Image starImage = endStars[i];
            starImage.color = Palette.Accent;
            sound.PlayStar(i);
            StartCoroutine(Ease.Tween(0.4f, t => starImage.rectTransform.localScale = Vector3.one * Mathf.LerpUnclamped(1.9f, 1f, t), Ease.OutBack));
            yield return Ease.Wait(0.32f);
        }

        // Then the score counts up.
        int final = flow.Score;
        float tickAt = 0f;
        yield return Ease.Tween(Mathf.Lerp(0.3f, 1.1f, Mathf.InverseLerp(0f, 8000f, final)), t =>
        {
            endScoreText.text = Mathf.RoundToInt(final * t).ToString("N0");
            if (t >= tickAt && final > 0)
            {
                tickAt = t + 0.07f;
                sound.PlayScoreTick(t);
            }
        }, Ease.OutCubic);
        endScoreText.text = final.ToString("N0");

        if (flow.NewBest)
        {
            newBestBadge.gameObject.SetActive(true);
            sound.PlayStar(3);
            yield return Ease.Tween(0.45f, t => newBestBadge.localScale = Vector3.one * Mathf.LerpUnclamped(0f, 1f, t), Ease.OutBack);
        }
        else
        {
            int best = SaveData.BestScore(flow.Level.id);
            endBestText.text = best > 0 ? "BEST " + best.ToString("N0") : "";
        }
    }

    // ---- Showing and hiding ------------------------------------------------------------

    static void SetInstant(CanvasGroup group, bool visible)
    {
        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
        group.gameObject.SetActive(visible);
    }

    void Show(CanvasGroup group, bool visible, float seconds, bool takesInput = true)
    {
        if (mFades.TryGetValue(group, out Coroutine running) && running != null) StopCoroutine(running);
        if (visible) group.gameObject.SetActive(true);
        group.interactable = visible && takesInput;
        group.blocksRaycasts = visible && takesInput;
        mFades[group] = StartCoroutine(FadeRoutine(group, visible, seconds));
    }

    IEnumerator FadeRoutine(CanvasGroup group, bool visible, float seconds)
    {
        float from = group.alpha;
        float to = visible ? 1f : 0f;
        yield return Ease.Tween(seconds, t => group.alpha = Mathf.Lerp(from, to, t), Ease.OutCubic);
        if (!visible) group.gameObject.SetActive(false);
    }

    void ShowPanel(CanvasGroup group, RectTransform panel, bool visible)
    {
        Show(group, visible, visible ? 0.25f : 0.15f);
        if (visible)
            StartCoroutine(Ease.Tween(0.35f, t => panel.localScale = Vector3.one * Mathf.LerpUnclamped(0.85f, 1f, t), Ease.OutBack));
    }
}
