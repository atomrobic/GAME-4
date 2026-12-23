using System;
using UnityEngine;

/// <summary>All audio for Truck Rush, synthesized at runtime (no audio assets): looping diesel engine and
/// wind/road beds whose volume and pitch follow the truck's speed, plus horn, pickup, crash, near-miss,
/// win/lose and UI sounds. Every source routes through a static gain layer (Master x Engine / SFX).</summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    const int SampleRate = 22050;

    // ---- Static gain layer (headless floor): effective volume = base level * Master * group ----
    public static float MasterGain { get; private set; } = 1f;
    public static float EngineGain { get; private set; } = 0.8f;
    public static float SfxGain { get; private set; } = 0.9f;

    const string PrefMaster = "truckrush_vol_master";
    const string PrefEngine = "truckrush_vol_engine";
    const string PrefSfx = "truckrush_vol_sfx";

    public TruckController truck;
    public TruckGame game;

    AudioSource engineSource;   // looping diesel chug       (Engine group)
    AudioSource windSource;     // looping wind / road roar   (Engine group)
    AudioSource sfxSource;      // one-shot effects & stings  (SFX group)

    AudioClip engineClip, windClip, clickClip, pickupClip, crashClip, nearMissClip, hornClip, winClip, loseClip, startClip;
    float engineLevel = 0.35f;

    // Effective volumes after the gain layer (read by settings + verification).
    public float EffectiveEngineVolume => engineSource != null ? engineSource.volume : 0f;
    public float EffectiveWindVolume => windSource != null ? windSource.volume : 0f;
    public float EffectiveSfxVolume => sfxSource != null ? sfxSource.volume : 0f;
    public bool EnginePlaying => engineSource != null && engineSource.isPlaying;
    public bool WindPlaying => windSource != null && windSource.isPlaying;
    public bool SfxPlaying => sfxSource != null && sfxSource.isPlaying;
    public float PickupClipLength => pickupClip != null ? pickupClip.length : 0f;
    public float HornClipLength => hornClip != null ? hornClip.length : 0f;
    public float EnginePitch => engineSource != null ? engineSource.pitch : 0f;

    void Awake()
    {
        Instance = this;
        MasterGain = PlayerPrefs.GetFloat(PrefMaster, 1f);
        EngineGain = PlayerPrefs.GetFloat(PrefEngine, 0.8f);
        SfxGain = PlayerPrefs.GetFloat(PrefSfx, 0.9f);

        engineSource = MakeSource("EngineSource", true);
        windSource = MakeSource("WindSource", true);
        sfxSource = MakeSource("SfxSource", false);

        BuildClips();
        ApplyGains();

        engineSource.clip = engineClip;
        engineSource.pitch = 0.7f;
        engineSource.Play();
        windSource.clip = windClip;
        windSource.Play();
    }

    void Start()
    {
        if (truck == null) truck = FindFirstObjectByType<TruckController>();
        if (game == null) game = TruckGame.Instance;
        if (game != null) game.StateChanged += OnStateChanged;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (game != null) game.StateChanged -= OnStateChanged;
    }

    void OnStateChanged(RunState s)
    {
        if (s == RunState.Running && game != null && game.RunTime < 0.1f) PlayStart();
        else if (s == RunState.Won) { PlayClick(); PlayWin(); }
        else if (s == RunState.Lost) PlayLose();
        else if (s == RunState.Ready) PlayClick();
    }

    AudioSource MakeSource(string sourceName, bool loop)
    {
        var go = new GameObject(sourceName);
        go.transform.SetParent(transform, false);
        var s = go.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = loop;
        s.spatialBlend = 0f; // 2D arcade mix
        return s;
    }

    void ApplyGains()
    {
        if (sfxSource != null) sfxSource.volume = 1f * MasterGain * SfxGain;
        // Engine + wind levels are driven every frame from speed; ApplyGains writes them immediately too.
        UpdateEngineMix(0f, true);
    }

    // ---- Settings API (0..1) ----
    public void SetMasterGain(float v) { MasterGain = Mathf.Clamp01(v); PlayerPrefs.SetFloat(PrefMaster, MasterGain); ApplyGains(); }
    public void SetEngineGain(float v) { EngineGain = Mathf.Clamp01(v); PlayerPrefs.SetFloat(PrefEngine, EngineGain); ApplyGains(); }
    public void SetSfxGain(float v) { SfxGain = Mathf.Clamp01(v); PlayerPrefs.SetFloat(PrefSfx, SfxGain); ApplyGains(); }
    public void TestClick() { PlayClick(); }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        float speedN = 0f;
        if (truck != null) speedN = Mathf.Clamp01(truck.SpeedKmh / 120f);
        UpdateEngineMix(speedN, false);
    }

    void UpdateEngineMix(float speedN, bool immediate)
    {
        if (engineSource == null) return;
        bool running = game != null && game.State == RunState.Running;
        float target = (running ? 0.26f + 0.14f * speedN : 0.16f) * MasterGain * EngineGain;
        if (truck != null && truck.Boosting) target *= 1.15f;
        engineSource.volume = immediate ? target : Mathf.MoveTowards(engineSource.volume, target, Time.unscaledDeltaTime * 0.5f);
        engineSource.pitch = 0.72f + speedN * 0.55f + (truck != null && truck.Boosting ? 0.12f : 0f);
        if (windSource != null)
        {
            float windTarget = (running ? 0.03f + 0.16f * speedN * speedN : 0.015f) * MasterGain * EngineGain;
            windSource.volume = immediate ? windTarget : Mathf.MoveTowards(windSource.volume, windTarget, Time.unscaledDeltaTime * 0.4f);
            windSource.pitch = 0.85f + speedN * 0.3f;
        }
    }

    // ---- Playback ----
    public void PlayClick() { OneShot(clickClip, 0.7f, 1f); }
    public void PlayPickup() { OneShot(pickupClip, 0.95f, UnityEngine.Random.Range(0.94f, 1.06f)); }
    public void PlayCrash() { OneShot(crashClip, 1f, 1f); }
    public void PlayNearMiss() { OneShot(nearMissClip, 0.6f, UnityEngine.Random.Range(0.95f, 1.08f)); }
    public void PlayHorn() { OneShot(hornClip, 0.85f, UnityEngine.Random.Range(0.96f, 1.04f)); }
    public void PlayWin() { OneShot(winClip, 0.95f, 1f); }
    public void PlayLose() { OneShot(loseClip, 0.9f, 1f); }
    public void PlayStart() { OneShot(startClip, 0.8f, 1f); }

    void OneShot(AudioClip clip, float volume, float pitch)
    {
        if (sfxSource == null || clip == null) return;
        sfxSource.pitch = pitch;
        sfxSource.PlayOneShot(clip, volume);
    }

    // ---- Clip synthesis ----
    void BuildClips()
    {
        engineClip = BuildEngineLoop();
        windClip = BuildWindLoop();

        clickClip = Synth("UiClick", 0.035f, (t, dur) =>
        {
            float k = t / dur;
            return (Noise(t * 3.1f) * 0.4f + Mathf.Sin(2f * Mathf.PI * 1500f * t) * 0.35f) * Mathf.Exp(-k * 11f);
        });

        pickupClip = Synth("FuelPickup", 0.24f, (t, dur) =>
        {
            float k = t / dur;
            float f1 = Mathf.Lerp(880f, 1320f, Mathf.Clamp01(k * 1.6f));
            float p1 = 2f * Mathf.PI * (880f * t + (1320f - 880f) * t * t / (2f * dur * 0.7f));
            float v = Mathf.Sin(p1) * Mathf.Exp(-k * 5f) * 0.7f;
            float lt = t - 0.09f;
            if (lt > 0f && lt < 0.15f) v += Mathf.Sin(2f * Mathf.PI * 1760f * lt) * Mathf.Exp(-lt * 22f) * 0.45f;
            return v * (f1 > 0 ? 1f : 1f);
        });

        crashClip = Synth("Crash", 0.42f, (t, dur) =>
        {
            float k = t / dur;
            float freq = Mathf.Lerp(150f, 48f, Mathf.Clamp01(k * 1.5f));
            float thump = Mathf.Sin(2f * Mathf.PI * freq * t) * Mathf.Exp(-k * 4.5f) * 0.9f;
            float crunch = Noise(t * 5.3f) * Mathf.Exp(-k * 9f) * 0.55f;
            float metal = Mathf.Sin(2f * Mathf.PI * 610f * t) * Mathf.Exp(-k * 16f) * 0.25f;
            return (thump + crunch + metal) * 0.8f;
        });

        nearMissClip = Synth("NearMiss", 0.3f, (t, dur) =>
        {
            float k = t / dur;
            float env = Mathf.Sin(k * Mathf.PI);
            float whoosh = Noise(t * 7.7f) * env * 0.55f;
            float lt = t - 0.05f;
            float ding = lt > 0f ? Mathf.Sin(2f * Mathf.PI * 1568f * lt) * Mathf.Exp(-lt * 24f) * 0.3f : 0f;
            return whoosh + ding;
        });

        hornClip = Synth("TruckHorn", 0.6f, (t, dur) =>
        {
            float env = Mathf.Clamp01(t / 0.015f) * Mathf.Clamp01((dur - t) / 0.09f);
            float a = SoftSquare(418f * t) * 0.5f + SoftSquare(421.5f * t) * 0.35f;
            float b = SoftSquare(331f * t) * 0.45f;
            float c = Mathf.Sin(2f * Mathf.PI * 836f * t) * 0.12f;
            return (a + b + c) * env * 0.55f;
        });

        winClip = Synth("WinSting", 1.05f, (t, dur) =>
        {
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            float v = 0f;
            for (int i = 0; i < notes.Length; i++)
            {
                float start = i * 0.14f;
                float len = i == notes.Length - 1 ? 0.55f : 0.22f;
                float lt = t - start;
                if (lt < 0f || lt > len) continue;
                float env = Mathf.Min(1f, lt / 0.006f) * Mathf.Exp(-lt * (i == notes.Length - 1 ? 4f : 11f)) * Mathf.Clamp01((len - lt) / 0.02f);
                v += (Mathf.Sin(2f * Mathf.PI * notes[i] * lt) * 0.6f + SoftSquare(notes[i] * lt) * 0.18f) * env * 0.42f;
            }
            return v;
        });

        loseClip = Synth("LoseSting", 0.85f, (t, dur) =>
        {
            float[] notes = { 392f, 329.63f, 261.63f, 196f };
            float v = 0f;
            for (int i = 0; i < notes.Length; i++)
            {
                float start = i * 0.16f;
                float len = i == notes.Length - 1 ? 0.4f : 0.2f;
                float lt = t - start;
                if (lt < 0f || lt > len) continue;
                float env = Mathf.Min(1f, lt / 0.006f) * Mathf.Exp(-lt * (i == notes.Length - 1 ? 5.5f : 11f)) * Mathf.Clamp01((len - lt) / 0.02f);
                v += (Mathf.Sin(2f * Mathf.PI * notes[i] * lt) * 0.6f + Mathf.Sin(2f * Mathf.PI * notes[i] * 0.5f * lt) * 0.2f) * env * 0.4f;
            }
            return v;
        });

        startClip = Synth("TruckStart", 0.55f, (t, dur) =>
        {
            float k = t / dur;
            float freq = Mathf.Lerp(70f, 190f, k * k);
            float phase = 2f * Mathf.PI * (70f * t + (190f - 70f) * t * t * t / (3f * dur * dur));
            float saw = Mathf.Sin(phase) * 0.6f + Mathf.Sin(phase * 2f) * 0.25f + Mathf.Sin(phase * 3f) * 0.12f;
            float env = Mathf.Sin(Mathf.Clamp01(k) * Mathf.PI) * (1f - k * 0.3f);
            return saw * env * 0.7f;
        });
    }

    static float SoftSquare(float cycles)
    {
        float s = Mathf.Sin(2f * Mathf.PI * cycles);
        return Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 0.6f);
    }

    static float Noise(float t)
    {
        return Mathf.PerlinNoise(t * 12.9898f, t * 78.233f) * 2f - 1f;
    }

    AudioClip BuildEngineLoop()
    {
        // 2.0 s seamless diesel chug: 55 Hz fundamental with harmonics, 8 Hz lope, a little combustion noise.
        const float dur = 2f;
        int n = Mathf.RoundToInt(SampleRate * dur);
        var data = new float[n];
        var rng = new System.Random(4242);
        float brown = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float lope = 0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * 8f * t);
            float tone = Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.5f
                       + Mathf.Sin(2f * Mathf.PI * 110f * t) * 0.26f
                       + Mathf.Sin(2f * Mathf.PI * 165f * t) * 0.14f
                       + SoftSquare(27.5f * t) * 0.12f;
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            brown = Mathf.Clamp(brown * 0.98f + white * 0.02f, -1f, 1f);
            float chug = brown * 1.6f * lope * 0.25f;
            data[i] = Mathf.Clamp((tone * lope + chug) * 0.5f * LoopEdge(i, n, SampleRate / 25), -1f, 1f);
        }
        var clip = AudioClip.Create("EngineLoop", n, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    AudioClip BuildWindLoop()
    {
        // 3.0 s filtered noise bed for wind + road roar; slow swell.
        const float dur = 3f;
        int n = Mathf.RoundToInt(SampleRate * dur);
        var data = new float[n];
        var rng = new System.Random(9001);
        float lp = 0f, lp2 = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float white = (float)(rng.NextDouble() * 2.0 - 1.0);
            lp = lp * 0.94f + white * 0.06f;
            lp2 = lp2 * 0.985f + lp * 0.015f;
            float swell = 0.7f + 0.3f * Mathf.Sin(2f * Mathf.PI * t / dur * 2f);
            data[i] = Mathf.Clamp((lp * 0.9f + lp2 * 2.2f) * swell * 0.5f * LoopEdge(i, n, SampleRate / 20), -1f, 1f);
        }
        var clip = AudioClip.Create("WindLoop", n, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static float LoopEdge(int i, int n, int edge)
    {
        edge = Mathf.Clamp(edge, 1, n / 6);
        float v = 1f;
        if (i < edge) v = i / (float)edge;
        else if (i > n - edge) v = (n - i) / (float)edge;
        return v;
    }

    AudioClip Synth(string clipName, float duration, Func<float, float, float> fn)
    {
        int n = Mathf.RoundToInt(SampleRate * duration);
        var data = new float[n];
        int fade = Mathf.Max(1, Mathf.RoundToInt(SampleRate * 0.005f)); // 5 ms fade on every clip edge
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SampleRate;
            float v = fn(t, duration);
            float w = 1f;
            if (i < fade) w = i / (float)fade;
            else if (i > n - fade) w = (n - i) / (float)fade;
            data[i] = Mathf.Clamp(v * w, -1f, 1f);
        }
        var clip = AudioClip.Create(clipName, n, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
