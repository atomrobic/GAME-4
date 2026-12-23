using UnityEngine;

/// <summary>A single traffic vehicle (car, auto-rickshaw, bus or lorry). Pooled and driven by
/// TrafficManager: it just holds its kind data, its current speed and a little bump wobble.</summary>
public class TrafficVehicle : MonoBehaviour
{
    public string kind = "Car";
    public float halfWidth = 1.0f;
    public float halfLength = 2.1f;
    public float speedMin = 10f;
    public float speedMax = 15f;
    public int laneWeight = 1;            // relative chance to pick this vehicle type
    public Transform visual;

    [HideInInspector] public float speed;
    [HideInInspector] public bool scoredPass;
    [HideInInspector] public float wobble;

    Vector3 visualBasePos;
    Quaternion visualBaseRot;
    bool hasBase;

    void Awake()
    {
        if (visual == null && transform.childCount > 0) visual = transform.GetChild(0);
        if (visual != null) { visualBasePos = visual.localPosition; visualBaseRot = visual.localRotation; hasBase = true; }
    }

    public void ResetForSpawn(float laneX, float z, float runSpeed, float speedBoost)
    {
        transform.position = new Vector3(laneX, 0f, z);
        speed = Mathf.Clamp(runSpeed + speedBoost, speedMin, speedMax + speedBoost);
        scoredPass = false;
        wobble = 0f;
        if (visual != null && hasBase) { visual.localRotation = visualBaseRot; visual.localPosition = visualBasePos; }
    }

    public void Bump() { wobble = 0.55f; }

    public void TickVisual(float dt)
    {
        if (wobble > 0f && visual != null && hasBase)
        {
            wobble = Mathf.Max(0f, wobble - dt);
            float k = Mathf.Clamp01(wobble / 0.55f);
            visual.localRotation = visualBaseRot * Quaternion.Euler(0f, Mathf.Sin(wobble * 34f) * 7f * k, Mathf.Sin(wobble * 27f) * 3f * k);
        }
    }
}
