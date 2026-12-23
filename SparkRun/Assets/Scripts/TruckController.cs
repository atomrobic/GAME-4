using UnityEngine;

/// <summary>The hero lorry. Drives forward along +Z forever, steers sideways across the highway lanes,
/// boosts, and owns the crash response (speed cut, sideways knock, brief blinking grace).
/// Run distance is measured relative to where the run started, so the world can keep scrolling across restarts.</summary>
public class TruckController : MonoBehaviour
{
    public TruckGame game;
    public GameInput input;

    [Header("Speed (metres per second)")]
    public float baseSpeed = 21f;
    public float speedPerLevel = 1.5f;
    public float maxBaseSpeed = 33f;
    public float boostMultiplier = 1.38f;
    public float acceleration = 9f;
    public float deceleration = 11f;
    public float crashSpeedFactor = 0.45f;

    [Header("Steering")]
    public float laneHalfWidth = 6.0f;   // how far from the road centre the truck may move
    public float steerSpeed = 9.8f;      // sideways speed at full lock
    public float steerAccel = 46f;
    public float steerSmooth = 10f;      // stick smoothing
    public float frontWheelYawDeg = 26f;
    public float wheelRadius = 0.58f;

    [Header("Rig (wired by the builder)")]
    public Transform visual;             // body root that tilts and bobs
    public Transform[] rearWheels;
    public Transform[] frontWheels;

    [Header("Runtime")]
    public float forwardSpeed;
    public float steer;                  // smoothed -1..1
    public float lateralVel;
    public float runStartZ;
    public float startX = -1.8f;            // inner lane centre the truck resets to at the start of every run
    public float crashCooldown;
    public float crashFlash;             // 1 right after a hit, decays (read by HUD / camera)
    public bool inputEnabled = true;

    Quaternion visualBaseRot;
    Vector3 visualBasePos;
    Quaternion[] rearBaseRot, frontBaseRot;
    float wheelSpin;
    float bobT;
    float tiltRoll, tiltPitch;
    float currentTargetSpeed;
    bool wasBoosting;
    public bool Boosting { get; private set; }

    /// <summary>Distance travelled since this run started (metres).</summary>
    public float RunDistance => Mathf.Max(0f, transform.position.z - runStartZ);
    /// <summary>Speed shown on the speedometer.</summary>
    public float SpeedKmh => forwardSpeed * 3.6f;
    /// <summary>0..1 speed relative to the level's cruise speed (used for FOV, engine pitch, HUD).</summary>
    public float SpeedNorm
    {
        get
        {
            float cruise = Mathf.Max(1f, CruiseSpeed) ;
            return Mathf.Clamp01(forwardSpeed / (cruise * boostMultiplier));
        }
    }
    public float CruiseSpeed => Mathf.Min(maxBaseSpeed, baseSpeed + (Mathf.Max(1, game != null ? game.Level : 1) - 1) * speedPerLevel);
    public bool CanBeHit => crashCooldown <= 0f;

    void Awake()
    {
        if (game == null) game = TruckGame.Instance;
        if (input == null) input = GameInput.Instance;
        if (visual != null)
        {
            visualBasePos = visual.localPosition;
            visualBaseRot = visual.localRotation;
        }
        rearBaseRot = Capture(rearWheels);
        frontBaseRot = Capture(frontWheels);
        runStartZ = transform.position.z;
    }

    static Quaternion[] Capture(Transform[] arr)
    {
        if (arr == null) return new Quaternion[0];
        var q = new Quaternion[arr.Length];
        for (int i = 0; i < arr.Length; i++) q[i] = arr[i] != null ? arr[i].localRotation : Quaternion.identity;
        return q;
    }

    void Start()
    {
        if (game == null) game = TruckGame.Instance;
        if (game != null) game.StateChanged += OnStateChanged;
    }

    void OnDestroy()
    {
        if (game != null) game.StateChanged -= OnStateChanged;
    }

