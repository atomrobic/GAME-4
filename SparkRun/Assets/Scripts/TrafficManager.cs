using System.Collections.Generic;
using UnityEngine;

/// <summary>Owns the highway traffic: pools vehicles from the builder-made templates, keeps traffic flowing in
/// all four lanes ahead of the truck, resolves AABB collisions (time penalty, speed cut, shake) and
/// rewards close passes with a small "near miss" time bonus. No physics bodies are used.</summary>
public class TrafficManager : MonoBehaviour
{
    public static TrafficManager Instance { get; private set; }

    public TruckController truck;
    public TruckGame game;
    public TrafficVehicle[] pool;           // wired by the builder: one entry per vehicle instance (inactive)
    public float[] laneCenters = { -5.4f, -1.8f, 1.8f, 5.4f };
    public float spawnAheadMin = 85f;
    public float spawnAheadMax = 200f;
    public float despawnBehind = 30f;
    public int titleTraffic = 6;
    public int baseActive = 8;
    public int activePerLevel = 2;
    public int maxActive = 22;
    public float minGapSameLane = 18f;
    public float nearMissMaxGap = 1.25f;
    public float halfTruckWidth = 1.2f;
    public float halfTruckLength = 3.6f;

    readonly List<TrafficVehicle> active = new List<TrafficVehicle>();
    System.Random rng = new System.Random(System.Environment.TickCount);
    float spawnCooldown;

    public int ActiveCount => active.Count;
    public int NearMisses { get; private set; }

    void Awake()
    {
        Instance = this;
        rng = new System.Random(System.Environment.TickCount);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (game != null) game.StateChanged -= OnStateChanged;
    }

    void Start()
    {
        if (truck == null) truck = FindFirstObjectByType<TruckController>();
        if (game == null) game = TruckGame.Instance;
        if (game != null) game.StateChanged += OnStateChanged;
        // Title screen: the road ahead is already alive with a few vehicles.
        ClearAll();
        Warmup(titleTraffic, 55f, 195f);
    }

    void OnStateChanged(RunState s)
    {
        if (s == RunState.Running && game != null && game.RunTime < 0.05f)
        {
            ClearAll();
            NearMisses = 0;
            Warmup(TargetActive, 55f, 200f);
            spawnCooldown = 0.4f;
        }
        else if (s == RunState.Ready)
        {
            ClearAll();
            Warmup(titleTraffic, 55f, 195f);
        }
    }

    int TargetActive
    {
        get
        {
            if (game == null) return baseActive;
            if (game.State == RunState.Ready) return titleTraffic;
            return Mathf.Clamp(baseActive + (game.Level - 1) * activePerLevel, baseActive, maxActive);
        }
    }

    void ClearAll()
    {
        for (int i = 0; i < active.Count; i++)
            if (active[i] != null) active[i].gameObject.SetActive(false);
        active.Clear();
    }

    void Warmup(int count, float from, float to)
    {
        for (int i = 0; i < count; i++)
        {
            bool prewarm = true;
            if (!TrySpawn(prewarm, from, to) && active.Count >= pool.Length) break;
        }
    }

