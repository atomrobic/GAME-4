using UnityEngine;

/// <summary>Chase camera for the lorry: sits behind and above, follows the truck's forward motion tightly and
/// its sideways lane changes softly (so both sides of the road stay readable), widens the FOV with speed
/// and boost, and adds a decaying noise shake on crashes.</summary>
public class CameraRig : MonoBehaviour
{
    public static CameraRig Instance { get; private set; }

    public Transform target;
    public TruckController truck;
    public Camera cam;

    [Header("Framing")]
    public Vector3 offset = new Vector3(-1.7f, 5.0f, -10.2f);
    public Vector3 lookOffset = new Vector3(0.9f, 1.9f, 7.0f);
    public float lateralFollow = 0.45f;
    public float followSmooth = 7f;
    public float lookSmooth = 9f;
    public float titleLookShiftX = -5.5f;   // title screen: slide the look target left so the centred title stays clear of the lorry

    [Header("FOV")]
    public float baseFov = 60f;
    public float speedFovAdd = 4f;
    public float boostFovAdd = 7f;

    [Header("Shake")]
    public float maxShakeOffset = 0.5f;
    public float maxShakeAngle = 2.4f;
    public float shakeDecay = 1.8f;

    Vector3 posVel;
    Vector3 lookVel;
    Vector3 curLook;
    float fov;
    float fovVel;
    float shake;
    bool initialised;

    public float ShakeAmount => shake;
    public float CurrentFov => fov;

    void Awake()
    {
        Instance = this;
        if (cam == null) cam = GetComponent<Camera>();
        fov = baseFov;
        shake = 0f;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        if (target == null)
        {
            var tc = FindFirstObjectByType<TruckController>();
            if (tc != null) { target = tc.transform; if (truck == null) truck = tc; }
        }
        if (target != null) SnapNow();
    }

    /// <summary>Jumps straight to the framing pose (start of game / restart so there is no swoop).</summary>
    public void SnapNow()
    {
        if (target == null) return;
        Vector3 tp = target.position;
        transform.position = new Vector3(tp.x * lateralFollow + offset.x, offset.y, tp.z + offset.z);
        curLook = new Vector3(tp.x * lateralFollow + lookOffset.x + StateLookShift(), lookOffset.y, tp.z + lookOffset.z);
        transform.rotation = Quaternion.LookRotation(curLook - transform.position, Vector3.up);
        posVel = Vector3.zero; lookVel = Vector3.zero;
        initialised = true;
    }

    public void AddShake(float amount) { shake = Mathf.Clamp01(Mathf.Max(shake, amount)); }

    void LateUpdate()
    {
        if (target == null) return;
        if (!initialised) SnapNow();
        float dt = Time.unscaledDeltaTime;
        if (dt <= 0f) dt = 0.016f;
        if (dt > 0.1f) dt = 0.1f;

        Vector3 tp = target.position;
        Vector3 desired = new Vector3(tp.x * lateralFollow + offset.x, offset.y, tp.z + offset.z);
        transform.position = Vector3.SmoothDamp(transform.position, desired, ref posVel, 1f / followSmooth, 400f, dt);

        Vector3 lookAt = new Vector3(tp.x * lateralFollow + lookOffset.x + StateLookShift(), lookOffset.y, tp.z + lookOffset.z);
        curLook = Vector3.SmoothDamp(curLook, lookAt, ref lookVel, 1f / lookSmooth, 400f, dt);

        Quaternion rot = Quaternion.LookRotation(curLook - transform.position, Vector3.up);

        // Decaying multi-frequency shake (noise sampled at different rates so it never looks periodic).
        float s = shake * shake;
        if (shake > 0f) shake = Mathf.Max(0f, shake - dt * shakeDecay);
        float t = Time.unscaledTime;
        Vector3 ang = new Vector3(Noise(t * 34f, 1.7f), Noise(t * 31f, 7.3f), Noise(t * 27f, 3.9f)) * (maxShakeAngle * s);
        Vector3 pos = new Vector3(Noise(t * 29f, 11.2f), Noise(t * 33f, 5.4f), 0f) * (maxShakeOffset * s);
        transform.rotation = rot * Quaternion.Euler(ang);
        transform.position += transform.rotation * pos;

        // FOV opens up a touch with speed and wider still while boosting.
        float targetFov = baseFov;
        if (truck != null)
        {
            targetFov += Mathf.Clamp01(truck.SpeedNorm) * speedFovAdd;
            if (truck.Boosting) targetFov += boostFovAdd;
            if (truck.crashFlash > 0f) targetFov -= truck.crashFlash * 3.5f;
        }
        fov = Mathf.SmoothDamp(fov, targetFov, ref fovVel, 0.22f, 200f, dt);
        if (cam != null) cam.fieldOfView = fov;
    }

    float StateLookShift()
    {
        return (truck != null && truck.game != null && truck.game.State == RunState.Ready) ? titleLookShiftX : 0f;
    }

    static float Noise(float x, float seed)
    {
        return (Mathf.PerlinNoise(x, seed) - 0.5f) * 2f;
    }
}
