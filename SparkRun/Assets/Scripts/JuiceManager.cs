using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>Feedback juice for Truck Rush: pooled spark/chunk bursts in two materials, floating
/// "+5s / -5s / NEAR MISS +1s" text on a screen-space canvas layer, attached to gameplay events.</summary>
public class JuiceManager : MonoBehaviour
{
    public static JuiceManager Instance { get; private set; }

    [Header("Wired by the builder")]
    public Camera cam;
    public Material amberMaterial;    // URP Unlit HDR amber: fuel sparks
    public Material redMaterial;      // URP Unlit HDR red: crash debris
    public Material mintMaterial;     // URP Unlit HDR mint: near-miss streaks
    public Material blueMaterial;     // URP Unlit HDR blue: exhaust / start puffs
    public RectTransform floatTextLayer; // stretched UI layer for floating world-anchored text
    public TMP_FontAsset floatFont;

    [Header("Tunables")]
    public int burstCount = 10;
    public float burstSpeed = 6.5f;
    public float burstLife = 0.6f;
    public float burstSize = 0.28f;

    class Piece { public Transform t; public Vector3 vel; public float life; public float maxLife; public float size; }
    readonly List<Piece> pieces = new List<Piece>();

    class FloatText { public TextMeshProUGUI text; public float life; public float maxLife; public Vector2 anchored; public float rise; public float scaleFrom; }
    readonly List<FloatText> floats = new List<FloatText>();

    TruckGame game;
    TruckController truck;
    float idleExhaustTimer;

    void Awake()
    {
        Instance = this;
        if (cam == null) cam = Camera.main;
    }

    void Start()
    {
        game = TruckGame.Instance;
        truck = FindFirstObjectByType<TruckController>();
        BuildPool();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void BuildPool()
    {
        int total = burstCount * 3 + 12;
        for (int i = 0; i < total; i++)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "FxPiece_" + i;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(transform, false);
            go.SetActive(false);
            pieces.Add(new Piece { t = go.transform });
        }
        if (floatTextLayer != null)
        {
            for (int i = 0; i < 8; i++)
            {
                var go = new GameObject("FloatText_" + i, typeof(RectTransform));
                go.transform.SetParent(floatTextLayer, false);
                var rt = go.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(460f, 90f);
                var tmp = go.AddComponent<TextMeshProUGUI>();
                if (floatFont != null) tmp.font = floatFont;
                tmp.fontSize = 52f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.raycastTarget = false;
                tmp.text = "";
                go.SetActive(false);
                floats.Add(new FloatText { text = tmp });
            }
        }
    }

    // ---- Event hooks ----
    public void PlayFuelPickup(Vector3 pos)
    {
        Burst(pos, burstCount, amberMaterial, burstSpeed, burstLife, burstSize);
        Burst(pos, 4, mintMaterial, burstSpeed * 0.6f, burstLife * 0.8f, burstSize * 0.6f);
        SpawnFloatText(pos + Vector3.up * 1.2f, "+" + Mathf.RoundToInt(game != null ? game.fuelBonus : 5f) + "s", new Color(1f, 0.86f, 0.32f, 1f), 60f);
    }

    public void PlayCrash(Vector3 hitAt, Vector3 truckPos)
    {
        Burst(hitAt, burstCount + 4, redMaterial, burstSpeed * 1.05f, burstLife, burstSize * 0.9f);
        Burst(hitAt, 6, amberMaterial, burstSpeed * 0.7f, burstLife * 0.8f, burstSize * 0.7f);
        SpawnFloatText(truckPos + Vector3.up * 4.6f + Vector3.forward * 2.5f, "-" + Mathf.RoundToInt(game != null ? game.crashPenalty : 5f) + "s", new Color(1f, 0.34f, 0.45f, 1f), 58f);
    }

    public void PlayNearMiss(Vector3 truckPos)
    {
        SpawnFloatText(truckPos + Vector3.up * 4.4f + Vector3.forward * 1.5f, "NEAR MISS  +" + Mathf.RoundToInt(game != null ? game.nearMissBonus : 1f) + "s", new Color(0.32f, 1f, 0.82f, 1f), 46f);
        Burst(truckPos + new Vector3(0f, 1.6f, -3.4f), 5, mintMaterial, burstSpeed * 0.5f, burstLife * 0.6f, burstSize * 0.5f);
    }

    public void PlayStartPuff(Vector3 pos)
    {
        Burst(pos, 8, blueMaterial, burstSpeed * 0.45f, burstLife * 1.1f, burstSize * 0.9f);
    }

    // ---- Effects ----
    void Burst(Vector3 pos, int count, Material mat, float speed, float life, float size)
    {
        if (mat == null) return;
        int made = 0;
        for (int i = 0; i < pieces.Count && made < count; i++)
        {
            var p = pieces[i];
            if (p.t.gameObject.activeSelf) continue;
            p.t.gameObject.SetActive(true);
            p.t.position = pos + Random.insideUnitSphere * 0.25f;
            p.t.rotation = Random.rotation;
            p.t.localScale = Vector3.one * size * Random.Range(0.55f, 1.2f);
            Vector3 dir = Random.onUnitSphere;
            dir.y = Mathf.Abs(dir.y) * 0.8f + 0.3f;
            p.vel = dir.normalized * speed * Random.Range(0.55f, 1.15f);
            p.maxLife = life * Random.Range(0.75f, 1.15f);
            p.life = p.maxLife;
            p.size = size;
            var r = p.t.GetComponent<Renderer>();
            if (r != null) { r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }
            made++;
        }
    }

