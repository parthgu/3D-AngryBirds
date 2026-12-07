using UnityEngine;

/// <summary>
/// All sound. Listens to the game's events and plays the matching clip, scaled by
/// how hard things hit. Volume runs through two gains (music and effects) that the
/// settings sliders own, so nothing else sets AudioSource volume directly.
/// </summary>
public class AudioDirector : MonoBehaviour
{
    public static AudioDirector Instance { get; private set; }

    [SerializeField] GameFlow flow;
    [SerializeField] Launcher launcher;

    [Header("Clips")]
    [SerializeField] AudioClip music;
    [SerializeField] AudioClip ambience;
    [SerializeField] AudioClip wind;
    [SerializeField] AudioClip uiClick;
    [SerializeField] AudioClip uiBack;
    [SerializeField] AudioClip aimTick;
    [SerializeField] AudioClip launch;
    [SerializeField] AudioClip reload;
    [SerializeField] AudioClip[] impactWood;
    [SerializeField] AudioClip impactGround;
    [SerializeField] AudioClip impactSoft;
    [SerializeField] AudioClip impactHeavy;
    [Tooltip("Used when a target's definition has no knock-out sound of its own.")]
    [SerializeField] AudioClip knockoutFallback;
    [SerializeField] AudioClip scoreTick;
    [SerializeField] AudioClip star;
    [SerializeField] AudioClip win;
    [SerializeField] AudioClip lose;

    [Header("Mix")]
    [SerializeField] float musicLevel = 0.5f;
    [SerializeField] float ambienceLevel = 0.35f;
    [SerializeField] float windLevel = 0.55f;
    [SerializeField] int voices = 10;
    [Tooltip("At most this many impact sounds start within any tenth of a second.")]
    [SerializeField] int impactsPerWindow = 4;

    AudioSource mMusic;
    AudioSource mAmbience;
    AudioSource mWind;
    AudioSource[] mVoices;
    int mNextVoice;
    float mMusicDuck = 1f;
    float mMusicDuckTarget = 1f;
    float mWindowStart;
    int mWindowCount;
    int mLastPowerStep;
    float mBreakWindowStart;
    int mBreakWindowCount;
    float mWindLevel;

    public float MusicGain { get; private set; }
    public float SfxGain { get; private set; }

    void Awake()
    {
        Instance = this;
        MusicGain = SaveData.MusicVolume;
        SfxGain = SaveData.SfxVolume;

        mMusic = NewSource("Music", music, true);
        mAmbience = NewSource("Ambience", ambience, true);
        mWind = NewSource("Wind", wind, true);
        mVoices = new AudioSource[voices];
        for (int i = 0; i < voices; i++) mVoices[i] = NewSource("Voice " + i, null, false);
    }

    AudioSource NewSource(string label, AudioClip clip, bool loop)
    {
        var go = new GameObject(label);
        go.transform.SetParent(transform, false);
        var source = go.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = loop;
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.volume = 0f;
        return source;
    }

    void OnEnable()
    {
        flow.PhaseChanged += OnPhaseChanged;
        flow.PausedChanged += OnPausedChanged;
        flow.Impact += OnImpact;
        flow.EnemyDefeated += OnEnemyDefeated;
        flow.BlockBroken += OnBlockBroken;
        flow.AbilityUsed += OnAbilityUsed;
        launcher.Fired += OnFired;
        launcher.Loading += OnLoading;
        launcher.AimChanged += OnAimChanged;
    }

