using UnityEngine;

/// <summary>A glowing fuel can / time token floating over a lane. Pooled and driven by FuelPickupManager
/// (AABB collection, no physics). The visual child spins and bobs.</summary>
public class FuelPickup : MonoBehaviour
{
    public Transform visual;
    public float spinSpeed = 95f;
    public float bobAmp = 0.18f;
    public float bobHz = 0.85f;

    float seed;
    float idleT;
    Vector3 visualBase;
    bool hasBase;

    void Awake()
    {
        if (visual == null && transform.childCount > 0) visual = transform.GetChild(0);
        if (visual != null) { visualBase = visual.localPosition; hasBase = true; }
        seed = Random.value * 10f;
    }

    void OnEnable()
    {
        idleT = 0f;
        if (visual != null && hasBase) { visual.localPosition = visualBase; visual.localRotation = Quaternion.identity; }
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        idleT += dt;
        if (visual != null)
        {
            visual.Rotate(0f, spinSpeed * dt, 0f, Space.Self);
            visual.localPosition = visualBase + new Vector3(0f, Mathf.Sin((idleT + seed) * bobHz * Mathf.PI * 2f) * bobAmp, 0f);
        }
    }
}