    static void SetTextAlpha(TextMeshProUGUI t, float a)
    {
        var c = t.color;
        c.a = a;
        t.color = c;
    }

    void SpawnFloatText(Vector3 worldPos, string txt, Color color, float fontSize)
    {
        if (floats.Count == 0 || cam == null) return;
        Vector3 sp = cam.WorldToScreenPoint(worldPos);
        if (sp.z < 0.1f) return;
        float sf = 1f;
        var canvas = floatTextLayer != null ? floatTextLayer.GetComponentInParent<Canvas>() : null;
        if (canvas != null) sf = canvas.scaleFactor;
        Vector2 anchored = new Vector2(sp.x / sf, sp.y / sf);

        FloatText ft = null;
        for (int i = 0; i < floats.Count; i++) if (!floats[i].text.gameObject.activeSelf) { ft = floats[i]; break; }
        if (ft == null)
        {
            ft = floats[0];
            for (int i = 1; i < floats.Count; i++) if (floats[i].life < ft.life) ft = floats[i];
        }
        ft.text.gameObject.SetActive(true);
        ft.text.text = txt;
        ft.text.fontSize = fontSize;
        ft.text.color = color;
        ft.anchored = anchored;
        ft.rise = 110f;
        ft.maxLife = 0.95f;
        ft.life = ft.maxLife;
        ft.scaleFrom = 1f;
        ft.text.rectTransform.anchoredPosition = anchored;
        ft.text.rectTransform.localScale = Vector3.one * 1.3f;
        SetTextAlpha(ft.text, 1f);
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (dt <= 0f) return;
        float wdt = Time.deltaTime; // world pieces slow down with pause

        for (int i = 0; i < pieces.Count; i++)
        {
            var p = pieces[i];
            if (!p.t.gameObject.activeSelf) continue;
            if (wdt > 0f)
            {
                p.life -= wdt;
                if (p.life <= 0f) { p.t.gameObject.SetActive(false); continue; }
                p.vel += Vector3.down * 12f * wdt;
                p.vel *= 1f - 2.4f * wdt;
                p.t.position += p.vel * wdt;
                p.t.Rotate(180f * wdt, 220f * wdt, 90f * wdt, Space.Self);
                float k = Mathf.Clamp01(p.life / p.maxLife);
                p.t.localScale = Vector3.one * p.size * (0.25f + 0.75f * k) * (1f + 0.25f * Mathf.Sin(k * Mathf.PI));
            }
        }

        for (int i = 0; i < floats.Count; i++)
        {
            var ft = floats[i];
            if (!ft.text.gameObject.activeSelf) continue;
            ft.life -= dt;
            if (ft.life <= 0f) { ft.text.gameObject.SetActive(false); continue; }
            float k = 1f - ft.life / ft.maxLife;
            float ease = 1f - Mathf.Pow(1f - k, 3f);
            ft.text.rectTransform.anchoredPosition = ft.anchored + new Vector2(0f, ft.rise * ease);
            float pop = 1f + 0.35f * Mathf.Exp(-k * 10f);
            ft.text.rectTransform.localScale = Vector3.one * pop;
            SetTextAlpha(ft.text, k < 0.62f ? 1f : Mathf.Clamp01(1f - (k - 0.62f) / 0.38f));
        }

        // Light exhaust puff at the stack while running.
        if (truck != null && game != null && game.State == RunState.Running && blueMaterial != null && cam != null)
        {
            idleExhaustTimer -= wdt;
            if (idleExhaustTimer <= 0f && truck.forwardSpeed > 3f)
            {
                idleExhaustTimer = truck.Boosting ? 0.07f : 0.16f;
                Vector3 wp = truck.transform.position + new Vector3(-1.05f, 4.35f, 1.2f);
                SpawnSinglePiece(wp, new Vector3(-0.5f, 1.3f, -2.2f) + Random.insideUnitSphere * 0.4f, blueMaterial, truck.Boosting ? 0.5f : 0.32f, 0.5f);
            }
        }
    }

    void SpawnSinglePiece(Vector3 pos, Vector3 vel, Material mat, float size, float life)
    {
        for (int i = 0; i < pieces.Count; i++)
        {
            var p = pieces[i];
            if (p.t.gameObject.activeSelf) continue;
            p.t.gameObject.SetActive(true);
            p.t.position = pos;
            p.t.rotation = Random.rotation;
            p.t.localScale = Vector3.one * size;
            p.vel = vel;
            p.maxLife = life;
            p.life = life;
            p.size = size * 0.45f; // shrinks as it lives
            var r = p.t.GetComponent<Renderer>();
            if (r != null) { r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; }
            return;
        }
    }

    public int ActiveFloatTexts
    {
        get
        {
            int n = 0;
            for (int i = 0; i < floats.Count; i++) if (floats[i].text.gameObject.activeSelf) n++;
            return n;
        }
    }
}