    void OnDisable()
    {
        flow.PhaseChanged -= OnPhaseChanged;
        flow.PausedChanged -= OnPausedChanged;
        flow.Impact -= OnImpact;
        flow.EnemyDefeated -= OnEnemyDefeated;
        flow.BlockBroken -= OnBlockBroken;
        flow.AbilityUsed -= OnAbilityUsed;
        launcher.Fired -= OnFired;
        launcher.Loading -= OnLoading;
        launcher.AimChanged -= OnAimChanged;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // A hidden browser tab stops the game loop but not looping audio, so silence it ourselves.
    void OnApplicationFocus(bool focused)
    {
        if (!Application.isEditor) AudioListener.pause = !focused;
    }

    void Start()
    {
        AudioListener.pause = false;
        if (music != null) mMusic.Play();
        if (ambience != null) mAmbience.Play();
        if (wind != null) mWind.Play();
    }

    // ---- Gains (the settings sliders call these) -------------------------------

    public void SetMusicGain(float value)
    {
        MusicGain = Mathf.Clamp01(value);
        SaveData.MusicVolume = MusicGain;
    }

    public void SetSfxGain(float value)
    {
        SfxGain = Mathf.Clamp01(value);
        SaveData.SfxVolume = SfxGain;
    }

    void Update()
    {
        mMusicDuck = Mathf.MoveTowards(mMusicDuck, mMusicDuckTarget, Time.unscaledDeltaTime * 1.5f);
        mMusic.volume = musicLevel * MusicGain * mMusicDuck;
        mAmbience.volume = ambienceLevel * SfxGain;

        // The wind follows the projectile's speed until it first hits something.
        float target = 0f;
        float pitch = 1f;
        Projectile projectile = flow.ActiveProjectile;
        if (projectile != null && projectile.Launched && !projectile.HasHit && !flow.Paused)
        {
            float speed = Mathf.InverseLerp(4f, 30f, projectile.Speed);
            target = speed;
            pitch = Mathf.Lerp(0.8f, 1.35f, speed);
        }
        mWindLevel = Mathf.MoveTowards(mWindLevel, target, Time.unscaledDeltaTime * 5f);
        mWind.volume = mWindLevel * windLevel * SfxGain;
        mWind.pitch = pitch;
    }

    // ---- Playing ----------------------------------------------------------------

    public void Play(AudioClip clip, float volume = 1f, float pitch = 1f)
    {
        if (clip == null || SfxGain <= 0.0001f) return;
        AudioSource voice = mVoices[mNextVoice];
        mNextVoice = (mNextVoice + 1) % mVoices.Length;
        voice.pitch = pitch;
        voice.volume = Mathf.Clamp01(volume) * SfxGain;
        voice.clip = clip;
        voice.Play();
    }

    public void PlayClick() { Play(uiClick, 0.8f, Random.Range(0.97f, 1.03f)); }
    public void PlayBack() { Play(uiBack, 0.8f); }
    public void PlayPrompt() { Play(scoreTick, 0.6f, 1.2f); }
    public void PlayScoreTick(float progress) { Play(scoreTick, 0.45f, Mathf.Lerp(0.9f, 1.5f, progress)); }
    // One, two, three steps up a major scale, then the fifth for a new best.
    static readonly float[] sStarPitch = { 1f, 1.1225f, 1.2599f, 1.4983f };
    public void PlayStar(int index) { Play(star, 0.95f, sStarPitch[Mathf.Clamp(index, 0, sStarPitch.Length - 1)]); }

    // ---- Game events --------------------------------------------------------------

    void OnImpact(ImpactInfo info)
    {
        if (Time.unscaledTime - mWindowStart > 0.1f)
        {
            mWindowStart = Time.unscaledTime;
            mWindowCount = 0;
        }
        if (mWindowCount >= impactsPerWindow) return;
        mWindowCount++;

        float volume = Mathf.Lerp(0.18f, 1f, info.strength);
        float pitch = Mathf.Lerp(1.25f, 0.82f, info.strength) * Random.Range(0.92f, 1.08f);
        AudioClip clip;
        if (info.material != null && info.material.impactSounds != null && info.material.impactSounds.Length > 0)
            clip = info.material.impactSounds[Random.Range(0, info.material.impactSounds.Length)];
        else if (info.surface == SurfaceKind.Ground) clip = impactGround;
        else if (info.surface == SurfaceKind.Soft) clip = impactSoft;
        else clip = impactWood != null && impactWood.Length > 0 ? impactWood[Random.Range(0, impactWood.Length)] : null;
        Play(clip, volume, pitch);
        if (info.fromProjectile && info.strength > 0.45f) Play(impactHeavy, info.strength, Random.Range(0.95f, 1.05f));
    }

    void OnEnemyDefeated(Enemy enemy, int points, int chain)
    {
        AudioClip clip = enemy.Definition.knockoutSound != null ? enemy.Definition.knockoutSound : knockoutFallback;
        Play(clip, 1f, 1f + 0.08f * Mathf.Min(chain - 1, 6));
    }

    void OnBlockBroken(Block block, Vector3 at, bool byProjectile)
    {
        if (Time.unscaledTime - mBreakWindowStart > 0.1f)
        {
            mBreakWindowStart = Time.unscaledTime;
            mBreakWindowCount = 0;
        }
        if (mBreakWindowCount >= 3) return;
        mBreakWindowCount++;
        // Bigger blocks break lower.
        float pitch = Mathf.Lerp(1.25f, 0.85f, Mathf.InverseLerp(0.5f, 6f, block.Definition.Volume)) * Random.Range(0.94f, 1.06f);
        Play(block.Definition.material.breakSound, byProjectile ? 1f : 0.7f, pitch);
    }

    void OnAbilityUsed(Projectile projectile)
    {
        Play(projectile.Definition.abilitySound, 0.95f);
    }

    void OnFired(Projectile projectile, Vector3 velocity)
    {
        Play(launch, Mathf.Lerp(0.7f, 1f, launcher.Power), Mathf.Lerp(1.1f, 0.92f, launcher.Power));
        Play(projectile.Definition.launchSound, 0.8f, Random.Range(0.96f, 1.05f));
    }

    void OnLoading(Projectile projectile)
    {
        Play(reload, 0.7f);
        mLastPowerStep = 0;
    }

    void OnAimChanged(float yaw, float power)
    {
        // A ratchet click every few percent of wind-up, rising in pitch.
        int step = Mathf.FloorToInt(power * 14f);
        if (step != mLastPowerStep && launcher.Aiming)
            Play(aimTick, 0.4f, 0.8f + power * 0.7f);
        mLastPowerStep = step;
    }

    void OnPhaseChanged(GamePhase phase)
    {
        if (phase == GamePhase.Won)
        {
            Play(win, 1f);
            mMusicDuckTarget = 0.35f;
        }
        else if (phase == GamePhase.Lost)
        {
            Play(lose, 1f);
            mMusicDuckTarget = 0.35f;
        }
    }

    void OnPausedChanged(bool paused)
    {
        if (flow.Phase != GamePhase.Won && flow.Phase != GamePhase.Lost)
            mMusicDuckTarget = paused ? 0.45f : 1f;
    }
}