    void OnStateChanged(RunState s)
    {
        if (s == RunState.Running && game != null && game.RunTime < 0.05f)
        {
            Vector3 sp = transform.position; sp.x = startX; transform.position = sp;
            runStartZ = transform.position.z;
            crashCooldown = 0f;
            crashFlash = 0f;
            lateralVel = 0f;
            steer = 0f;
            if (visual != null) visual.gameObject.SetActive(true);
        }
        else if (s == RunState.Ready)
        {
            Vector3 sp = transform.position; sp.x = startX; transform.position = sp;
            lateralVel = 0f;
            steer = 0f;
            crashCooldown = 0f;
            if (visual != null) visual.gameObject.SetActive(true);
        }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        RunState state = game != null ? game.State : RunState.Ready;
        bool running = state == RunState.Running;

        float steerIn = (running && inputEnabled && input != null) ? Mathf.Clamp(input.Steer, -1f, 1f) : 0f;
        steer = Mathf.Lerp(steer, steerIn, 1f - Mathf.Exp(-steerSmooth * dt));
        if (Mathf.Abs(steer) < 0.002f) steer = 0f;

        Boosting = running && input != null && input.BoostHeld && inputEnabled;
        if (running)
        {
            currentTargetSpeed = CruiseSpeed * (Boosting ? boostMultiplier : 1f);
            float rate = forwardSpeed < currentTargetSpeed ? acceleration * (Boosting ? 1.6f : 1f) : deceleration * 0.6f;
            forwardSpeed = Mathf.MoveTowards(forwardSpeed, currentTargetSpeed, rate * dt);
        }
        else
        {
            // Title screen: parked. Won / Lost / Paused: roll to a stop (paused dt is 0 so nothing moves).
            forwardSpeed = Mathf.MoveTowards(forwardSpeed, 0f, (state == RunState.Won ? 14f : deceleration * 1.4f) * dt);
        }

        // Sideways steering: accelerate toward the commanded lateral speed, respecting grip at low speed.
        float grip = Mathf.Clamp01(forwardSpeed / 9f);
        float targetLateral = steer * steerSpeed * grip;
        lateralVel = Mathf.MoveTowards(lateralVel, targetLateral, steerAccel * dt);

        Vector3 p = transform.position;
        p.z += forwardSpeed * dt;
        p.x += lateralVel * dt;
        if (Mathf.Abs(p.x) > laneHalfWidth)
        {
            p.x = Mathf.Sign(p.x) * laneHalfWidth;
            // soft edge: kill outward speed, keep a tiny inward nudge so the player never sticks
            lateralVel *= 0.15f;
        }
        p.y = 0f;
        transform.position = p;

        if (running && game != null) game.ReportDistance(RunDistance);

        if (crashCooldown > 0f) crashCooldown = Mathf.Max(0f, crashCooldown - dt);
        if (crashFlash > 0f) crashFlash = Mathf.Max(0f, crashFlash - dt * 2.2f);

        UpdateVisual(dt, state);
    }

    void UpdateVisual(float dt, RunState state)
    {
        float speedN = Mathf.Clamp01(forwardSpeed / Mathf.Max(1f, CruiseSpeed * boostMultiplier));
        bool running = state == RunState.Running;

        // Wheels roll with ground speed; the front pair also yaws with the steering.
        wheelSpin += forwardSpeed / Mathf.Max(0.1f, wheelRadius) * Mathf.Rad2Deg * dt;
        if (wheelSpin > 360f) wheelSpin -= 360f;
        if (rearWheels != null)
            for (int i = 0; i < rearWheels.Length; i++)
                // The wheel pivots' local X axis runs along the axle (tyres are cylinders rolled 90 deg about Z).
                if (rearWheels[i] != null) rearWheels[i].localRotation = rearBaseRot[i] * Quaternion.Euler(wheelSpin, 0f, 0f);
        if (frontWheels != null)
            for (int i = 0; i < frontWheels.Length; i++)
                if (frontWheels[i] != null)
                    frontWheels[i].localRotation = Quaternion.Euler(0f, steer * frontWheelYawDeg, 0f) * frontBaseRot[i] * Quaternion.Euler(wheelSpin, 0f, 0f);

        if (visual == null) return;

        // Body language: lean out of the turn, squat under acceleration, nod under braking, buzz at speed.
        bobT += dt * (3.5f + 9f * speedN);
        float targetRoll = steer * 5f - Mathf.Clamp(lateralVel / Mathf.Max(1f, steerSpeed), -1f, 1f) * 1.5f;
        float accelPitch = 0f;
        if (running && currentTargetSpeed > 0.1f)
            accelPitch = forwardSpeed < currentTargetSpeed - 0.4f ? -2.2f : (forwardSpeed > currentTargetSpeed + 0.4f ? 2.0f : 0f);
        if (state == RunState.Won) accelPitch = 2.6f; // nose dips as the truck brakes at the stop
        float k = 1f - Mathf.Exp(-7f * dt);
        tiltRoll = Mathf.Lerp(tiltRoll, targetRoll, k);
        tiltPitch = Mathf.Lerp(tiltPitch, accelPitch, k);

        float buzz = Mathf.Sin(bobT * 2.3f) * 0.012f * speedN + Mathf.Sin(bobT) * 0.01f * speedN;
        float crashWobble = crashCooldown > 0f ? Mathf.Sin(crashCooldown * 42f) * 7f * Mathf.Clamp01(crashCooldown / 0.9f) : 0f;

        visual.localPosition = visualBasePos + new Vector3(0f, buzz, 0f);
        visual.localRotation = visualBaseRot * Quaternion.Euler(tiltPitch, 0f, tiltRoll + crashWobble);

        // Crash grace blink: hide only the body visuals, never the controller.
        bool visible = crashCooldown <= 0f || Mathf.FloorToInt(crashCooldown * 12f) % 2 == 0;
        if (visual.gameObject.activeSelf != visible) visual.gameObject.SetActive(visible);
    }

    /// <summary>Called by the traffic manager when the hero overlaps another vehicle.</summary>
    public bool ApplyHit(Vector3 otherPos, float timePenalty)
    {
        if (crashCooldown > 0f || game == null || game.State != RunState.Running) return false;
        crashCooldown = 1.4f;
        crashFlash = 1f;
        float dir = transform.position.x - otherPos.x;
        if (Mathf.Abs(dir) < 0.05f) dir = UnityEngine.Random.value < 0.5f ? -1f : 1f;
        lateralVel = Mathf.Sign(dir) * 7.5f;
        forwardSpeed *= crashSpeedFactor;
        visualBaseRot = visualBaseRot; // keep base
        game.PenalizeTime(timePenalty, transform.position);
        return true;
    }
}