    TrafficVehicle GetFree()
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Length; i++) if (pool[i] != null && !pool[i].gameObject.activeSelf) return pool[i];
        return null;
    }

    bool LaneSlotFree(int lane, float z, float gap)
    {
        for (int i = 0; i < active.Count; i++)
        {
            var v = active[i];
            if (Mathf.Abs(v.transform.position.x - laneCenters[lane]) < 1.2f && Mathf.Abs(v.transform.position.z - z) < gap)
                return false;
        }
        return true;
    }

    int LanesBlockedNear(float z, float band)
    {
        int blocked = 0;
        for (int l = 0; l < laneCenters.Length; l++) if (!LaneSlotFree(l, z, band)) blocked++;
        return blocked;
    }

    bool TrySpawn(bool prewarm = false, float from = -1f, float to = -1f)
    {
        if (truck == null || pool == null || pool.Length == 0) return false;
        float a = from > 0f ? from : spawnAheadMin;
        float b = to > 0f ? to : spawnAheadMax;

        // Pick a vehicle type by lane weight from the pool's inactive entries.
        TrafficVehicle pick = null;
        int totalWeight = 0;
        for (int i = 0; i < pool.Length; i++)
        {
            var p = pool[i];
            if (p != null && !p.gameObject.activeSelf) totalWeight += Mathf.Max(1, p.laneWeight);
        }
        if (totalWeight <= 0) return false;
        int roll = rng.Next(totalWeight);
        for (int i = 0; i < pool.Length; i++)
        {
            var p = pool[i];
            if (p == null || p.gameObject.activeSelf) continue;
            roll -= Mathf.Max(1, p.laneWeight);
            if (roll < 0) { pick = p; break; }
        }
        if (pick == null) return false;

        for (int attempt = 0; attempt < 8; attempt++)
        {
            int lane = rng.Next(laneCenters.Length);
            float z = truck.transform.position.z + Mathf.Lerp(a, b, (float)rng.NextDouble());
            if (prewarm && attempt < 5) z = truck.transform.position.z + Mathf.Lerp(a, b, (attempt + 0.5f) / 6f);
            // Same-lane spacing and never a solid wall across the road.
            float gap = prewarm ? Mathf.Max(minGapSameLane, 30f) : minGapSameLane;
            if (!LaneSlotFree(lane, z, gap)) continue;
            if (LanesBlockedNear(z, 17f) >= 2 && active.Count > 0) continue;

            float levelBoost = game != null ? (game.Level - 1) * 0.5f : 0f;
            float s = Mathf.Lerp(pick.speedMin, pick.speedMax, (float)rng.NextDouble());
            pick.ResetForSpawn(laneCenters[lane], z, s, Mathf.Min(levelBoost, 3f));
            pick.gameObject.SetActive(true);
            active.Add(pick);
            return true;
        }
        return false;
    }

    void Update()
    {
        if (game == null || truck == null) return;
        RunState state = game.State;
        if (state == RunState.Paused) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        Vector3 tp = truck.transform.position;

        // Spawn up to the target fleet while running (or keep the title road alive).
        if (state == RunState.Running || state == RunState.Ready)
        {
            spawnCooldown -= dt;
            int target = TargetActive;
            if (spawnCooldown <= 0f && active.Count < target)
            {
                TrySpawn();
                spawnCooldown = 0.22f;
            }
        }

        // Car-following: a faster vehicle never drives through slower traffic ahead in its lane.
        for (int i = 0; i < active.Count; i++)
        {
            var v = active[i];
            float vx = v.transform.position.x, vz = v.transform.position.z;
            float cap = v.speedMax + 6f;
            for (int j = 0; j < active.Count; j++)
            {
                if (i == j) continue;
                var o = active[j];
                float ox = o.transform.position.x, oz = o.transform.position.z;
                if (Mathf.Abs(ox - vx) > 1.4f) continue;
                float gap = oz - vz;
                if (gap > 0f && gap < 5.5f + v.halfLength + o.halfLength && o.speed < v.speed)
                    cap = Mathf.Min(cap, o.speed);
            }
            if (cap < v.speed) v.speed = Mathf.MoveTowards(v.speed, cap, 16f * dt);
        }

        // Advance, despawn, animate.
        for (int i = active.Count - 1; i >= 0; i--)
        {
            var v = active[i];
            Vector3 p = v.transform.position;
            p.z += v.speed * dt;
            v.transform.position = p;
            v.TickVisual(dt);

            bool behind = p.z < tp.z - despawnBehind;
            bool tooFar = state == RunState.Ready && p.z > tp.z + 250f;
            if (behind || tooFar)
            {
                v.gameObject.SetActive(false);
                active.RemoveAt(i);
            }
        }

        if (state != RunState.Running) return;

        // Collision + near-miss checks against the hero truck.
        float truckX = tp.x, truckZ = tp.z;
        for (int i = 0; i < active.Count; i++)
        {
            var v = active[i];
            Vector3 vp = v.transform.position;
            float dx = Mathf.Abs(vp.x - truckX);
            float dz = Mathf.Abs(vp.z - truckZ);
            float sumX = halfTruckWidth + v.halfWidth;
            float sumZ = halfTruckLength + v.halfLength;

            if (dx < sumX && dz < sumZ)
            {
                if (truck.CanBeHit)
                {
                    Vector3 hitAt = new Vector3((vp.x + truckX) * 0.5f, 1.2f, (vp.z + truckZ) * 0.5f + 1.5f);
                    bool applied = truck.ApplyHit(vp, game.crashPenalty);
                    if (applied)
                    {
                        v.Bump();
                        v.speed *= 0.7f;
                        if (JuiceManager.Instance != null) JuiceManager.Instance.PlayCrash(hitAt, tp);
                        if (AudioManager.Instance != null) AudioManager.Instance.PlayCrash();
                        if (UIManager.Instance != null) UIManager.Instance.FlashPenalty(game.crashPenalty);
                        if (CameraRig.Instance != null) CameraRig.Instance.AddShake(0.6f);
                    }
                }
                continue;
            }

            // Near miss: the vehicle has just cleared the back of the truck after a tight squeeze.
            if (!v.scoredPass && vp.z < truckZ - sumZ - 0.05f)
            {
                v.scoredPass = true;
                float clearance = dx - sumX;
                if (clearance >= 0f && clearance < nearMissMaxGap && truck.forwardSpeed > 15f)
                {
                    NearMisses++;
                    game.AddTime(game.nearMissBonus, tp);
                    if (JuiceManager.Instance != null) JuiceManager.Instance.PlayNearMiss(tp);
                    if (AudioManager.Instance != null) AudioManager.Instance.PlayNearMiss();
                }
            }
        }
    }
}
