using System;
using UnityEngine;

public enum RunState { Ready, Running, Paused, Won, Lost }

/// <summary>Single owner of the run rules for Truck Rush: countdown timer, route progress, level and the
/// win/lose transitions. The truck reports distance; pickups add time; crashes take time away.</summary>
public class TruckGame : MonoBehaviour
{
    public static TruckGame Instance { get; private set; }

    [Header("Run rules (tunable live)")]
    public float startTime = 45f;
    public float maxTime = 60f;
    public float baseDistanceTarget = 1200f;   // metres for stop 1
    public float distanceStepPerLevel = 700f;  // each next stop is longer
    public float crashPenalty = 5f;
    public float fuelBonus = 5f;
    public float nearMissBonus = 1f;

    public RunState State { get; private set; } = RunState.Ready;
    public int Level { get; private set; } = 1;
    public float TimeRemaining { get; private set; }
    public float RunTime { get; private set; }
    public float Distance { get; private set; }
    public int FuelCollected { get; private set; }
    public float TimeScaleBeforePause { get; private set; } = 1f;

    public float DistanceTarget => baseDistanceTarget + (Level - 1) * distanceStepPerLevel;

    /// <summary>Fired on every transition (Ready / Running / Paused / Won / Lost).</summary>
    public event Action<RunState> StateChanged;
    public event Action<float, float> DistanceChanged;   // distance, target
    public event Action<Vector3, float> TimeAddedAt;     // world pos, seconds
    public event Action<Vector3, float> TimePenalized;   // world pos, seconds
    public event Action<int> LevelChanged;

    void Awake()
    {
        Instance = this;
        State = RunState.Ready;
        Level = 1;
        TimeRemaining = startTime;
        Distance = 0f;
        RunTime = 0f;
        Time.timeScale = 1f;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Update()
    {
        if (State != RunState.Running) return;
        float dt = Time.deltaTime;
        RunTime += dt;
        TimeRemaining = Mathf.Max(0f, TimeRemaining - dt);
        if (TimeRemaining <= 0f) Lose();
    }

    void ResetRun()
    {
        Time.timeScale = 1f;
        ScoreReset();
    }

    void ScoreReset()
    {
        RunTime = 0f;
        Distance = 0f;
        FuelCollected = 0;
        TimeRemaining = startTime;
        DistanceChanged?.Invoke(Distance, DistanceTarget);
    }

    /// <summary>Starts the run from the title screen.</summary>
    public void StartRun()
    {
        if (State != RunState.Ready) return;
        ResetRun();
        Set(RunState.Running);
    }

    /// <summary>Instant restart of the current stop from Won / Lost / Paused (or mid-run from the HUD reset button).</summary>
    public void Restart()
    {
        if (State == RunState.Ready) return;
        ResetRun();
        Set(RunState.Running);
    }

    /// <summary>Advances to the next stop (longer route, faster traffic) from the Won screen.</summary>
    public void NextLevel()
    {
        if (State != RunState.Won) return;
        Level++;
        LevelChanged?.Invoke(Level);
        ResetRun();
        Set(RunState.Running);
    }

    /// <summary>Back to the title screen (Ready).</summary>
    public void ReturnToTitle()
    {
        Time.timeScale = 1f;
        ResetRun();
        Set(RunState.Ready);
    }

    /// <summary>Called every frame by the truck while running. Wins at the target distance.</summary>
    public void ReportDistance(float distance)
    {
        if (State != RunState.Running) return;
        Distance = Mathf.Max(0f, distance);
        DistanceChanged?.Invoke(Distance, DistanceTarget);
        if (Distance >= DistanceTarget) Win();
    }

    /// <summary>Bonus seconds (fuel can or near miss) added to the clock. Only collected fuel cans count towards FuelCollected.</summary>
    public void AddTime(float seconds, Vector3 at, bool fuelCan = false)
    {
        if (State != RunState.Running) return;
        TimeRemaining = Mathf.Min(maxTime, TimeRemaining + seconds);
        if (fuelCan) FuelCollected++;
        TimeAddedAt?.Invoke(at, seconds);
    }

    /// <summary>A crash takes seconds off the clock; the clock hitting zero loses the run.</summary>
    public void PenalizeTime(float seconds, Vector3 at)
    {
        if (State != RunState.Running) return;
        TimeRemaining = Mathf.Max(0f, TimeRemaining - seconds);
        TimePenalized?.Invoke(at, seconds);
        if (TimeRemaining <= 0f) Lose();
    }

    public void Win()
    {
        if (State != RunState.Running) return;
        Set(RunState.Won);
    }

    public void Lose()
    {
        if (State != RunState.Running) return;
        TimeRemaining = 0f;
        Set(RunState.Lost);
    }

    public void TogglePause()
    {
        if (State == RunState.Running) Pause();
        else if (State == RunState.Paused) Resume();
    }

    public void Pause()
    {
        if (State != RunState.Running) return;
        TimeScaleBeforePause = Time.timeScale;
        Time.timeScale = 0f;
        Set(RunState.Paused);
    }

    public void Resume()
    {
        if (State != RunState.Paused) return;
        Time.timeScale = TimeScaleBeforePause <= 0f ? 1f : TimeScaleBeforePause;
        Set(RunState.Running);
    }

    void Set(RunState s)
    {
        State = s;
        StateChanged?.Invoke(s);
    }
}
