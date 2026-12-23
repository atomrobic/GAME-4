using UnityEngine;

/// <summary>Pools the floating fuel cans, spawns them down the highway ahead of the truck, and turns
/// collection into bonus seconds on the countdown clock.</summary>
public class FuelPickupManager : MonoBehaviour
{
    public static FuelPickupManager Instance { get; private set; }

    public TruckController truck;
    public TruckGame game;
    public FuelPickup[] pool;            // wired by the builder (inactive children)
    public float[] laneCenters = { -5.4f, -1.8f, 1.8f, 5.4f };
    public float pickupY = 1.15f;
    public float spawnAheadMin = 120f;
    public float spawnAheadMax = 200f;
    public float spawnIntervalMin = 1.7f;
    public float spawnIntervalMax = 2.5f;
    public float firstSpawnDelay = 1.6f;
    public float collectHalfWidth = 1.6f;
    public float collectHalfLength = 3.4f;

    float spawnTimer;
    System.Random rng;
    int activeCount;
    int collected;

    public int ActiveCount => activeCount;
    public int CollectedCount => collected;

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
        HideAll();
        spawnTimer = firstSpawnDelay;
    }

    void OnStateChanged(RunState s)
    {
        if (s == RunState.Running && game != null && game.RunTime < 0.05f)
        {
            HideAll();
            spawnTimer = firstSpawnDelay;
            collected = 0;
            for (int i = 0; i < 2; i++) SpawnNext(true);
        }
        else if (s == RunState.Ready || s == RunState.Won || s == RunState.Lost)
        {
            if (s != RunState.Won && s != RunState.Lost) HideAll();
        }
    }

    void HideAll()
    {
        if (pool == null) return;
        for (int i = 0; i < pool.Length; i++) if (pool[i] != null) pool[i].gameObject.SetActive(false);
        activeCount = 0;
    }

    FuelPickup GetFree()
    {
        if (pool == null) return null;
        for (int i = 0; i < pool.Length; i++) if (pool[i] != null && !pool[i].gameObject.activeSelf) return pool[i];
        return null;
    }

    void SpawnNext(bool prewarm = false)
    {
        var p = GetFree();
        if (p == null || truck == null) return;
        float z = prewarm ? truck.transform.position.z + Mathf.Lerp(spawnAheadMin, spawnAheadMax, 0.35f + 0.3f * (float)rng.NextDouble())
                          : truck.transform.position.z + Mathf.Lerp(spawnAheadMin, spawnAheadMax, (float)rng.NextDouble());
        int lane = rng.Next(laneCenters.Length);
        p.transform.position = new Vector3(laneCenters[lane], pickupY, z);
        p.gameObject.SetActive(true);
        activeCount++;
    }

    void Update()
    {
        if (game == null || truck == null) return;
        if (game.State != RunState.Running) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        spawnTimer -= dt;
        if (spawnTimer <= 0f)
        {
            if (activeCount < 3) SpawnNext();
            spawnTimer = Mathf.Lerp(spawnIntervalMin, spawnIntervalMax, (float)rng.NextDouble());
        }

        Vector3 tp = truck.transform.position;
        if (pool != null)
        {
            for (int i = 0; i < pool.Length; i++)
            {
                var p = pool[i];
                if (p == null || !p.gameObject.activeSelf) continue;
                Vector3 pp = p.transform.position;

                // Missed: the can slipped behind the truck.
                if (pp.z < tp.z - 10f)
                {
                    p.gameObject.SetActive(false);
                    activeCount = Mathf.Max(0, activeCount - 1);
                    continue;
                }

                if (Mathf.Abs(pp.x - tp.x) <= collectHalfWidth && Mathf.Abs(pp.z - tp.z) <= collectHalfLength)
                {
                    p.gameObject.SetActive(false);
                    activeCount = Mathf.Max(0, activeCount - 1);
                    collected++;
                    game.AddTime(game.fuelBonus, pp, true);
                    if (JuiceManager.Instance != null) JuiceManager.Instance.PlayFuelPickup(pp);
                    if (AudioManager.Instance != null) AudioManager.Instance.PlayPickup();
                }
            }
        }
    }
}
