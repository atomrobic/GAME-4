using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>The game shell for Truck Rush: Title, HUD (speedometer, countdown timer, route progress, pause),
/// touch driving controls (steering wheel, BOOST pedal, HORN), Paused, Settings and Ended screens on one
/// Canvas, with canvas-group fades, a red crash flash and best-distance persistence.</summary>
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Screens (CanvasGroups, wired by the builder)")]
    public CanvasGroup titleGroup;
    public CanvasGroup hudGroup;
    public CanvasGroup pauseGroup;
    public CanvasGroup settingsGroup;
    public CanvasGroup endedGroup;

    [Header("Title")]
    public Button playButton;
    public Button titleSettingsButton;
    public TextMeshProUGUI titleBestText;
    public TextMeshProUGUI titleStopText;

    [Header("HUD")]
    public TextMeshProUGUI speedText;
    public RectTransform speedNeedle;
    public TextMeshProUGUI timerText;
    public Image timerFill;
    public TextMeshProUGUI routeText;
    public Image routeFill;
    public TextMeshProUGUI stopChipText;
    public Button pauseButton;
    public Button hudSettingsButton;
    public Button hudRestartButton;
    public Button hudMuteButton;
    public TextMeshProUGUI muteText;
    public Image penaltyFlash;
    public TextMeshProUGUI penaltyText;

    [Header("Touch driving controls")]
    public CanvasGroup touchControlsGroup;
    public TouchSteer touchSteer;
    public HoldButton boostButton;
    public Button hornButton;
    public Image boostBackground;

    [Header("Desktop hint")]
    public CanvasGroup desktopHintGroup;

    [Header("Paused")]
    public Button resumeButton;
    public Button pauseRestartButton;
    public Button pauseSettingsButton;
    public Button quitToTitleButton;

    [Header("Settings")]
    public Slider masterSlider;
    public Slider engineSlider;
    public Slider sfxSlider;
    public Button settingsBackButton;
    public TextMeshProUGUI masterValueText;
    public TextMeshProUGUI engineValueText;
    public TextMeshProUGUI sfxValueText;

    [Header("Ended")]
    public TextMeshProUGUI resultTitle;
    public TextMeshProUGUI resultSubtitle;
    public TextMeshProUGUI resultDistance;
    public TextMeshProUGUI resultExtra;
    public TextMeshProUGUI resultBest;
    public Button againButton;
    public TextMeshProUGUI againLabel;
    public Button endedTitleButton;

    [Header("Fade")]
    public Image fadeOverlay;

    [Header("Runtime flags")]
    public bool forceShowTouchControls = false;

    public const string BestPrefKey = "truckrush_best";

    TruckGame game;
    TruckController truck;
    bool settingsOpen;
    float titleAlpha, hudAlpha, pauseAlpha, settingsAlpha, endedAlpha;
    float penaltyFlashValue;
    float penaltyTextTimer;
    float tweenTimer;
    float tweenValue;

    public bool SettingsOpen => settingsOpen;
    public bool TouchControlsVisible => touchControlsGroup != null && touchControlsGroup.alpha > 0.5f;
    public int LastEndedBest { get; private set; }
    public bool LastRunWasNewBest { get; private set; }
    public bool Muted { get; private set; }
    const string MutePrefKey = "truckrush_muted";

    void Awake()
    {
        Instance = this;
        Muted = PlayerPrefs.GetInt(MutePrefKey, 0) == 1;
        AudioListener.volume = Muted ? 0f : 1f;
        RefreshMuteLabel();
        SetAlpha(titleGroup, 0f);
        SetAlpha(hudGroup, 0f);
        SetAlpha(pauseGroup, 0f);
        SetAlpha(settingsGroup, 0f);
        SetAlpha(endedGroup, 0f);
        if (touchControlsGroup != null) { touchControlsGroup.alpha = 0f; touchControlsGroup.blocksRaycasts = false; touchControlsGroup.interactable = false; }
        if (desktopHintGroup != null) { desktopHintGroup.alpha = 0f; desktopHintGroup.blocksRaycasts = false; }
        if (penaltyFlash != null) { penaltyFlash.color = new Color(1f, 0.2f, 0.3f, 0f); penaltyFlash.raycastTarget = false; }
        if (penaltyText != null) penaltyText.gameObject.SetActive(false);

        Hook(playButton, OnPlay);
        Hook(titleSettingsButton, OpenSettings);
        Hook(pauseButton, OnPausePressed);
        Hook(hudSettingsButton, OpenSettings);
        Hook(hudRestartButton, OnHudRestart);
        Hook(hudMuteButton, OnToggleMute);
        Hook(hornButton, OnHorn);
        Hook(resumeButton, OnResume);
        Hook(pauseRestartButton, OnAgain);
        Hook(pauseSettingsButton, OpenSettings);
        Hook(quitToTitleButton, OnQuitToTitle);
        Hook(settingsBackButton, CloseSettings);
        Hook(againButton, OnAgain);
        Hook(endedTitleButton, OnQuitToTitle);

        if (boostButton != null) boostButton.onHold = OnBoostHold;

        if (masterSlider != null) { masterSlider.minValue = 0f; masterSlider.maxValue = 1f; masterSlider.onValueChanged.AddListener(OnMasterChanged); }
        if (engineSlider != null) { engineSlider.minValue = 0f; engineSlider.maxValue = 1f; engineSlider.onValueChanged.AddListener(OnEngineChanged); }
        if (sfxSlider != null) { sfxSlider.minValue = 0f; sfxSlider.maxValue = 1f; sfxSlider.onValueChanged.AddListener(OnSfxChanged); }
    }

    void Hook(Button b, UnityEngine.Events.UnityAction a)
    {
        if (b == null) return;
        b.onClick.AddListener(() => { if (AudioManager.Instance != null) AudioManager.Instance.PlayClick(); });
        b.onClick.AddListener(a);
    }

    void Start()
    {
        game = TruckGame.Instance;
        truck = FindFirstObjectByType<TruckController>();
        if (game != null)
        {
            game.StateChanged += OnStateChanged;
            game.LevelChanged += OnLevelChanged;
        }
        var input = GameInput.Instance;
        if (input != null)
        {
            input.SubmitPressed += OnSubmit;
            input.PausePressed += OnPausePressed;
            input.RestartPressed += OnRestartKey;
            input.HornPressed += OnHornEvent;
        }
        if (AudioManager.Instance != null)
        {
            if (masterSlider != null) masterSlider.SetValueWithoutNotify(AudioManager.MasterGain);
            if (engineSlider != null) engineSlider.SetValueWithoutNotify(AudioManager.EngineGain);
            if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(AudioManager.SfxGain);
            RefreshValueLabels();
        }
        RefreshTitleTexts();
        OnStateChanged(game != null ? game.State : RunState.Ready);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (game != null)
        {
            game.StateChanged -= OnStateChanged;
            game.LevelChanged -= OnLevelChanged;
        }
        var input = GameInput.Instance;
        if (input != null)
        {
            input.SubmitPressed -= OnSubmit;
            input.PausePressed -= OnPausePressed;
            input.RestartPressed -= OnRestartKey;
            input.HornPressed -= OnHornEvent;
        }
    }

    // ---- Text helpers ----
    public static int BestDistance => PlayerPrefs.GetInt(BestPrefKey, 0);

    static string Meters(float m) => Mathf.RoundToInt(m).ToString("N0") + " m";

    public void RefreshTitleTexts()
    {
        if (titleBestText != null) titleBestText.text = "BEST  " + Meters(BestDistance);
        if (titleStopText != null && game != null)
            titleStopText.text = "STOP " + game.Level + "  |  " + (game.DistanceTarget / 1000f).ToString("0.0") + " km";
    }

    public void RefreshEndedStats()
    {
        if (game == null) return;
        if (resultDistance != null) resultDistance.text = Meters(game.Distance) + "  /  " + Meters(game.DistanceTarget);
        if (resultBest != null) resultBest.text = LastRunWasNewBest ? "NEW BEST!  " + Meters(LastEndedBest) : "BEST  " + Meters(LastEndedBest);
        if (resultExtra != null)
        {
            string cans = game.FuelCollected + (game.FuelCollected == 1 ? " fuel can" : " fuel cans");
            resultExtra.text = game.State == RunState.Won
                ? cans + "  |  " + Mathf.CeilToInt(game.TimeRemaining) + "s left on the clock"
                : cans + "  |  " + Meters(Mathf.Max(0f, game.DistanceTarget - game.Distance)) + " short of stop " + game.Level;
        }
    }

    /// <summary>Used by the ended screen to describe how the run went (kept simple + truthful).</summary>
    public void RefreshEndedExtra(string text)
    {
        if (resultExtra != null) resultExtra.text = text;
    }

    // ---- State machine -> screens ----
    void OnStateChanged(RunState s)
    {
        if (s != RunState.Paused && settingsOpen) settingsOpen = false;

        switch (s)
        {
            case RunState.Ready:
                RefreshTitleTexts();
                break;
            case RunState.Running:
                if (game != null && game.RunTime < 0.1f)
                {
                    if (GameInput.Instance != null) GameInput.Instance.ClearAll();
                    if (penaltyText != null) penaltyText.gameObject.SetActive(false);
                    penaltyFlashValue = 0f;
                    tweenValue = 0f; tweenTimer = 0f;
                    if (AudioManager.Instance != null) AudioManager.Instance.PlayStart();
                    if (JuiceManager.Instance != null && truck != null) JuiceManager.Instance.PlayStartPuff(truck.transform.position + new Vector3(-0.95f, 1.6f, -2.6f));
                }
                break;
            case RunState.Won:
            case RunState.Lost:
                RecordBest(s);
                break;
        }
        if (!(s == RunState.Running || s == RunState.Paused)) { /* nothing */ }
        if (s == RunState.Won || s == RunState.Lost) RefreshEndedStats();
    }

    void OnLevelChanged(int level)
    {
        RefreshTitleTexts();
    }

    void RecordBest(RunState s)
    {
        if (game == null) return;
        int before = BestDistance;
        float dist = s == RunState.Won ? Mathf.Max(game.Distance, game.DistanceTarget) : game.Distance;
        int distInt = Mathf.RoundToInt(dist);
        LastRunWasNewBest = distInt > before;
        if (LastRunWasNewBest) PlayerPrefs.SetInt(BestPrefKey, distInt);
        LastEndedBest = Mathf.Max(before, distInt);
        PlayerPrefs.Save();

        if (resultTitle != null)
        {
            if (s == RunState.Won) { resultTitle.text = "LOAD DELIVERED!"; resultTitle.color = new Color(1f, 0.86f, 0.32f, 1f); }
            else { resultTitle.text = "TIME'S UP"; resultTitle.color = new Color(1f, 0.36f, 0.48f, 1f); }
        }
        if (resultSubtitle != null)
            resultSubtitle.text = s == RunState.Won ? "Stop " + game.Level + " reached with the load intact." : "The highway won this round - fuel up and go again.";
        if (againLabel != null)
            againLabel.text = s == RunState.Won ? "NEXT STOP" : "TRY AGAIN";
        RefreshTitleTexts();
    }

    // ---- Button actions ----
    void OnPlay()
    {
        if (game != null) game.StartRun();
    }

    void OnHorn()
    {
        if (GameInput.Instance != null) GameInput.Instance.TriggerHorn();
    }

    void OnHornEvent()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayHorn();
        if (CameraRig.Instance != null) CameraRig.Instance.AddShake(0.06f);
    }

    void OnBoostHold(bool on)
    {
        if (GameInput.Instance != null) GameInput.Instance.SetBoostHeld(on);
    }

    void OnPausePressed()
    {
        if (settingsOpen) { CloseSettings(); return; }
        if (game == null) return;
        if (game.State == RunState.Running || game.State == RunState.Paused)
        {
            if (GameInput.Instance != null) GameInput.Instance.ClearAll();
            game.TogglePause();
        }
    }

    void OnResume()
    {
        if (game != null && game.State == RunState.Paused) game.Resume();
    }

    void OnAgain()
    {
        if (game == null) return;
        if (game.State == RunState.Won) game.NextLevel();
        else if (game.State == RunState.Lost || game.State == RunState.Paused) game.Restart();
    }

    void OnHudRestart()
    {
        if (game == null || game.State != RunState.Running) return;
        if (GameInput.Instance != null) GameInput.Instance.ClearAll();
        game.Restart();
    }

    void OnToggleMute()
    {
        Muted = !Muted;
        AudioListener.volume = Muted ? 0f : 1f;
        PlayerPrefs.SetInt(MutePrefKey, Muted ? 1 : 0);
        RefreshMuteLabel();
    }

    void RefreshMuteLabel()
    {
        if (muteText == null) return;
        muteText.text = Muted ? "SOUND OFF" : "SOUND ON";
        muteText.color = Muted ? new Color(1f, 0.36f, 0.48f, 1f) : new Color(0.13f, 0.88f, 0.69f, 1f);
    }

    void OnQuitToTitle()
    {
        if (game == null) return;
        settingsOpen = false;
        if (GameInput.Instance != null) GameInput.Instance.ClearAll();
        game.ReturnToTitle();
    }

    void OnSubmit()
    {
        if (game == null) return;
        if (settingsOpen) { CloseSettings(); return; }
        if (game.State == RunState.Ready) game.StartRun();
        else if (game.State == RunState.Won) game.NextLevel();
        else if (game.State == RunState.Lost) game.Restart();
        else if (game.State == RunState.Paused) game.Resume();
    }

    void OnRestartKey()
    {
        if (game == null || settingsOpen) return;
        if (game.State == RunState.Running) { OnHudRestart(); return; }
        if (game.State == RunState.Won || game.State == RunState.Lost || game.State == RunState.Paused) OnAgain();
    }

    void OpenSettings()
    {
        if (game == null) return;
        if (game.State == RunState.Running) { if (GameInput.Instance != null) GameInput.Instance.ClearAll(); game.Pause(); }
        settingsOpen = true;
    }

    void CloseSettings() { settingsOpen = false; }

    void OnMasterChanged(float v) { if (AudioManager.Instance != null) AudioManager.Instance.SetMasterGain(v); RefreshValueLabels(); }
    void OnEngineChanged(float v) { if (AudioManager.Instance != null) AudioManager.Instance.SetEngineGain(v); RefreshValueLabels(); }
    void OnSfxChanged(float v) { if (AudioManager.Instance != null) { AudioManager.Instance.SetSfxGain(v); AudioManager.Instance.TestClick(); } RefreshValueLabels(); }

    void RefreshValueLabels()
    {
        if (AudioManager.Instance == null) return;
        if (masterValueText != null) masterValueText.text = Mathf.RoundToInt(AudioManager.MasterGain * 100f) + "%";
        if (engineValueText != null) engineValueText.text = Mathf.RoundToInt(AudioManager.EngineGain * 100f) + "%";
        if (sfxValueText != null) sfxValueText.text = Mathf.RoundToInt(AudioManager.SfxGain * 100f) + "%";
    }

    // ---- Feedback ----
    public void FlashPenalty(float seconds)
    {
        penaltyFlashValue = 1f;
        if (penaltyText != null)
        {
            penaltyText.text = "-" + Mathf.RoundToInt(seconds) + "s";
            penaltyText.gameObject.SetActive(true);
            penaltyTextTimer = 0.9f;
        }
        if (boostButton != null) OnBoostHold(false); // drop the pedal on impact
    }

    // ---- Per-frame presentation ----
    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (dt <= 0f) dt = 0.016f;
        if (game == null) game = TruckGame.Instance;
        if (truck == null) truck = FindFirstObjectByType<TruckController>();
        RunState state = game != null ? game.State : RunState.Ready;

        bool showTitle = state == RunState.Ready && !settingsOpen;
        bool showHud = state == RunState.Running || state == RunState.Paused || state == RunState.Won;
        bool showPause = state == RunState.Paused && !settingsOpen;
        bool showSettings = settingsOpen;
        bool showEnded = (state == RunState.Won || state == RunState.Lost) && !settingsOpen;

        float fadeRate = 10f;
        titleAlpha = Mathf.MoveTowards(titleAlpha, showTitle ? 1f : 0f, dt * fadeRate);
        hudAlpha = Mathf.MoveTowards(hudAlpha, showHud ? (state == RunState.Paused ? 0.22f : (state == RunState.Won ? 0f : 1f)) : 0f, dt * fadeRate);
        pauseAlpha = Mathf.MoveTowards(pauseAlpha, showPause ? 1f : 0f, dt * fadeRate);
        settingsAlpha = Mathf.MoveTowards(settingsAlpha, showSettings ? 1f : 0f, dt * fadeRate);
        endedAlpha = Mathf.MoveTowards(endedAlpha, showEnded ? 1f : 0f, dt * 5f);

        SetAlpha(titleGroup, titleAlpha);
        SetAlpha(hudGroup, hudAlpha);
        SetAlpha(pauseGroup, pauseAlpha);
        SetAlpha(settingsGroup, settingsAlpha);
        SetAlpha(endedGroup, endedAlpha);

        // Soft dim behind the settings sheet / ended screen.
        if (fadeOverlay != null)
        {
            float target = showSettings ? 0.55f : (showEnded ? 0.35f : 0f);
            var c = fadeOverlay.color;
            c.a = Mathf.MoveTowards(c.a, target, dt * 4f);
            fadeOverlay.color = c;
            fadeOverlay.raycastTarget = showSettings;
        }

        bool touchDevice = Application.isMobilePlatform || Touchscreen.current != null || forceShowTouchControls;
        bool driving = state == RunState.Running;

        if (touchControlsGroup != null)
        {
            float target = (touchDevice && driving && !settingsOpen) ? 1f : 0f;
            touchControlsGroup.alpha = Mathf.MoveTowards(touchControlsGroup.alpha, target, dt * 7f);
            bool on = touchControlsGroup.alpha > 0.5f;
            touchControlsGroup.interactable = on && touchDevice;
            touchControlsGroup.blocksRaycasts = on && touchDevice;
        }
        if (desktopHintGroup != null)
        {
            float target = (!touchDevice && driving && !settingsOpen) ? 1f : 0f;
            desktopHintGroup.alpha = Mathf.MoveTowards(desktopHintGroup.alpha, target, dt * 6f);
        }

        if (showHud && game != null && truck != null)
        {
            // Speedometer.
            float kmh = truck.SpeedKmh;
            if (speedText != null) speedText.text = Mathf.RoundToInt(kmh).ToString();
            if (speedNeedle != null)
            {
                float sn = Mathf.Clamp01(kmh / 150f);
                speedNeedle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(128f, -128f, sn));
            }

            // Countdown timer.
            float t = Mathf.Max(0f, game.TimeRemaining);
            if (timerText != null)
            {
                int secs = Mathf.CeilToInt(t);
                timerText.text = "TIME " + string.Format("{0:00}:{1:00}", secs / 60, secs % 60);
                bool low = t <= 10f && state == RunState.Running;
                timerText.color = low
                    ? Color.Lerp(new Color(1f, 0.36f, 0.48f, 1f), new Color(1f, 0.86f, 0.32f, 1f), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 12f))
                    : new Color(1f, 0.86f, 0.32f, 1f);
                float pulse = low ? 1f + 0.07f * Mathf.Sin(Time.unscaledTime * 12f) : 1f;
                timerText.rectTransform.localScale = Vector3.one * pulse;
            }
            if (timerFill != null)
            {
                timerFill.fillAmount = Mathf.Clamp01(t / Mathf.Max(0.01f, game.maxTime));
                timerFill.color = t <= 10f ? new Color(1f, 0.36f, 0.48f, 1f) : (t <= 20f ? new Color(1f, 0.86f, 0.32f, 1f) : new Color(0.16f, 0.88f, 0.7f, 1f));
            }

            // Route progress towards the stop.
            float target = Mathf.Max(1f, game.DistanceTarget);
            float prog = Mathf.Clamp01(game.Distance / target);
            if (routeFill != null) routeFill.fillAmount = prog;
            if (routeText != null) routeText.text = Meters(game.Distance) + " / " + Meters(target);
            if (stopChipText != null) stopChipText.text = "STOP " + game.Level;

            // Countdown tween on the timer when time is added.
            if (tweenTimer > 0f) tweenTimer -= dt;

            // Boost pedal lights up while boosting.
            if (boostBackground != null && truck != null)
            {
                Color idle = new Color(0.92f, 0.42f, 0.10f, 0.92f);
                Color on = new Color(1f, 0.72f, 0.18f, 1f);
                boostBackground.color = truck.Boosting ? Color.Lerp(idle, on, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 22f)) : idle;
            }
        }

        if (penaltyFlash != null)
        {
            penaltyFlashValue = Mathf.MoveTowards(penaltyFlashValue, 0f, dt * 2.1f);
            var c = penaltyFlash.color;
            c.a = penaltyFlashValue * penaltyFlashValue * 0.4f;
            penaltyFlash.color = c;
        }
        if (penaltyText != null && penaltyText.gameObject.activeSelf)
        {
            penaltyTextTimer -= dt;
            if (penaltyTextTimer <= 0f) penaltyText.gameObject.SetActive(false);
            else
            {
                var c = penaltyText.color;
                c.a = Mathf.Clamp01(penaltyTextTimer / 0.35f);
                penaltyText.color = c;
                float pop = 1f + 0.3f * Mathf.Clamp01((penaltyTextTimer - 0.6f) / 0.3f);
                penaltyText.rectTransform.localScale = Vector3.one * pop;
            }
        }
    }

    static void SetAlpha(CanvasGroup g, float a)
    {
        if (g == null) return;
        bool on = a > 0.001f;
        if (g.gameObject.activeSelf != on) g.gameObject.SetActive(on);
        g.alpha = a;
        bool interactive = a > 0.02f;
        g.interactable = interactive;
        g.blocksRaycasts = interactive;
    }
}
