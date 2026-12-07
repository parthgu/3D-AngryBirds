using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Every screen around the level: menu, HUD, first-shot hint, pause, settings and the
/// win and lose screens. It only listens to GameFlow and calls its public methods,
/// so the screens can be driven (and tested) without touching gameplay code.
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
    [SerializeField] TextMeshProUGUI titleBestText;
    [SerializeField] GameObject titleBestPanel;
    [SerializeField] Image[] titleStars;
    [SerializeField] Button playButton;
    [SerializeField] RectTransform playButtonRect;
    [SerializeField] Button titleSettingsButton;

    [Header("HUD")]
    [SerializeField] CanvasGroup hud;
    [SerializeField] TextMeshProUGUI scoreText;
    [SerializeField] RectTransform scorePop;
    [SerializeField] TextMeshProUGUI bestText;
    [SerializeField] TextMeshProUGUI enemiesText;
    [SerializeField] RectTransform enemiesPop;
    [SerializeField] RectTransform shotsRow;
    [SerializeField] Image shotPipTemplate;
    [SerializeField] float shotsPanelPadding = 164f;
    [SerializeField] float shotPipSpacing = 38f;
    [SerializeField] Button pauseButton;

    [Header("Hint")]
    [SerializeField] CanvasGroup hint;
    [SerializeField] RectTransform hintHand;
    [SerializeField] RectTransform hintTrail;
    [SerializeField] TextMeshProUGUI hintText;

    [Header("Pause")]
    [SerializeField] CanvasGroup pauseScreen;
    [SerializeField] RectTransform pausePanel;
    [SerializeField] Button resumeButton;
    [SerializeField] Button pauseRestartButton;
    [SerializeField] Button pauseSettingsButton;
    [SerializeField] Button pauseMenuButton;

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
    [SerializeField] TextMeshProUGUI endHeading;
    [SerializeField] Image[] endStars;
    [SerializeField] TextMeshProUGUI endScoreText;
    [SerializeField] TextMeshProUGUI endDetailText;
    [SerializeField] TextMeshProUGUI endBestText;
    [SerializeField] RectTransform newBestBadge;
    [SerializeField] Button retryButton;
    [SerializeField] Button endMenuButton;

    readonly List<Image> mPips = new List<Image>();
    readonly Dictionary<CanvasGroup, Coroutine> mFades = new Dictionary<CanvasGroup, Coroutine>();
    float mShownScore;
    float mScorePop;
    float mEnemiesPop;
    bool mSettingsFromPause;
    bool mSettingsOpen;
    bool mHintWanted;
    float mIdleTime;
    float mHintTime;

    // ---- Setup -----------------------------------------------------------------

    void Awake()
    {
        titleText.text = GameInfo.Title;
        taglineText.text = GameInfo.Tagline;

        playButton.onClick.AddListener(OnPlay);
        titleSettingsButton.onClick.AddListener(() => OpenSettings(false));
        pauseButton.onClick.AddListener(() => flow.Pause());
        resumeButton.onClick.AddListener(() => flow.Resume());
        pauseRestartButton.onClick.AddListener(() => flow.Restart());
        pauseSettingsButton.onClick.AddListener(() => OpenSettings(true));
        pauseMenuButton.onClick.AddListener(() => flow.GoToTitle());
        settingsDoneButton.onClick.AddListener(CloseSettings);
        retryButton.onClick.AddListener(() => flow.Restart());
        endMenuButton.onClick.AddListener(() => flow.GoToTitle());

        musicSlider.SetValueWithoutNotify(SaveData.MusicVolume);
        sfxSlider.SetValueWithoutNotify(SaveData.SfxVolume);
        shakeToggle.SetIsOnWithoutNotify(SaveData.ScreenShake);
        musicSlider.onValueChanged.AddListener(v => sound.SetMusicGain(v));
        sfxSlider.onValueChanged.AddListener(OnSfxChanged);
        shakeToggle.onValueChanged.AddListener(v => SaveData.ScreenShake = v);

        SetInstant(titleScreen, false);
        SetInstant(hud, false);
        SetInstant(hint, false);
        SetInstant(pauseScreen, false);
        SetInstant(settingsScreen, false);
        SetInstant(endScreen, false);
        SetInstant(scrim, false);
        SetInstant(fade, true);
        shotPipTemplate.gameObject.SetActive(false);
    }

    void OnEnable()
    {
        flow.PhaseChanged += OnPhaseChanged;
        flow.PausedChanged += OnPausedChanged;
        flow.ScoreAdded += OnScoreAdded;
        flow.ShotsChanged += RefreshShots;
        flow.EnemiesChanged += OnEnemiesChanged;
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
        flow.Leaving -= OnLeaving;
        launcher.Fired -= OnFired;
    }

    void Start()
    {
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
                break;
            case GamePhase.Aiming:
                Show(titleScreen, false, 0.3f);
                Show(hud, true, 0.4f);
                mIdleTime = 0f;
                break;
            case GamePhase.Won:
            case GamePhase.Lost:
                StartCoroutine(EndSequence(phase == GamePhase.Won));
                break;
        }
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
        Show(fade, true, 0.3f);
    }

    void RefreshShots()
    {
        while (mPips.Count < flow.ShotsTotal)
        {
            Image pip = Instantiate(shotPipTemplate, shotsRow);
            pip.gameObject.SetActive(true);
            mPips.Add(pip);
        }
        // The panel grows with the number of shots the level gives.
        var panel = (RectTransform)shotsRow.parent;
        panel.sizeDelta = new Vector2(shotsPanelPadding + flow.ShotsTotal * shotPipSpacing, panel.sizeDelta.y);

        for (int i = 0; i < mPips.Count; i++)
        {
            bool available = i < flow.ShotsLeft;
            mPips[i].color = available ? Palette.Accent : Palette.WithAlpha(Palette.TextDim, 0.35f);
            mPips[i].rectTransform.localScale = Vector3.one * (available ? 1f : 0.7f);
        }
    }

    void RefreshBest()
    {
        int best = SaveData.BestScore(flow.Level.id);
        int stars = SaveData.BestStars(flow.Level.id);
        bestText.text = best > 0 ? "BEST " + best.ToString("N0") : "";
        titleBestText.text = best > 0 ? "BEST  " + best.ToString("N0") : "";
        titleBestPanel.SetActive(best > 0);
        for (int i = 0; i < titleStars.Length; i++)
        {
            titleStars[i].gameObject.SetActive(best > 0);
            titleStars[i].color = i < stars ? Palette.Accent : Palette.WithAlpha(Palette.TextDim, 0.35f);
        }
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
    }

    void HandleKeys()
    {
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
        {
            if (mSettingsOpen) CloseSettings();
            else flow.TogglePause();
        }
        if (flow.Phase == GamePhase.Title && !mSettingsOpen && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)))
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

    // ---- Buttons ---------------------------------------------------------------------

    void OnPlay()
    {
        flow.StartRun();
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

    float mNextSliderBlip;

    // ---- End screens ---------------------------------------------------------------------

    IEnumerator EndSequence(bool won)
    {
        Show(hud, false, 0.3f);
        Show(hint, false, 0.1f, false);
        yield return Ease.Wait(won ? 1.1f : 0.7f);

        endHeading.text = won ? "LEVEL CLEARED" : "OUT OF SHOTS";
        endHeading.color = won ? Palette.Good : Palette.Bad;
        endScoreText.text = "0";
        endBestText.text = "";
        newBestBadge.gameObject.SetActive(false);
        if (won)
        {
            endDetailText.text = flow.ShotsLeft > 0
                ? flow.ShotsLeft + (flow.ShotsLeft == 1 ? " shot" : " shots") + " to spare   <color=#FFC83D>+" + flow.ShotBonus.ToString("N0") + "</color>"
                : "Cleared with the last shot";
        }
        else
        {
            endDetailText.text = flow.EnemiesLeft + (flow.EnemiesLeft == 1 ? " tin bot" : " tin bots") + " still standing";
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
