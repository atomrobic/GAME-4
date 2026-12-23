using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.EventSystems;

/// <summary>Builds the whole Truck Rush scene from primitives, procedural sprites, materials and UI.
/// Assembled from staging parts into AgentScripts/TruckBuild.cs and run with:
/// unity command script run --file AgentScripts/TruckBuild.cs --entry TruckBuild.All</summary>
public static class TruckBuild
{
    public const string ScenePath = "Assets/Scenes/Main.unity";
    public const float SegLen = 60f;
    public const int SegCount = 6;
    public static readonly float[] Lanes = { -5.4f, -1.8f, 1.8f, 5.4f };

    static TMP_FontAsset font;
    static Sprite spRound, spCircle, spRing, spKnob, spWheel, spGear, spSquare;
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    static System.Random rng;
    static Camera mainCam;
    static System.Random Rng => rng;

    // ================================================================= helpers
    static Color C(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }
    static Color A(Color c, float a) { c.a = a; return c; }
    static Material M(string n) => mats[n];

    static void EnsureFolder(string path)
    {
        path = path.Replace('\\', '/');
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        string leaf = Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, leaf);
    }

    static void ImportTmp()
    {
        string fpath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fpath);
        if (font != null) return;
        string pkg = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";
        try { AssetDatabase.ImportPackage(pkg, false); } catch (Exception e) { Debug.LogWarning("TMP import: " + e.Message); }
        AssetDatabase.Refresh();
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(fpath);
        if (font == null) font = TMP_Settings.defaultFontAsset;
        if (font == null) Debug.LogError("TMP font still missing after essentials import");
    }

    // ================================================================= materials
    static Material MakeLit(string name, Color c, float smooth, float metal, float emis)
    {
        string path = "Assets/Materials/" + name + ".mat";
        var sh = Shader.Find("Universal Render Pipeline/Lit");
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(sh); m.name = name; AssetDatabase.CreateAsset(m, path); }
        else if (m.shader != sh) m.shader = sh;
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smooth);
        m.SetFloat("_Metallic", metal);
        if (emis > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", new Color(c.r * emis, c.g * emis, c.b * emis, 1f));
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        else
        {
            m.DisableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
        }
        EditorUtility.SetDirty(m);
        mats[name] = m;
        return m;
    }

    static Material MakeUnlit(string name, Color c, float intensity)
    {
        string path = "Assets/Materials/" + name + ".mat";
        var sh = Shader.Find("Universal Render Pipeline/Unlit");
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(sh); m.name = name; AssetDatabase.CreateAsset(m, path); }
        else if (m.shader != sh) m.shader = sh;
        m.SetColor("_BaseColor", new Color(c.r * intensity, c.g * intensity, c.b * intensity, 1f));
        EditorUtility.SetDirty(m);
        mats[name] = m;
        return m;
    }

    static void BuildMaterials()
    {
        mats.Clear();
        // road
        MakeLit("Asphalt", C("#3C4149"), 0.16f, 0f, 0f);
        MakeLit("AsphaltDark", C("#2E3239"), 0.12f, 0f, 0f);
        MakeLit("LineYellow", C("#FFD23F"), 0.25f, 0f, 0.12f);
        MakeLit("LineWhite", C("#F4F6F8"), 0.25f, 0f, 0.06f);
        MakeLit("Dirt", C("#C99A5B"), 0.04f, 0f, 0f);
        MakeLit("Kerb", C("#D64545"), 0.2f, 0f, 0f);
        // ground & distance
        MakeLit("Grass", C("#5DBB46"), 0.04f, 0f, 0f);
        MakeLit("GrassDark", C("#3E9138"), 0.04f, 0f, 0f);
        MakeLit("Hill", C("#3F9A62"), 0.02f, 0f, 0f);
        MakeLit("HillFar", C("#6FB7A8"), 0.02f, 0f, 0f);
        MakeLit("Cloud", C("#FFFFFF"), 0.0f, 0f, 0.35f);
        // hero truck
        MakeLit("Cab", C("#F0512B"), 0.56f, 0.12f, 0f);
        MakeLit("CabTrim", C("#FFD23F"), 0.5f, 0.1f, 0f);
        MakeLit("CargoYellow", C("#F7B52C"), 0.5f, 0.05f, 0f);
        MakeLit("CargoGreen", C("#1FA35C"), 0.5f, 0.05f, 0f);
        MakeLit("CargoPink", C("#E84A8A"), 0.5f, 0.05f, 0f);
        MakeLit("CargoCyan", C("#25B6C9"), 0.5f, 0.05f, 0f);
        MakeLit("Tarp", C("#1F6FE5"), 0.34f, 0f, 0f);
        MakeLit("TarpLight", C("#3B8CF5"), 0.34f, 0f, 0f);
        MakeLit("TarpStrap", C("#123E8F"), 0.3f, 0f, 0f);
        MakeLit("Chrome", C("#CBD1D9"), 0.82f, 0.8f, 0f);
        MakeLit("Tyre", C("#1C1D22"), 0.12f, 0f, 0f);
        MakeLit("Hub", C("#9AA1AB"), 0.6f, 0.55f, 0f);
        MakeLit("Glass", C("#1B2C3E"), 0.9f, 0.35f, 0f);
        MakeLit("Headlight", C("#FFF2B0"), 0.6f, 0f, 2.6f);
        MakeLit("Taillight", C("#E23B3B"), 0.5f, 0f, 2.0f);
        MakeLit("Chassis", C("#2A2D33"), 0.22f, 0.2f, 0f);
        // traffic
        MakeLit("CarWhite", C("#F2F3F5"), 0.62f, 0.1f, 0f);
        MakeLit("CarSilver", C("#B4BCC6"), 0.62f, 0.3f, 0f);
        MakeLit("CarRed", C("#D93A3A"), 0.62f, 0.1f, 0f);
        MakeLit("CarBlue", C("#2F80D9"), 0.62f, 0.1f, 0f);
        MakeLit("CarYellow", C("#F6C431"), 0.62f, 0.1f, 0f);
        MakeLit("AutoGreen", C("#2E9E4F"), 0.5f, 0.05f, 0f);
        MakeLit("AutoYellow", C("#F5C531"), 0.5f, 0.05f, 0f);
        MakeLit("BusRed", C("#D5402F"), 0.45f, 0.05f, 0f);
        MakeLit("BusBlue", C("#2B6CC4"), 0.45f, 0.05f, 0f);
        MakeLit("TrafficDark", C("#22262C"), 0.25f, 0.1f, 0f);
        // scenery
        MakeLit("TreeLeaf", C("#2F9E4F"), 0.08f, 0f, 0f);
        MakeLit("TreeLeafLight", C("#57C463"), 0.08f, 0f, 0f);
        MakeLit("Trunk", C("#7A4B2A"), 0.08f, 0f, 0f);
        MakeLit("WallCream", C("#F5E4C3"), 0.1f, 0f, 0f);
        MakeLit("WallPink", C("#F28CB1"), 0.1f, 0f, 0f);
        MakeLit("WallBlue", C("#6EC6FF"), 0.1f, 0f, 0f);
        MakeLit("WallYellow", C("#FFDD73"), 0.1f, 0f, 0f);
        MakeLit("RoofRed", C("#C0392B"), 0.18f, 0f, 0f);
        MakeLit("RoofBlue", C("#2B5FA8"), 0.18f, 0f, 0f);
        MakeLit("PumpOrange", C("#F58220"), 0.35f, 0f, 0f);
        MakeLit("PumpBlue", C("#1F5FBF"), 0.35f, 0f, 0f);
        MakeLit("SignGreen", C("#1B8A4B"), 0.3f, 0f, 0f);
        MakeLit("SignRed", C("#D63B2F"), 0.3f, 0f, 0f);
        MakeLit("PoleGrey", C("#5A616B"), 0.35f, 0.3f, 0f);
        MakeLit("Stone", C("#F7F5EF"), 0.08f, 0f, 0f);
        MakeLit("Window", C("#27405C"), 0.75f, 0.2f, 0f);
        MakeLit("Door", C("#6B3F26"), 0.18f, 0f, 0f);
        // pickups
        MakeLit("PickupBody", C("#FFB629"), 0.55f, 0.1f, 0.9f);
        MakeLit("PickupBand", C("#22E0B0"), 0.55f, 0.1f, 1.3f);
        MakeLit("PickupCap", C("#2A2D33"), 0.3f, 0.2f, 0f);
        // fx (HDR unlit)
        MakeUnlit("FxAmber", C("#FFBE3C"), 3.0f);
        MakeUnlit("FxRed", C("#FF465F"), 3.0f);
        MakeUnlit("FxMint", C("#3CFFC8"), 3.0f);
        MakeUnlit("FxBlue", C("#96BEFF"), 1.5f);
    }

    // ================================================================= procedural UI sprites
    static float SdDisc(float x, float y, float r) => Mathf.Sqrt(x * x + y * y) - r;

    static float SdBox(float x, float y, float hx, float hy, float r)
    {
        float dx = Mathf.Abs(x) - hx + r, dy = Mathf.Abs(y) - hy + r;
        float ox = Mathf.Max(dx, 0f), oy = Mathf.Max(dy, 0f);
        return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(dx, dy), 0f) - r;
    }

    static float SdSegment(float px, float py, float ax, float ay, float bx, float by, float r)
    {
        float pax = px - ax, pay = py - ay, bax = bx - ax, bay = by - ay;
        float h = Mathf.Clamp01((pax * bax + pay * bay) / Mathf.Max(1e-6f, bax * bax + bay * bay));
        float dx = pax - bax * h, dy = pay - bay * h;
        return Mathf.Sqrt(dx * dx + dy * dy) - r;
    }

    static Sprite MakeSprite(string name, int size, Vector4 borderPx, Func<float, float, float> sdf)
    {
        EnsureFolder("Assets/Art");
        string path = "Assets/Art/" + name + ".png";
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var px = new Color32[size * size];
        float scale = size * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f) / scale - 1f, ny = (y + 0.5f) / scale - 1f;
                float d = sdf(nx, ny) * scale;            // signed distance in pixels
                float a = Mathf.Clamp01(0.5f - d);
                px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        tex.SetPixels32(px);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.filterMode = FilterMode.Bilinear;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.maxTextureSize = 512;
        var s = new TextureImporterSettings();
        imp.ReadTextureSettings(s);
        s.spriteBorder = borderPx;
        s.spriteMeshType = SpriteMeshType.FullRect;
        s.spriteGenerateFallbackPhysicsShape = false;
        imp.SetTextureSettings(s);
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static void BuildSprites()
    {
        spRound = MakeSprite("ui_round", 64, new Vector4(24, 24, 24, 24), (x, y) => SdBox(x, y, 0.98f, 0.98f, 0.62f));
        spSquare = MakeSprite("ui_square", 16, Vector4.zero, (x, y) => SdBox(x, y, 0.99f, 0.99f, 0.16f));
        spCircle = MakeSprite("ui_circle", 96, Vector4.zero, (x, y) => SdDisc(x, y, 0.97f));
        spRing = MakeSprite("ui_ring", 128, Vector4.zero, (x, y) => Mathf.Abs(SdDisc(x, y, 0.90f)) - 0.055f);
        spKnob = MakeSprite("ui_knob", 48, Vector4.zero, (x, y) => SdDisc(x, y, 0.96f));
        spWheel = MakeSprite("ui_wheel", 256, Vector4.zero, (x, y) =>
        {
            float d = Mathf.Abs(SdDisc(x, y, 0.86f)) - 0.085f;
            d = Mathf.Min(d, SdDisc(x, y, 0.20f));
            d = Mathf.Min(d, SdSegment(x, y, 0f, 0f, -0.80f, 0.02f, 0.075f));
            d = Mathf.Min(d, SdSegment(x, y, 0f, 0f, 0.80f, 0.02f, 0.075f));
            d = Mathf.Min(d, SdSegment(x, y, 0f, 0f, 0f, -0.82f, 0.075f));
            d = Mathf.Max(d, -SdDisc(x, y, 0.085f)); // hub hole
            return d;
        });
        spGear = MakeSprite("ui_gear", 128, Vector4.zero, (x, y) =>
        {
            float d = Mathf.Abs(SdDisc(x, y, 0.56f)) - 0.13f;
            for (int k = 0; k < 8; k++)
            {
                float ang = k * Mathf.PI / 4f;
                float cs = Mathf.Cos(ang), sn = Mathf.Sin(ang);
                float u = x * cs + y * sn, v = -x * sn + y * cs;
                d = Mathf.Min(d, SdBox(u - 0.78f, v, 0.17f, 0.125f, 0.045f));
            }
            d = Mathf.Max(d, -SdDisc(x, y, 0.20f));
            return d;
        });
    }

    // ================================================================= primitive builders
    static GameObject Obj(string name, Transform parent, Vector3 localPos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        return go;
    }

    static GameObject Prim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 rot, Vector3 scale, Material mat, bool shadows = true)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        var col = go.GetComponent<Collider>();
        if (col != null) UnityEngine.Object.DestroyImmediate(col);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(rot);
        go.transform.localScale = scale;
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
        r.receiveShadows = shadows;
        return go;
    }

    static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool shadows = true)
        => Prim(PrimitiveType.Cube, name, parent, pos, Vector3.zero, scale, mat, shadows);

    static GameObject BoxR(string name, Transform parent, Vector3 pos, Vector3 rot, Vector3 scale, Material mat, bool shadows = true)
        => Prim(PrimitiveType.Cube, name, parent, pos, rot, scale, mat, shadows);

    static GameObject Cyl(string name, Transform parent, Vector3 pos, Vector3 rot, Vector3 scale, Material mat, bool shadows = true)
        => Prim(PrimitiveType.Cylinder, name, parent, pos, rot, scale, mat, shadows);

    static GameObject Ball(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool shadows = true)
        => Prim(PrimitiveType.Sphere, name, parent, pos, Vector3.zero, scale, mat, shadows);

    // World-space label (readable by drivers travelling along +Z when rot = identity).
    static GameObject Label3D(string text, Transform parent, Vector3 pos, Vector3 rot, float size, Color color, float width = 6f)
    {
        var go = new GameObject("Label_" + text);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(rot);
        var t = go.AddComponent<TextMeshPro>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.fontStyle = FontStyles.Bold;
        t.rectTransform.sizeDelta = new Vector2(width, size * 0.25f + 0.4f);
        t.overflowMode = TextOverflowModes.Overflow;
        return go;
    }

    // ================================================================= entry point
    public static string All()
    {
        foreach (var d in new[] { "Assets/Scenes", "Assets/Materials", "Assets/Art", "Assets/Settings", "Assets/Prefabs" })
            EnsureFolder(d);

        ImportTmp();
        BuildMaterials();
        BuildSprites();
        rng = new System.Random(20261223);
        mats.TryGetValue("Asphalt", out _);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SetupRenderSettings();
        BuildWorld();
        BuildUI();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        return "TruckBuild OK: " + ScenePath;
    }

    static void SetupRenderSettings()
    {
        // Sky
        string skyPath = "Assets/Settings/Sky.mat";
        var sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
        if (sky == null) { sky = new Material(Shader.Find("Skybox/Procedural")); AssetDatabase.CreateAsset(sky, skyPath); }
        sky.SetFloat("_SunSize", 0.045f);
        sky.SetFloat("_SunSizeConvergence", 5f);
        sky.SetFloat("_AtmosphereThickness", 1.0f);
        sky.SetColor("_SkyTint", new Color(0.40f, 0.63f, 0.92f));
        sky.SetColor("_GroundColor", new Color(0.62f, 0.70f, 0.66f));
        sky.SetFloat("_Exposure", 1.3f);
        RenderSettings.skybox = sky;

        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.60f, 0.76f, 0.96f);
        RenderSettings.ambientEquatorColor = new Color(0.70f, 0.72f, 0.68f);
        RenderSettings.ambientGroundColor = new Color(0.40f, 0.38f, 0.32f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.76f, 0.86f, 0.96f);
        RenderSettings.fogStartDistance = 120f;
        RenderSettings.fogEndDistance = 470f;

        // Sun
        var sunGo = Obj("Sun", null, Vector3.zero);
        sunGo.transform.rotation = Quaternion.Euler(46f, -34f, 0f);
        var sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = C("#FFF1D6");
        sun.intensity = 1.35f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.72f;
        RenderSettings.sun = sun;

        // Cool fill from the opposite side
        var fillGo = Obj("FillLight", null, Vector3.zero);
        fillGo.transform.rotation = Quaternion.Euler(28f, 142f, 0f);
        var fill = fillGo.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.color = C("#9CC4FF");
        fill.intensity = 0.22f;
        fill.shadows = LightShadows.None;

        // Post-processing volume
        string profPath = "Assets/Settings/TruckPost.asset";
        var prof = AssetDatabase.LoadAssetAtPath<VolumeProfile>(profPath);
        if (prof == null)
        {
            prof = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(prof, profPath);
            var bloom = prof.Add<Bloom>(true);
            bloom.intensity.Override(0.5f);
            bloom.threshold.Override(1.05f);
            bloom.scatter.Override(0.62f);
            AssetDatabase.AddObjectToAsset(bloom, prof);
            var tm = prof.Add<Tonemapping>(true);
            tm.mode.Override(TonemappingMode.ACES);
            AssetDatabase.AddObjectToAsset(tm, prof);
            var vig = prof.Add<Vignette>(true);
            vig.intensity.Override(0.22f);
            vig.smoothness.Override(0.42f);
            vig.color.Override(new Color(0.04f, 0.07f, 0.14f));
            AssetDatabase.AddObjectToAsset(vig, prof);
            var ca = prof.Add<ColorAdjustments>(true);
            ca.postExposure.Override(0.1f);
            ca.contrast.Override(10f);
            ca.saturation.Override(14f);
            AssetDatabase.AddObjectToAsset(ca, prof);
            EditorUtility.SetDirty(prof);
        }
        var volGo = Obj("PostFX", null, Vector3.zero);
        var vol = volGo.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 1f;
        vol.sharedProfile = prof;
    }


    // ================================================================= environment
    static readonly List<Transform> segRoots = new List<Transform>();
    static readonly List<Transform> followers = new List<Transform>();
    static int grassRngSeed = 777;

    static void BuildEnvironment()
    {
        MakeLit("Lamp", C("#FFF3C4"), 0.4f, 0f, 1.8f);
        var envRoot = Obj("Environment", null, Vector3.zero);
        for (int i = 0; i < SegCount; i++)
        {
            float z = -60f + i * SegLen;
            var seg = Obj("Segment_" + i, envRoot.transform, new Vector3(0f, 0f, z));
            BuildRoadSegment(seg.transform, i);
            segRoots.Add(seg.transform);
        }
        BuildBackdrop(envRoot.transform);
    }

    static void BuildRoadSegment(Transform seg, int idx)
    {
        // ---- ground + road slab
        Box("GrassBase", seg, new Vector3(0f, -0.34f, 0f), new Vector3(150f, 0.3f, SegLen), M("Grass"));
        Box("Asphalt", seg, new Vector3(0f, -0.15f, 0f), new Vector3(16.4f, 0.3f, SegLen), M("Asphalt"));
        Box("DirtL", seg, new Vector3(-9.85f, 0.0f, 0f), new Vector3(2.7f, 0.2f, SegLen), M("Dirt"));
        Box("DirtR", seg, new Vector3(9.85f, 0.0f, 0f), new Vector3(2.7f, 0.2f, SegLen), M("Dirt"));

        // ---- lane markings
        Box("CentreYellowL", seg, new Vector3(-0.17f, 0.012f, 0f), new Vector3(0.14f, 0.024f, SegLen), M("LineYellow"), false);
        Box("CentreYellowR", seg, new Vector3(0.17f, 0.012f, 0f), new Vector3(0.14f, 0.024f, SegLen), M("LineYellow"), false);
        Box("EdgeWhiteL", seg, new Vector3(-7.02f, 0.012f, 0f), new Vector3(0.18f, 0.024f, SegLen), M("LineWhite"), false);
        Box("EdgeWhiteR", seg, new Vector3(7.02f, 0.012f, 0f), new Vector3(0.18f, 0.024f, SegLen), M("LineWhite"), false);
        for (int k = 0; k < 6; k++)
        {
            float dz = -25f + k * 10f;
            Box("DashL", seg, new Vector3(-3.6f, 0.012f, dz), new Vector3(0.16f, 0.024f, 3.8f), M("LineWhite"), false);
            Box("DashR", seg, new Vector3(3.6f, 0.012f, dz), new Vector3(0.16f, 0.024f, 3.8f), M("LineWhite"), false);
        }

        // ---- red / white kerbs
        foreach (float side in new[] { -1f, 1f })
        {
            Box("Kerb", seg, new Vector3(side * 8.42f, 0.12f, 0f), new Vector3(0.36f, 0.36f, SegLen), M("Kerb"));
            for (int k = 0; k < 6; k++)
                Box("KerbWhite", seg, new Vector3(side * 8.42f, 0.125f, -25f + k * 10f), new Vector3(0.4f, 0.38f, 2.4f), M("LineWhite"));
        }

        // ---- deterministic dressing for this segment
        var r = new System.Random(4200 + idx * 37);

        // streetlights, alternate sides every 30 m
        for (int k = 0; k < 2; k++)
        {
            float side = ((idx + k) % 2 == 0) ? 1f : -1f;
            float z = -15f + k * 30f + ((idx % 2 == 0) ? 7f : -7f);
            BuildStreetLight(seg, new Vector3(side * 9.3f, 0f, z), side);
        }

        // milestone
        float msSide = (idx % 2 == 0) ? 1f : -1f;
        BuildMilestone(seg, new Vector3(msSide * 9.15f, 0.08f, -4f + (float)r.NextDouble() * 8f), msSide);

        // highway distance board (green)
        float boardSide = (idx % 2 == 0) ? -1f : 1f;
        string[] dests = { "DELHI 120", "AGRA 64", "JAIPUR 210", "NH 44", "KANPUR 88", "PUNE 150" };
        BuildRoadBoard(seg, new Vector3(boardSide * 11.2f, 0f, 22f - (float)r.NextDouble() * 6f), boardSide, dests[(idx + 3) % dests.Length]);

        // buildings / dhabas on both sides
        string[] signs = { "DHABA", "CHAI STALL", "TRUCK REPAIR", "HIGHWAY DHABA", "SWEETS", "TYRE WORKS", "PUNJABI DHABA", "FRUIT JUICE", "MOTEL", "SPICE DHABA" };
        float[] bx = { 19f, 22.5f, 18f, 24f };
        for (int k = 0; k < 2; k++)
        {
            float side = (k == 0) ? 1f : -1f;
            // keep left side lighter on some segments so the petrol pump has room
            bool pumpHere = (k == 0 && idx % 3 == 0) || (k == 1 && idx % 3 == 1);
            if (pumpHere)
            {
                BuildPetrolPump(seg, new Vector3(side * 21.5f, 0f, side > 0 ? 4f : -6f), side);
                // plus a small shop behind
                BuildBuilding(seg, new Vector3(side * 27.5f, 0f, side > 0 ? -24f : 20f), side, (idx + k) % 4, signs[(idx * 2 + k) % signs.Length], -6f + (float)r.NextDouble() * 12f, 1f);
                continue;
            }
            float z = (side > 0 ? -17f : 14f) + ((float)r.NextDouble() - 0.5f) * 10f;
            float x = (side > 0 ? bx[(idx + k) % bx.Length] : -bx[(idx + k + 1) % bx.Length]);
            float yawJit = ((float)r.NextDouble() - 0.5f) * 22f;
            float sc = 0.9f + (float)r.NextDouble() * 0.35f;
            BuildBuilding(seg, new Vector3(x, 0f, z), side, (idx * 2 + k) % 5, signs[(idx * 2 + k + 1) % signs.Length], yawJit, sc);
        }

        // trees + bushes on both verges
        for (int k = 0; k < 9; k++)
        {
            float side = (k % 2 == 0) ? 1f : -1f;
            float x = side * (12.2f + (float)r.NextDouble() * 13f);
            float z = -28f + (float)r.NextDouble() * 56f;
            float sc = 0.85f + (float)r.NextDouble() * 0.55f;
            BuildTree(seg, new Vector3(x, 0f, z), sc, r.Next(3));
        }
        for (int k = 0; k < 8; k++)
        {
            float side = (k % 2 == 0) ? 1f : -1f;
            float x = side * (10.6f + (float)r.NextDouble() * 5f);
            float z = -28f + (float)r.NextDouble() * 56f;
            if (r.Next(3) == 0) Ball("Rock", seg, new Vector3(x, 0.18f, z), new Vector3(1.1f + (float)r.NextDouble() * 0.8f, 0.6f, 0.9f), M("Stone"));
            else Ball("Bush", seg, new Vector3(x, 0.3f, z), new Vector3(1.7f, 1.2f, 1.6f) * (0.8f + (float)r.NextDouble() * 0.6f), k % 4 == 0 ? M("TreeLeafLight") : M("TreeLeaf"));
        }
    }

    static void BuildTree(Transform parent, Vector3 pos, float sc, int variant)
    {
        var t = Obj("Tree", parent, pos);
        t.transform.localScale = Vector3.one * sc;
        if (variant == 0)
        {
            Cyl("Trunk", t.transform, new Vector3(0f, 0.95f, 0f), Vector3.zero, new Vector3(0.42f, 0.95f, 0.42f), M("Trunk"));
            Ball("Canopy", t.transform, new Vector3(0f, 2.9f, 0f), new Vector3(2.9f, 2.5f, 2.9f), M("TreeLeaf"));
            Ball("CanopyLight", t.transform, new Vector3(0.55f, 3.7f, 0.2f), new Vector3(1.8f, 1.6f, 1.8f), M("TreeLeafLight"));
        }
        else if (variant == 1)
        {
            Cyl("Trunk", t.transform, new Vector3(0f, 0.8f, 0f), Vector3.zero, new Vector3(0.34f, 0.8f, 0.34f), M("Trunk"));
            for (int k = 0; k < 3; k++)
                Ball("Canopy", t.transform, new Vector3((k - 1) * 0.9f, 2.4f + (k == 1 ? 0.7f : 0f), (k % 2) * 0.5f), new Vector3(2.2f, 2.1f, 2.2f) * (k == 1 ? 1.15f : 1f), k == 1 ? M("TreeLeafLight") : M("TreeLeaf"));
        }
        else
        {
            // palm
            Cyl("Trunk", t.transform, new Vector3(0f, 2.0f, 0f), new Vector3(0f, 0f, 4f), new Vector3(0.32f, 2.0f, 0.32f), M("Trunk"));
            for (int k = 0; k < 5; k++)
            {
                float ang = k * 72f;
                float rad = ang * Mathf.Deg2Rad;
                var leaf = Ball("Frond", t.transform, new Vector3(Mathf.Cos(rad) * 1.25f, 4.3f - 0.15f * (k % 2), Mathf.Sin(rad) * 1.25f), new Vector3(2.7f, 0.34f, 0.95f), k % 2 == 0 ? M("TreeLeafLight") : M("TreeLeaf"));
                leaf.transform.localRotation = Quaternion.Euler(0f, -ang, -14f);
            }
            Ball("PalmTop", t.transform, new Vector3(0f, 4.35f, 0f), new Vector3(0.9f, 0.7f, 0.9f), M("TreeLeaf"));
        }
    }

    static void BuildStreetLight(Transform parent, Vector3 pos, float side)
    {
        var p = Obj("StreetLight", parent, pos);
        Cyl("Pole", p.transform, new Vector3(0f, 3.3f, 0f), Vector3.zero, new Vector3(0.17f, 3.3f, 0.17f), M("PoleGrey"));
        Box("Arm", p.transform, new Vector3(-side * 0.95f, 6.6f, 0f), new Vector3(2.0f, 0.13f, 0.13f), M("PoleGrey"));
        Box("LampHead", p.transform, new Vector3(-side * 1.85f, 6.48f, 0f), new Vector3(0.7f, 0.16f, 0.32f), M("Lamp"), false);
        Box("Base", p.transform, new Vector3(0f, 0.3f, 0f), new Vector3(0.5f, 0.6f, 0.5f), M("PoleGrey"));
    }

    static void BuildMilestone(Transform parent, Vector3 pos, float side)
    {
        var m = Obj("Milestone", parent, pos);
        Box("Stone", m.transform, new Vector3(0f, 0.35f, 0f), new Vector3(0.42f, 0.7f, 0.3f), M("Stone"));
        Box("Top", m.transform, new Vector3(0f, 0.74f, 0f), new Vector3(0.44f, 0.16f, 0.32f), M("PumpOrange"));
    }

    static void BuildRoadBoard(Transform parent, Vector3 pos, float side, string text)
    {
        var b = Obj("RoadBoard", parent, pos);
        b.transform.localRotation = Quaternion.Euler(0f, side > 0 ? 16f : -16f, 0f);
        Cyl("PostL", b.transform, new Vector3(-0.9f, 1.5f, 0f), Vector3.zero, new Vector3(0.16f, 1.5f, 0.16f), M("PoleGrey"));
        Cyl("PostR", b.transform, new Vector3(0.9f, 1.5f, 0f), Vector3.zero, new Vector3(0.16f, 1.5f, 0.16f), M("PoleGrey"));
        Box("Board", b.transform, new Vector3(0f, 3.35f, 0f), new Vector3(3.3f, 1.15f, 0.14f), M("SignGreen"));
        Box("BoardRim", b.transform, new Vector3(0f, 2.72f, 0f), new Vector3(3.36f, 0.1f, 0.16f), M("LineWhite"));
        Label3D(text, b.transform, new Vector3(0f, 3.38f, -0.1f), Vector3.zero, 3.4f, C("#FFFFFF"), 6f);
    }

    static void BuildBuilding(Transform parent, Vector3 pos, float side, int variant, string sign, float yawJitter, float sc)
    {
        var b = Obj("Shop_" + sign, parent, pos);
        b.transform.localRotation = Quaternion.Euler(0f, side * 44f + yawJitter, 0f);
        b.transform.localScale = Vector3.one * sc;

        string[] walls = { "WallCream", "WallPink", "WallBlue", "WallYellow", "WallCream" };
        string[] roofs = { "RoofRed", "RoofBlue", "RoofRed", "RoofBlue", "SignGreen" };
        string[] signs = { "SignGreen", "SignRed", "RoofBlue", "SignGreen", "SignRed" };
        Material wall = M(walls[variant % walls.Length]);
        Material roof = M(roofs[variant % roofs.Length]);
        Material signMat = M(signs[variant % signs.Length]);

        float w = 5.0f, h = 3.2f, d = 4.6f;
        Box("Floor", b.transform, new Vector3(0f, 0.1f, 0f), new Vector3(w + 1.4f, 0.2f, d + 1.4f), M("Stone"));
        Box("Walls", b.transform, new Vector3(0f, h * 0.5f + 0.1f, 0f), new Vector3(w, h, d), wall);
        Box("Roof", b.transform, new Vector3(0f, h + 0.25f, 0f), new Vector3(w + 0.7f, 0.3f, d + 0.7f), roof);
        // front = local -Z
        float fz = -d * 0.5f;
        Box("Door", b.transform, new Vector3(-w * 0.24f, 1.15f, fz - 0.04f), new Vector3(1.15f, 2.1f, 0.12f), M("Door"));
        Box("Window1", b.transform, new Vector3(w * 0.18f, 1.9f, fz - 0.04f), new Vector3(1.5f, 1.05f, 0.1f), M("Window"));
        Box("Window2", b.transform, new Vector3(w * 0.18f + 0.0f, 1.9f, fz - 0.06f), new Vector3(1.72f, 1.27f, 0.06f), M("LineYellow"));
        Box("WindowGlass1", b.transform, new Vector3(w * 0.18f, 1.9f, fz - 0.1f), new Vector3(1.46f, 1.0f, 0.06f), M("Window"));
        BoxR("Awning", b.transform, new Vector3(w * 0.12f, 2.72f, fz - 0.55f), new Vector3(-16f, 0f, 0f), new Vector3(w * 0.95f, 0.1f, 1.35f), variant % 2 == 0 ? M("RoofRed") : M("SignGreen"));
        // roof sign board
        Box("SignBoard", b.transform, new Vector3(0f, h + 0.95f, fz + 0.1f), new Vector3(w * 0.86f, 0.95f, 0.24f), signMat);
        Box("SignPostL", b.transform, new Vector3(-w * 0.36f, h + 0.45f, fz + 0.1f), new Vector3(0.12f, 0.5f, 0.12f), M("PoleGrey"));
        Box("SignPostR", b.transform, new Vector3(w * 0.36f, h + 0.45f, fz + 0.1f), new Vector3(0.12f, 0.5f, 0.12f), M("PoleGrey"));
        Label3D(sign, b.transform, new Vector3(0f, h + 0.95f, fz - 0.06f), Vector3.zero, 2.6f, C("#FFF8E7"), 6.2f);

        if (variant == 2)
        {
            // dhaba charpai / bench out front
            Box("Bench", b.transform, new Vector3(1.4f, 0.45f, fz - 1.9f), new Vector3(2.6f, 0.14f, 0.9f), M("Trunk"));
            Box("BenchLegA", b.transform, new Vector3(0.3f, 0.25f, fz - 1.9f), new Vector3(0.14f, 0.5f, 0.86f), M("Trunk"));
            Box("BenchLegB", b.transform, new Vector3(2.5f, 0.25f, fz - 1.9f), new Vector3(14f * 0.1f, 0.5f, 0.86f), M("Trunk"));
        }
        if (variant == 3)
        {
            // tea kettle / water drum
            Cyl("Drum", b.transform, new Vector3(-1.9f, 0.62f, fz - 1.3f), Vector3.zero, new Vector3(0.62f, 0.52f, 0.62f), M("PumpBlue"));
            Cyl("DrumLid", b.transform, new Vector3(-1.9f, 1.16f, fz - 1.3f), Vector3.zero, new Vector3(0.66f, 0.05f, 0.66f), M("PumpOrange"));
        }
    }

    static void BuildPetrolPump(Transform parent, Vector3 pos, float side)
    {
        var p = Obj("PetrolPump", parent, pos);
        p.transform.localRotation = Quaternion.Euler(0f, side * 26f, 0f);

        Box("Forecourt", p.transform, new Vector3(0f, 0.09f, 0f), new Vector3(15f, 0.18f, 13f), M("Stone"));
        // canopy
        Box("Canopy", p.transform, new Vector3(0f, 5.55f, 0f), new Vector3(12.4f, 0.55f, 8.6f), M("PumpBlue"));
        Box("CanopyBand", p.transform, new Vector3(0f, 5.18f, 0f), new Vector3(12.7f, 0.3f, 8.9f), M("PumpOrange"));
        Box("CanopyTop", p.transform, new Vector3(0f, 5.92f, 0f), new Vector3(12.8f, 0.2f, 9.0f), M("CarWhite"));
        Box("CanopyStripe", p.transform, new Vector3(0f, 5.56f, -4.34f), new Vector3(12.42f, 0.16f, 0.06f), M("CarWhite"));
        Label3D("HIGHWAY FUEL", p.transform, new Vector3(0f, 5.56f, -4.42f), Vector3.zero, 5.6f, C("#FFFFFF"), 11.5f);
        // pillars
        foreach (float px in new[] { -5.1f, 5.1f })
            foreach (float pz in new[] { -3.2f, 3.2f })
            {
                Box("Pillar", p.transform, new Vector3(px, 2.75f, pz), new Vector3(0.52f, 5.2f, 0.52f), M("CarWhite"));
                Box("PillarBase", p.transform, new Vector3(px, 0.45f, pz), new Vector3(0.78f, 0.9f, 0.78f), M("PumpOrange"));
            }
        // dispensing islands
        foreach (float px in new[] { -2.5f, 2.5f })
        {
            Box("Island", p.transform, new Vector3(px, 0.3f, 0f), new Vector3(1.0f, 0.4f, 3.4f), M("Stone"));
            Box("IslandTrim", p.transform, new Vector3(px, 0.52f, 0f), new Vector3(1.06f, 0.08f, 3.46f), M("PumpOrange"));
            for (int k = 0; k < 2; k++)
            {
                float pz = k == 0 ? -0.8f : 0.8f;
                Box("PumpBody", p.transform, new Vector3(px, 1.35f, pz), new Vector3(0.9f, 1.7f, 0.72f), M("PumpOrange"));
                Box("PumpPanel", p.transform, new Vector3(px, 1.55f, pz - 0.37f), new Vector3(0.62f, 0.5f, 0.06f), M("TrafficDark"));
                Box("PumpPanelBack", p.transform, new Vector3(px, 1.55f, pz + 0.37f), new Vector3(0.62f, 0.5f, 0.06f), M("TrafficDark"));
                Box("PumpTop", p.transform, new Vector3(px, 2.3f, pz), new Vector3(1.0f, 0.22f, 0.82f), M("CarWhite"));
                Cyl("Hose", p.transform, new Vector3(px + (px < 0 ? -0.55f : 0.55f), 1.15f, pz), new Vector3(0f, 0f, 12f), new Vector3(0.1f, 0.62f, 0.1f), M("TrafficDark"));
            }
        }
        // totem sign
        Cyl("TotemPole", p.transform, new Vector3(-5.4f, 3.0f, -5.6f), Vector3.zero, new Vector3(0.36f, 3.0f, 0.36f), M("PoleGrey"));
        Box("TotemBoard", p.transform, new Vector3(-5.4f, 7.2f, -5.6f), new Vector3(4.2f, 2.6f, 0.36f), M("PumpBlue"));
        Box("TotemBand", p.transform, new Vector3(-5.4f, 6.45f, -5.6f), new Vector3(4.3f, 0.45f, 0.4f), M("PumpOrange"));
        Box("TotemBandTop", p.transform, new Vector3(-5.4f, 7.95f, -5.6f), new Vector3(4.3f, 0.3f, 0.4f), M("PumpOrange"));
        Label3D("FUEL", p.transform, new Vector3(-5.4f, 7.35f, -5.83f), Vector3.zero, 6.2f, C("#FFD23F"), 6f);
        Label3D("PETROL  DIESEL", p.transform, new Vector3(-5.4f, 6.75f, -5.83f), Vector3.zero, 2.4f, C("#FFFFFF"), 6f);
        // price board
        Box("PriceBoard", p.transform, new Vector3(5.6f, 1.6f, -5.2f), new Vector3(2.4f, 2.0f, 0.2f), M("SignGreen"));
        Box("PriceLegL", p.transform, new Vector3(4.7f, 0.4f, -5.2f), new Vector3(0.14f, 0.8f, 0.14f), M("PoleGrey"));
        Box("PriceLegR", p.transform, new Vector3(6.5f, 0.4f, -5.2f), new Vector3(0.14f, 0.8f, 0.14f), M("PoleGrey"));
        Label3D("DIESEL", p.transform, new Vector3(5.6f, 2.0f, -5.32f), Vector3.zero, 2.0f, C("#FFFFFF"), 3f);
        Label3D("Rs 89.9", p.transform, new Vector3(5.6f, 1.35f, -5.32f), Vector3.zero, 2.4f, C("#FFD23F"), 3f);
    }

    static void BuildBackdrop(Transform parent)
    {
        // distant hills (z follows the truck)
        BuildHillRange(parent, new Vector3(-170f, 0f, 330f), "Hill", 150f, 62f, 90f);
        BuildHillRange(parent, new Vector3(175f, 0f, 345f), "HillFar", 170f, 70f, 95f);
        BuildHillRange(parent, new Vector3(-25f, 0f, 400f), "HillFar", 210f, 86f, 90f);
        BuildHillRange(parent, new Vector3(310f, 0f, 415f), "Hill", 180f, 74f, 100f);
        BuildHillRange(parent, new Vector3(-330f, 0f, 405f), "HillFar", 190f, 66f, 95f);

        // clouds
        var cloudSpecs = new (float x, float y, float z, float s)[]
        {
            (-120f, 78f, 330f, 1.25f), (70f, 92f, 380f, 1.5f), (190f, 70f, 320f, 1.05f),
            (-230f, 96f, 400f, 1.45f), (-10f, 104f, 430f, 1.3f), (130f, 84f, 360f, 0.95f), (-70f, 64f, 300f, 0.8f)
        };
        int ci = 0;
        foreach (var cs in cloudSpecs)
        {
            var c = Obj("Cloud_" + ci, parent, new Vector3(cs.x, cs.y, cs.z));
            float s = cs.s;
            Ball("C1", c.transform, new Vector3(0f, 0f, 0f), new Vector3(34f, 11f, 20f) * s, M("Cloud"), false);
            Ball("C2", c.transform, new Vector3(16f * s, 3f * s, 2f), new Vector3(24f, 10f, 16f) * s, M("Cloud"), false);
            Ball("C3", c.transform, new Vector3(-15f * s, 1.5f * s, -2f), new Vector3(22f, 8f, 15f) * s, M("Cloud"), false);
            Ball("C4", c.transform, new Vector3(4f * s, 6f * s, 3f), new Vector3(18f, 9f, 14f) * s, M("Cloud"), false);
            followers.Add(c.transform);
            ci++;
        }
    }

    static void BuildHillRange(Transform parent, Vector3 pos, string matName, float sx, float sy, float sz)
    {
        var h = Obj("Hills", parent, pos);
        Ball("Peak", h.transform, new Vector3(0f, 0f, 0f), new Vector3(sx, sy, sz), M(matName), false);
        Ball("Peak2", h.transform, new Vector3(sx * 0.55f, 0f, 6f), new Vector3(sx * 0.72f, sy * 0.82f, sz * 0.9f), M(matName), false);
        Ball("Peak3", h.transform, new Vector3(-sx * 0.58f, 0f, -4f), new Vector3(sx * 0.66f, sy * 0.68f, sz * 0.86f), M(matName), false);
        followers.Add(h.transform);
    }


    // ================================================================= world assembly
    static JuiceManager juiceMgr;
    static UIManager uiMgr;
    static TruckController truckRef;

    static void BuildWorld()
    {
        BuildEnvironment();

        var gameRoot = Obj("Game", null, Vector3.zero);
        var game = gameRoot.AddComponent<TruckGame>();
        var inputComp = gameRoot.AddComponent<GameInput>();
        inputComp.actionsAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/Input/TruckRushControls.inputactions");
        var audio = gameRoot.AddComponent<AudioManager>();
        juiceMgr = gameRoot.AddComponent<JuiceManager>();

        var truck = BuildTruck(gameRoot.transform, game, inputComp);
        truckRef = truck;

        var camGo = BuildCamera(gameRoot.transform, truck);
        mainCam = camGo.GetComponent<Camera>();

        var spawnRoot = Obj("Spawning", null, Vector3.zero);
        var pickups = BuildPickups(spawnRoot.transform);
        var trafficPool = BuildTrafficPool(spawnRoot.transform);

        var pickMgr = gameRoot.AddComponent<FuelPickupManager>();
        pickMgr.truck = truck;
        pickMgr.game = game;
        pickMgr.pool = pickups;
        pickMgr.laneCenters = Lanes;
        pickMgr.spawnAheadMin = 80f;
        pickMgr.spawnAheadMax = 150f;
        pickMgr.spawnIntervalMin = 1.5f;
        pickMgr.spawnIntervalMax = 2.3f;
        pickMgr.firstSpawnDelay = 1.2f;

        var trafficMgr = gameRoot.AddComponent<TrafficManager>();
        trafficMgr.truck = truck;
        trafficMgr.game = game;
        trafficMgr.pool = trafficPool;
        trafficMgr.laneCenters = Lanes;
        trafficMgr.spawnAheadMin = 85f;
        trafficMgr.spawnAheadMax = 200f;
        trafficMgr.baseActive = 8;
        trafficMgr.titleTraffic = 6;

        audio.truck = truck;
        audio.game = game;

        juiceMgr.cam = mainCam;
        juiceMgr.amberMaterial = M("FxAmber");
        juiceMgr.redMaterial = M("FxRed");
        juiceMgr.mintMaterial = M("FxMint");
        juiceMgr.blueMaterial = M("FxBlue");

        var scroll = Obj("EnvScroller", null, Vector3.zero).AddComponent<EnvironmentScroller>();
        scroll.truck = truck.transform;
        scroll.segmentLength = SegLen;
        scroll.segments = segRoots.ToArray();
        scroll.followers = followers.ToArray();
    }

    // ================================================================= hero truck
    static TruckController BuildTruck(Transform parent, TruckGame game, GameInput input)
    {
        var root = Obj("Truck", parent, new Vector3(-1.8f, 0f, 0f));
        var tc = root.AddComponent<TruckController>();
        tc.game = game;
        tc.input = input;
        tc.laneHalfWidth = 6.0f;
        tc.baseSpeed = 21f;
        tc.wheelRadius = 0.58f;

        var vis = Obj("Visual", root.transform, Vector3.zero);
        Transform V = vis.transform;

        // ---- chassis & underpinnings
        Box("Chassis", V, new Vector3(0f, 0.92f, -0.45f), new Vector3(1.5f, 0.28f, 8.0f), M("Chassis"));
        Box("RearAxle", V, new Vector3(0f, 0.72f, -3.3f), new Vector3(2.3f, 0.2f, 0.22f), M("Chassis"));
        Cyl("FuelTank", V, new Vector3(1.02f, 0.74f, -0.85f), new Vector3(90f, 0f, 0f), new Vector3(0.44f, 1.05f, 0.44f), M("Chrome"));
        Box("TankStrap", V, new Vector3(1.02f, 0.74f, -0.85f), new Vector3(0.5f, 0.5f, 0.12f), M("Chassis"));

        // ---- cab (front = +Z)
        Box("Cab", V, new Vector3(0f, 2.18f, 2.42f), new Vector3(2.5f, 2.06f, 2.25f), M("Cab"));
        Box("CabBand", V, new Vector3(0f, 1.38f, 2.42f), new Vector3(2.54f, 0.28f, 2.29f), M("CabTrim"));
        Box("CabRoof", V, new Vector3(0f, 3.3f, 2.42f), new Vector3(2.58f, 0.2f, 2.36f), M("CabTrim"));
        BoxR("Visor", V, new Vector3(0f, 3.34f, 3.62f), new Vector3(16f, 0f, 0f), new Vector3(2.5f, 0.1f, 0.55f), M("CabTrim"));
        Box("Nose", V, new Vector3(0f, 1.5f, 3.58f), new Vector3(2.34f, 0.88f, 0.42f), M("Cab"));
        Box("Bumper", V, new Vector3(0f, 0.98f, 3.82f), new Vector3(2.56f, 0.42f, 0.34f), M("Chrome"));
        Box("BumperStripe", V, new Vector3(0f, 0.98f, 4.0f), new Vector3(1.2f, 0.14f, 0.04f), M("CabTrim"));
        Box("Grille", V, new Vector3(0f, 1.62f, 3.8f), new Vector3(1.32f, 0.56f, 0.08f), M("TrafficDark"));
        for (int k = 0; k < 4; k++)
            Box("GrilleSlat" + k, V, new Vector3(0f, 1.44f + k * 0.12f, 3.84f), new Vector3(1.26f, 0.05f, 0.05f), M("Chrome"));
        Box("HeadlightL", V, new Vector3(-0.93f, 1.62f, 3.82f), new Vector3(0.36f, 0.3f, 0.1f), M("Headlight"), false);
        Box("HeadlightR", V, new Vector3(0.93f, 1.62f, 3.82f), new Vector3(0.36f, 0.3f, 0.1f), M("Headlight"), false);
        Box("IndicatorL", V, new Vector3(-1.06f, 1.3f, 3.84f), new Vector3(0.16f, 0.14f, 0.08f), M("PumpOrange"), false);
        Box("IndicatorR", V, new Vector3(1.06f, 1.3f, 3.84f), new Vector3(0.16f, 0.14f, 0.08f), M("PumpOrange"), false);

        // windshield + side glass
        Box("Windshield", V, new Vector3(0f, 2.7f, 3.57f), new Vector3(2.16f, 0.86f, 0.08f), M("Glass"));
        Box("WindshieldBar", V, new Vector3(0f, 2.7f, 3.61f), new Vector3(0.07f, 0.88f, 0.04f), M("Cab"));
        Box("WindowL", V, new Vector3(-1.255f, 2.7f, 2.72f), new Vector3(0.06f, 0.8f, 1.12f), M("Glass"));
        Box("WindowR", V, new Vector3(1.255f, 2.7f, 2.72f), new Vector3(0.06f, 0.8f, 1.12f), M("Glass"));
        Box("WindowFrameL", V, new Vector3(-1.25f, 2.7f, 3.35f), new Vector3(0.07f, 0.9f, 0.1f), M("CabTrim"));
        Box("WindowFrameR", V, new Vector3(1.25f, 2.7f, 3.35f), new Vector3(0.07f, 0.9f, 0.1f), M("CabTrim"));
        Box("HandleL", V, new Vector3(-1.27f, 2.02f, 2.9f), new Vector3(0.06f, 0.08f, 0.36f), M("Chrome"));
        Box("HandleR", V, new Vector3(1.27f, 2.02f, 2.9f), new Vector3(0.06f, 0.08f, 0.36f), M("Chrome"));
        // mirrors
        Box("MirrorArmL", V, new Vector3(-1.36f, 2.95f, 3.42f), new Vector3(0.22f, 0.06f, 0.06f), M("Chassis"));
        Box("MirrorArmR", V, new Vector3(1.36f, 2.95f, 3.42f), new Vector3(0.22f, 0.06f, 0.06f), M("Chassis"));
        Box("MirrorL", V, new Vector3(-1.5f, 2.86f, 3.44f), new Vector3(0.1f, 0.52f, 0.28f), M("Chrome"));
        Box("MirrorR", V, new Vector3(1.5f, 2.86f, 3.44f), new Vector3(0.1f, 0.52f, 0.28f), M("Chrome"));
        // roof clearance lights + horns
        for (int k = 0; k < 5; k++)
            Ball("RoofLamp" + k, V, new Vector3(-0.8f + k * 0.4f, 3.5f, 3.15f), new Vector3(0.2f, 0.16f, 0.2f), M("Headlight"), false);
        Cyl("HornTrumpetL", V, new Vector3(-0.5f, 3.52f, 2.2f), new Vector3(90f, 0f, 0f), new Vector3(0.16f, 0.42f, 0.16f), M("Chrome"));
        Cyl("HornTrumpetR", V, new Vector3(0.5f, 3.52f, 2.2f), new Vector3(90f, 0f, 0f), new Vector3(0.16f, 0.42f, 0.16f), M("Chrome"));

        // exhaust stack
        Cyl("ExhaustStack", V, new Vector3(-1.05f, 2.5f, 1.2f), Vector3.zero, new Vector3(0.18f, 1.65f, 0.18f), M("Chrome"));
        Cyl("ExhaustShield", V, new Vector3(-1.05f, 2.55f, 1.2f), Vector3.zero, new Vector3(0.24f, 0.75f, 0.24f), M("Chassis"));
        Cyl("ExhaustTip", V, new Vector3(-1.05f, 4.22f, 1.2f), Vector3.zero, new Vector3(0.24f, 0.12f, 0.24f), M("Chassis"));

        // ---- cargo body
        Box("CargoBody", V, new Vector3(0f, 2.3f, -1.52f), new Vector3(2.56f, 2.3f, 5.3f), M("CargoYellow"));
        Box("CargoSkirt", V, new Vector3(0f, 1.32f, -1.52f), new Vector3(2.64f, 0.46f, 5.38f), M("CargoGreen"));
        Box("CargoStripePink", V, new Vector3(0f, 1.7f, -1.52f), new Vector3(2.61f, 0.14f, 5.35f), M("CargoPink"));
        Box("CargoStripeCyan", V, new Vector3(0f, 3.04f, -1.52f), new Vector3(2.61f, 0.12f, 5.35f), M("CargoCyan"));
        foreach (float sx in new[] { -1f, 1f })
        {
            Box("CornerPostRear", V, new Vector3(sx * 1.3f, 2.3f, -4.19f), new Vector3(0.16f, 2.36f, 0.14f), M("CargoGreen"));
            Box("CornerPostFront", V, new Vector3(sx * 1.3f, 2.3f, 1.15f), new Vector3(0.16f, 2.36f, 0.14f), M("CargoGreen"));
            Box("SidePanelA", V, new Vector3(sx * 1.285f, 2.4f, -3.05f), new Vector3(0.04f, 1.2f, 1.5f), M("CargoGreen"));
            Box("SidePanelB", V, new Vector3(sx * 1.285f, 2.4f, -0.2f), new Vector3(0.04f, 1.2f, 1.5f), M("CargoGreen"));
            Box("SideArtA", V, new Vector3(sx * 1.305f, 2.4f, -3.05f), new Vector3(0.03f, 0.7f, 1.0f), M("CargoPink"));
            Box("SideArtB", V, new Vector3(sx * 1.305f, 2.4f, -0.2f), new Vector3(0.03f, 0.7f, 1.0f), M("CargoCyan"));
        }
        // rear face
        Box("RearPanel", V, new Vector3(0f, 2.35f, -4.19f), new Vector3(2.3f, 1.95f, 0.08f), M("CargoGreen"));
        Box("RearInnerL", V, new Vector3(-0.55f, 2.35f, -4.24f), new Vector3(0.95f, 1.6f, 0.06f), M("CargoYellow"));
        Box("RearInnerR", V, new Vector3(0.55f, 2.35f, -4.24f), new Vector3(0.95f, 1.6f, 0.06f), M("CargoYellow"));
        Ball("RearArtOuter", V, new Vector3(0f, 2.42f, -4.27f), new Vector3(1.2f, 1.2f, 0.12f), M("CargoPink"));
        Ball("RearArtInner", V, new Vector3(0f, 2.42f, -4.3f), new Vector3(0.7f, 0.7f, 0.1f), M("CargoCyan"));
        Ball("RearArtCore", V, new Vector3(0f, 2.42f, -4.33f), new Vector3(0.3f, 0.3f, 0.08f), M("CabTrim"));
        Box("RearLatch", V, new Vector3(0f, 1.62f, -4.3f), new Vector3(2.2f, 0.07f, 0.07f), M("Chrome"));
        Box("TailLightL", V, new Vector3(-1.08f, 1.28f, -4.24f), new Vector3(0.26f, 0.2f, 0.08f), M("Taillight"), false);
        Box("TailLightR", V, new Vector3(1.08f, 1.28f, -4.24f), new Vector3(0.26f, 0.2f, 0.08f), M("Taillight"), false);
        Box("RearBumper", V, new Vector3(0f, 0.95f, -4.66f), new Vector3(2.5f, 0.3f, 0.22f), M("Chrome"));
        Box("MudflapL", V, new Vector3(-1.08f, 0.62f, -4.5f), new Vector3(0.52f, 0.62f, 0.06f), M("Chassis"));
        Box("MudflapR", V, new Vector3(1.08f, 0.62f, -4.5f), new Vector3(0.52f, 0.62f, 0.06f), M("Chassis"));

        // ---- blue tarp over the load
        Cyl("TarpTop", V, new Vector3(0f, 3.6f, -1.52f), new Vector3(90f, 0f, 0f), new Vector3(2.68f, 2.72f, 0.86f), M("Tarp"));
        Box("TarpSkirt", V, new Vector3(0f, 3.42f, -1.52f), new Vector3(2.68f, 0.36f, 5.44f), M("Tarp"));
        Cyl("TarpRidge", V, new Vector3(0f, 3.95f, -1.52f), new Vector3(90f, 0f, 0f), new Vector3(1.7f, 2.55f, 0.3f), M("TarpLight"));
        for (int k = 0; k < 4; k++)
            Box("TarpStrap" + k, V, new Vector3(0f, 3.6f, -3.85f + k * 1.55f), new Vector3(2.73f, 0.9f, 0.14f), M("TarpStrap"));
        // rolled tarp ends
        Cyl("TarpRollFront", V, new Vector3(0f, 3.42f, 1.17f), new Vector3(0f, 0f, 90f), new Vector3(0.24f, 1.36f, 0.24f), M("TarpLight"));
        Cyl("TarpRollRear", V, new Vector3(0f, 3.42f, -4.19f), new Vector3(0f, 0f, 90f), new Vector3(0.24f, 1.36f, 0.24f), M("TarpLight"));

        tc.visual = V;

        // ---- wheels (kept outside the tilting visual root)
        var front = new List<Transform>();
        var rear = new List<Transform>();
        front.Add(BuildTruckWheel(root.transform, "Wheel_FL", new Vector3(-1.12f, 0.58f, 2.78f)));
        front.Add(BuildTruckWheel(root.transform, "Wheel_FR", new Vector3(1.12f, 0.58f, 2.78f)));
        foreach (float z in new[] { -2.72f, -3.86f })
        {
            rear.Add(BuildTruckWheel(root.transform, "Wheel_RL", new Vector3(-1.12f, 0.58f, z)));
            rear.Add(BuildTruckWheel(root.transform, "Wheel_RR", new Vector3(1.12f, 0.58f, z)));
        }
        tc.frontWheels = front.ToArray();
        tc.rearWheels = rear.ToArray();
        return tc;
    }

    static Transform BuildTruckWheel(Transform parent, string name, Vector3 pos)
    {
        var pivot = Obj(name, parent, pos);
        float r = 0.58f, w = 0.44f;
        Cyl("Tyre", pivot.transform, Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(r * 2f, w * 0.5f, r * 2f), M("Tyre"));
        Cyl("Hub", pivot.transform, Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(r * 1.16f, w * 0.5f * 1.04f, r * 1.16f), M("Hub"));
        Cyl("HubCap", pivot.transform, Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(r * 0.42f, w * 0.5f * 1.1f, r * 0.42f), M("Chassis"));
        foreach (float s in new[] { -1f, 1f })
            foreach (float d in new[] { -1f, 1f })
                Box("Lug", pivot.transform, new Vector3(s * (w * 0.5f * 1.08f), 0f, d * r * 0.62f), new Vector3(0.04f, 0.12f, 0.12f), M("Chassis"));
        return pivot.transform;
    }

    static GameObject BuildCamera(Transform parent, TruckController truck)
    {
        var camGo = Obj("Main Camera", parent, new Vector3(-2.5f, 5.3f, -10.8f));
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.fieldOfView = 60f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 700f;
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.allowHDR = true;
        camGo.AddComponent<AudioListener>();
        var rig = camGo.AddComponent<CameraRig>();
        rig.cam = cam;
        rig.target = truck.transform;
        rig.truck = truck;
        rig.offset = new Vector3(-2.5f, 5.3f, -10.8f);
        rig.lookOffset = new Vector3(2.2f, 1.7f, 6.5f);
        rig.lateralFollow = 0.45f;
        rig.baseFov = 60f;
        rig.speedFovAdd = 4f;
        rig.boostFovAdd = 7f;
        camGo.transform.position = rig.offset;
        camGo.transform.rotation = Quaternion.LookRotation(new Vector3(2.2f, 1.7f, 6.5f) - rig.offset, Vector3.up);
        return camGo;
    }

    // ================================================================= fuel / time pickups
    static FuelPickup[] BuildPickups(Transform parent)
    {
        var list = new List<FuelPickup>();
        for (int i = 0; i < 6; i++)
        {
            var root = Obj("FuelPickup_" + i, parent, new Vector3(Lanes[i % Lanes.Length], 1.15f, 60f + i * 20f));
            var fp = root.AddComponent<FuelPickup>();
            var vis = Obj("Visual", root.transform, Vector3.zero);
            Transform v = vis.transform;
            Box("Body", v, Vector3.zero, new Vector3(0.82f, 0.92f, 0.46f), M("PickupBody"));
            Box("Band", v, new Vector3(0f, 0.02f, 0f), new Vector3(0.86f, 0.24f, 0.5f), M("PickupBand"));
            Box("Cap", v, new Vector3(0.24f, 0.56f, 0f), new Vector3(0.22f, 0.18f, 0.22f), M("PickupCap"));
            Box("Handle", v, new Vector3(-0.12f, 0.55f, 0f), new Vector3(0.42f, 0.1f, 0.14f), M("PickupCap"));
            foreach (float z in new[] { -0.24f, 0.24f })
            {
                Box("PlusV", v, new Vector3(0f, 0.02f, z), new Vector3(0.16f, 0.52f, 0.05f), M("PickupBand"));
                Box("PlusH", v, new Vector3(0f, 0.02f, z), new Vector3(0.52f, 0.16f, 0.05f), M("PickupBand"));
            }
            Cyl("Beacon", v, new Vector3(0f, -0.94f, 0f), Vector3.zero, new Vector3(1.9f, 0.02f, 1.9f), M("PickupBand"), false);
            fp.visual = v;
            root.SetActive(false);
            list.Add(fp);
        }
        return list.ToArray();
    }


    // ================================================================= traffic pool
    static void StaticWheel(Transform parent, float x, float z, float r, float w)
    {
        Cyl("Wheel", parent, new Vector3(x, r, z), new Vector3(0f, 0f, 90f), new Vector3(r * 2f, w * 0.5f, r * 2f), M("Tyre"));
        Cyl("WheelHub", parent, new Vector3(x, r, z), new Vector3(0f, 0f, 90f), new Vector3(r * 1.05f, w * 0.5f * 1.05f, r * 1.05f), M("Hub"));
    }

    static TrafficVehicle FinishVehicle(GameObject root, Transform visual, string kind, float halfW, float halfL, float sMin, float sMax, int weight)
    {
        var tv = root.AddComponent<TrafficVehicle>();
        tv.kind = kind;
        tv.halfWidth = halfW;
        tv.halfLength = halfL;
        tv.speedMin = sMin;
        tv.speedMax = sMax;
        tv.laneWeight = weight;
        tv.visual = visual;
        root.SetActive(false);
        return tv;
    }

    static TrafficVehicle BuildCar(Transform parent, string name, string bodyMat)
    {
        var root = Obj(name, parent, Vector3.zero);
        var vis = Obj("Visual", root.transform, Vector3.zero);
        Transform v = vis.transform;
        Material body = M(bodyMat);
        Box("Body", v, new Vector3(0f, 0.64f, 0f), new Vector3(1.78f, 0.56f, 4.0f), body);
        Box("Skirt", v, new Vector3(0f, 0.36f, 0f), new Vector3(1.82f, 0.2f, 4.04f), M("TrafficDark"));
        Box("Cabin", v, new Vector3(0f, 1.08f, -0.18f), new Vector3(1.6f, 0.5f, 2.05f), body);
        BoxR("Windshield", v, new Vector3(0f, 1.12f, 0.93f), new Vector3(-30f, 0f, 0f), new Vector3(1.5f, 0.06f, 0.68f), M("Glass"));
        BoxR("RearGlass", v, new Vector3(0f, 1.12f, -1.28f), new Vector3(30f, 0f, 0f), new Vector3(1.5f, 0.06f, 0.6f), M("Glass"));
        Box("SideGlassL", v, new Vector3(-0.805f, 1.12f, -0.18f), new Vector3(0.04f, 0.32f, 1.6f), M("Glass"));
        Box("SideGlassR", v, new Vector3(0.805f, 1.12f, -0.18f), new Vector3(0.04f, 0.32f, 1.6f), M("Glass"));
        Box("BumperF", v, new Vector3(0f, 0.42f, 2.02f), new Vector3(1.82f, 0.18f, 0.12f), M("TrafficDark"));
        Box("BumperR", v, new Vector3(0f, 0.42f, -2.02f), new Vector3(1.82f, 0.18f, 0.12f), M("TrafficDark"));
        Box("HeadlightL", v, new Vector3(-0.6f, 0.68f, 2.0f), new Vector3(0.36f, 0.17f, 0.08f), M("Headlight"), false);
        Box("HeadlightR", v, new Vector3(0.6f, 0.68f, 2.0f), new Vector3(0.36f, 0.17f, 0.08f), M("Headlight"), false);
        Box("TailL", v, new Vector3(-0.6f, 0.7f, -2.0f), new Vector3(0.36f, 0.16f, 0.08f), M("Taillight"), false);
        Box("TailR", v, new Vector3(0.6f, 0.7f, -2.0f), new Vector3(0.36f, 0.16f, 0.08f), M("Taillight"), false);
        Box("Plate", v, new Vector3(0f, 0.66f, -2.03f), new Vector3(0.56f, 0.16f, 0.04f), M("CarWhite"));
        foreach (float x in new[] { -0.84f, 0.84f })
            foreach (float z in new[] { 1.28f, -1.3f })
                StaticWheel(v, x, z, 0.33f, 0.24f);
        return FinishVehicle(root, v, "Car", 0.95f, 2.1f, 11f, 17.5f, 4);
    }

    static TrafficVehicle BuildAuto(Transform parent, string name, string bodyMat)
    {
        var root = Obj(name, parent, Vector3.zero);
        var vis = Obj("Visual", root.transform, Vector3.zero);
        Transform v = vis.transform;
        Material body = M(bodyMat);
        Box("Body", v, new Vector3(0f, 0.78f, -0.05f), new Vector3(1.32f, 0.95f, 2.05f), body);
        Box("Nose", v, new Vector3(0f, 0.7f, 1.05f), new Vector3(0.98f, 0.78f, 0.52f), body);
        Box("Floor", v, new Vector3(0f, 0.3f, 0f), new Vector3(1.2f, 0.16f, 2.2f), M("TrafficDark"));
        Box("Canopy", v, new Vector3(0f, 1.44f, -0.1f), new Vector3(1.44f, 0.3f, 2.02f), M("AutoGreen"));
        Box("CanopyTop", v, new Vector3(0f, 1.64f, -0.1f), new Vector3(1.3f, 0.1f, 1.86f), M("AutoYellow"));
        Box("RearPanel", v, new Vector3(0f, 1.1f, -1.09f), new Vector3(1.3f, 0.82f, 0.1f), M("AutoGreen"));
        Box("RearPanelArt", v, new Vector3(0f, 1.12f, -1.14f), new Vector3(0.72f, 0.4f, 0.05f), M("AutoYellow"));
        BoxR("Windshield", v, new Vector3(0f, 1.18f, 0.76f), new Vector3(-20f, 0f, 0f), new Vector3(1.12f, 0.5f, 0.07f), M("Glass"));
        Box("SidePostL", v, new Vector3(-0.68f, 1.1f, 0.45f), new Vector3(0.06f, 0.62f, 0.08f), M("TrafficDark"));
        Box("SidePostR", v, new Vector3(0.68f, 1.1f, 0.45f), new Vector3(0.06f, 0.62f, 0.08f), M("TrafficDark"));
        Ball("Headlight", v, new Vector3(0f, 0.94f, 1.32f), new Vector3(0.26f, 0.26f, 0.14f), M("Headlight"), false);
        Box("TailL", v, new Vector3(-0.46f, 0.72f, -1.12f), new Vector3(0.2f, 0.14f, 0.08f), M("Taillight"), false);
        Box("TailR", v, new Vector3(0.46f, 0.72f, -1.12f), new Vector3(0.2f, 0.14f, 0.08f), M("Taillight"), false);
        StaticWheel(v, 0f, 1.08f, 0.3f, 0.2f);
        StaticWheel(v, -0.6f, -0.74f, 0.3f, 0.22f);
        StaticWheel(v, 0.6f, -0.74f, 0.3f, 0.22f);
        return FinishVehicle(root, v, "Auto", 0.74f, 1.35f, 7f, 11f, 3);
    }

    static TrafficVehicle BuildBus(Transform parent, string name, string bodyMat)
    {
        var root = Obj(name, parent, Vector3.zero);
        var vis = Obj("Visual", root.transform, Vector3.zero);
        Transform v = vis.transform;
        Material body = M(bodyMat);
        Box("Body", v, new Vector3(0f, 1.74f, 0f), new Vector3(2.5f, 2.35f, 9.2f), body);
        Box("Roof", v, new Vector3(0f, 3.02f, 0f), new Vector3(2.36f, 0.24f, 9.0f), M("CarWhite"));
        Box("Luggage", v, new Vector3(0f, 3.3f, -1.2f), new Vector3(1.8f, 0.32f, 3.2f), M("TrafficDark"));
        Box("Stripe", v, new Vector3(0f, 1.12f, 0f), new Vector3(2.54f, 0.34f, 9.24f), M("CarYellow"));
        Box("Skirt", v, new Vector3(0f, 0.46f, 0f), new Vector3(2.54f, 0.3f, 9.24f), M("TrafficDark"));
        Box("WindowsL", v, new Vector3(-1.255f, 2.32f, 0.2f), new Vector3(0.04f, 0.76f, 7.8f), M("Glass"));
        Box("WindowsR", v, new Vector3(1.255f, 2.32f, 0.2f), new Vector3(0.04f, 0.76f, 7.8f), M("Glass"));
        Box("Windshield", v, new Vector3(0f, 2.3f, 4.61f), new Vector3(2.2f, 0.9f, 0.08f), M("Glass"));
        Box("WindshieldSplit", v, new Vector3(0f, 2.3f, 4.64f), new Vector3(0.08f, 0.92f, 0.05f), body);
        Box("RearGlass", v, new Vector3(0f, 2.4f, -4.61f), new Vector3(1.9f, 0.7f, 0.08f), M("Glass"));
        Box("BumperF", v, new Vector3(0f, 0.62f, 4.66f), new Vector3(2.5f, 0.34f, 0.2f), M("Chrome"));
        Box("BumperR", v, new Vector3(0f, 0.62f, -4.66f), new Vector3(2.5f, 0.34f, 0.2f), M("Chrome"));
        Box("HeadlightL", v, new Vector3(-0.86f, 0.98f, 4.62f), new Vector3(0.36f, 0.22f, 0.08f), M("Headlight"), false);
        Box("HeadlightR", v, new Vector3(0.86f, 0.98f, 4.62f), new Vector3(0.36f, 0.22f, 0.08f), M("Headlight"), false);
        Box("TailL", v, new Vector3(-0.92f, 1.05f, -4.62f), new Vector3(0.3f, 0.34f, 0.08f), M("Taillight"), false);
        Box("TailR", v, new Vector3(0.92f, 1.05f, -4.62f), new Vector3(0.3f, 0.34f, 0.08f), M("Taillight"), false);
        Box("Door", v, new Vector3(1.27f, 1.6f, 3.4f), new Vector3(0.04f, 1.8f, 0.9f), M("TrafficDark"));
        foreach (float x in new[] { -1.1f, 1.1f })
            foreach (float z in new[] { 2.9f, -2.7f })
                StaticWheel(v, x, z, 0.5f, 0.32f);
        return FinishVehicle(root, v, "Bus", 1.3f, 4.65f, 9f, 13f, 1);
    }

    static TrafficVehicle BuildLorry(Transform parent, string name, string cabMat, string cargoMat, string tarpMat)
    {
        var root = Obj(name, parent, Vector3.zero);
        var vis = Obj("Visual", root.transform, Vector3.zero);
        Transform v = vis.transform;
        Box("Cab", v, new Vector3(0f, 1.5f, 2.1f), new Vector3(2.1f, 1.7f, 1.6f), M(cabMat));
        Box("CabRoof", v, new Vector3(0f, 2.42f, 2.1f), new Vector3(2.16f, 0.16f, 1.66f), M("CabTrim"));
        Box("Windshield", v, new Vector3(0f, 1.9f, 2.92f), new Vector3(1.8f, 0.66f, 0.06f), M("Glass"));
        Box("Grille", v, new Vector3(0f, 1.15f, 2.91f), new Vector3(1.2f, 0.4f, 0.06f), M("TrafficDark"));
        Box("Bumper", v, new Vector3(0f, 0.7f, 2.95f), new Vector3(2.2f, 0.32f, 0.2f), M("Chrome"));
        Box("HeadlightL", v, new Vector3(-0.72f, 1.0f, 2.93f), new Vector3(0.32f, 0.2f, 0.08f), M("Headlight"), false);
        Box("HeadlightR", v, new Vector3(0.72f, 1.0f, 2.93f), new Vector3(0.32f, 0.2f, 0.08f), M("Headlight"), false);
        Box("WheelGuardL", v, new Vector3(-0.96f, 0.88f, 2.1f), new Vector3(0.34f, 0.14f, 1.3f), M("TrafficDark"));
        Box("WheelGuardR", v, new Vector3(0.96f, 0.88f, 2.1f), new Vector3(0.34f, 0.14f, 1.3f), M("TrafficDark"));
        Box("Chassis", v, new Vector3(0f, 0.78f, -0.2f), new Vector3(1.4f, 0.24f, 6.2f), M("TrafficDark"));
        Box("Cargo", v, new Vector3(0f, 1.98f, -1.0f), new Vector3(2.24f, 2.0f, 4.5f), M(cargoMat));
        Box("CargoBand", v, new Vector3(0f, 1.05f, -1.0f), new Vector3(2.3f, 0.28f, 4.56f), M("TrafficDark"));
        Box("CargoStripe", v, new Vector3(0f, 2.25f, -1.0f), new Vector3(2.28f, 0.18f, 4.54f), M("CabTrim"));
        Box("CargoTarp", v, new Vector3(0f, 3.12f, -1.0f), new Vector3(2.32f, 0.34f, 4.62f), M(tarpMat));
        Box("CargoTarpRidge", v, new Vector3(0f, 3.34f, -1.0f), new Vector3(1.7f, 0.16f, 4.5f), M(tarpMat));
        Box("TailL", v, new Vector3(-0.85f, 1.12f, -3.27f), new Vector3(0.26f, 0.2f, 0.08f), M("Taillight"), false);
        Box("TailR", v, new Vector3(0.85f, 1.12f, -3.27f), new Vector3(0.26f, 0.2f, 0.08f), M("Taillight"), false);
        Box("BumperR", v, new Vector3(0f, 0.72f, -3.3f), new Vector3(2.2f, 0.26f, 0.16f), M("Chrome"));
        foreach (float x in new[] { -0.96f, 0.96f })
        {
            StaticWheel(v, x, 2.1f, 0.46f, 0.3f);
            StaticWheel(v, x, -1.45f, 0.46f, 0.3f);
            StaticWheel(v, x, -2.55f, 0.46f, 0.3f);
        }
        return FinishVehicle(root, v, "Lorry", 1.15f, 3.3f, 8.5f, 12.5f, 2);
    }

    static TrafficVehicle[] BuildTrafficPool(Transform parent)
    {
        var root = Obj("TrafficPool", parent, Vector3.zero);
        var list = new List<TrafficVehicle>();
        string[] carCols = { "CarWhite", "CarRed", "CarBlue", "CarSilver", "CarRed", "CarWhite", "CarYellow", "CarBlue", "CarSilver" };
        for (int i = 0; i < carCols.Length; i++)
            list.Add(BuildCar(root.transform, "Car_" + i, carCols[i]));
        for (int i = 0; i < 5; i++)
            list.Add(BuildAuto(root.transform, "Auto_" + i, i % 2 == 0 ? "AutoYellow" : "AutoGreen"));
        for (int i = 0; i < 3; i++)
            list.Add(BuildBus(root.transform, "Bus_" + i, i % 2 == 0 ? "BusRed" : "BusBlue"));
        list.Add(BuildLorry(root.transform, "Lorry_0", "Cab", "CargoYellow", "Tarp"));
        list.Add(BuildLorry(root.transform, "Lorry_1", "CarBlue", "CarWhite", "TarpLight"));
        list.Add(BuildLorry(root.transform, "Lorry_2", "CarRed", "WallCream", "AutoGreen"));
        list.Add(BuildLorry(root.transform, "Lorry_3", "CarYellow", "CargoGreen", "Tarp"));
        list.Add(BuildLorry(root.transform, "Lorry_4", "CarWhite", "CargoPink", "TarpLight"));
        return list.ToArray();
    }


    // ================================================================= UI helpers
    static readonly Vector2 AnchTL = new Vector2(0f, 1f), AnchTC = new Vector2(0.5f, 1f), AnchTR = new Vector2(1f, 1f);
    static readonly Vector2 AnchBL = new Vector2(0f, 0f), AnchBC = new Vector2(0.5f, 0f), AnchBR = new Vector2(1f, 0f), AnchMC = new Vector2(0.5f, 0.5f);

    static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    static Image Img(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Sprite sp, Color col, bool raycast = false, bool sliced = false)
    {
        var rt = Rect(name, parent, anchor, pivot, pos, size);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sp;
        img.color = col;
        img.raycastTarget = raycast;
        if (sliced) img.type = Image.Type.Sliced;
        return img;
    }

    static Image ImgStretch(string name, Transform parent, Sprite sp, Color col, bool raycast = false)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        var img = go.AddComponent<Image>();
        img.sprite = sp;
        img.color = col;
        img.raycastTarget = raycast;
        return img;
    }

    static TextMeshProUGUI Txt(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, string text, float fontSize, Color col,
        TextAlignmentOptions align = TextAlignmentOptions.Center, FontStyles style = FontStyles.Bold)
    {
        var rt = Rect(name, parent, anchor, pivot, pos, size);
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = fontSize;
        t.color = col;
        t.alignment = align;
        t.fontStyle = style;
        t.raycastTarget = false;
        t.richText = true;
        return t;
    }

    static void Outline(TextMeshProUGUI t, Color c, float width)
    {
        t.outlineWidth = width;
        t.outlineColor = c;
    }

    static Button MakeButton(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, string label, Color bg, Color fg, float fontSize, out TextMeshProUGUI labelTxt, Sprite sp = null)
    {
        bool sliced = sp == null || sp == spRound;
        var img = Img(name, parent, anchor, pivot, pos, size, sp ?? spRound, bg, true, sliced);
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        var cb = b.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1f, 0.96f, 0.9f, 1f);
        cb.selectedColor = Color.white;
        cb.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
        cb.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.6f);
        cb.fadeDuration = 0.08f;
        cb.colorMultiplier = 1f;
        b.colors = cb;
        labelTxt = Txt("Label", img.transform, AnchMC, AnchMC, Vector2.zero, size, label, fontSize, fg, TextAlignmentOptions.Center);
        return b;
    }

    static Button RoundButton(string name, Transform parent, Vector2 anchor, Vector2 pos, float diameter, Color bg, out Image bgImg)
    {
        bgImg = Img(name, parent, anchor, AnchMC, pos, new Vector2(diameter, diameter), spCircle, bg, true);
        var ring = Img("Ring", bgImg.transform, AnchMC, AnchMC, Vector2.zero, new Vector2(diameter, diameter), spRing, A(C("#FFF8E7"), 0.28f));
        ring.raycastTarget = false;
        var b = bgImg.gameObject.AddComponent<Button>();
        b.targetGraphic = bgImg;
        var cb = b.colors;
        cb.normalColor = Color.white; cb.highlightedColor = new Color(1f, 0.95f, 0.88f, 1f); cb.selectedColor = Color.white;
        cb.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f); cb.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.6f); cb.fadeDuration = 0.08f;
        b.colors = cb;
        return b;
    }

    static CanvasGroup Group(string name, Transform parent)
    {
        var rt = Rect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        var cg = rt.gameObject.AddComponent<CanvasGroup>();
        cg.alpha = 1f;
        cg.interactable = true;
        cg.blocksRaycasts = true;
        return cg;
    }

    static TextMeshProUGUI ButtonLabel(Button b, string text, float fontSize, Color fg, Vector2 pos, Vector2 size)
    {
        return Txt("Label", b.transform, AnchMC, AnchMC, pos, size, text, fontSize, fg, TextAlignmentOptions.Center);
    }

    // ================================================================= UI assembly
    static void BuildUI()
    {
        var canvasGo = new GameObject("Canvas", typeof(RectTransform));
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();
        Transform root = canvasGo.transform;

        var esGo = new GameObject("EventSystem");
        esGo.transform.SetParent(canvasGo.transform.parent, false);
        esGo.AddComponent<EventSystem>();
        var module = esGo.AddComponent<InputSystemUIInputModule>();
        module.AssignDefaultActions();

        var safe = (RectTransform)Rect("Safe", root, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero).transform;
        safe.anchorMin = Vector2.zero; safe.anchorMax = Vector2.one; safe.offsetMin = Vector2.zero; safe.offsetMax = Vector2.zero;
        safe.gameObject.AddComponent<SafeAreaFitter>();

        var ui = canvasGo.AddComponent<UIManager>();
        uiMgr = ui;

        BuildHud(safe, ui);
        BuildTitle(safe, ui);
        BuildPause(safe, ui);
        ui.fadeOverlay = ImgStretch("FadeOverlay", safe, spSquare, A(C("#0D1322"), 0f), false);
        BuildEnded(safe, ui);
        BuildSettings(safe, ui);

        // floating world-anchored text layer (above everything)
        var floatLayer = (RectTransform)Rect("FloatTextLayer", root, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero).transform;
        floatLayer.anchorMin = Vector2.zero; floatLayer.anchorMax = Vector2.one; floatLayer.offsetMin = Vector2.zero; floatLayer.offsetMax = Vector2.zero;
        if (juiceMgr != null)
        {
            juiceMgr.floatTextLayer = floatLayer;
            juiceMgr.floatFont = font;
        }
    }

    // ----------------------------------------------------------------- HUD
    static void BuildHud(Transform safe, UIManager ui)
    {
        var hud = Group("HUD", safe);
        ui.hudGroup = hud;
        Transform H = hud.transform;

        // full-screen red crash flash (behind HUD elements)
        ui.penaltyFlash = ImgStretch("PenaltyFlash", H, spSquare, new Color(1f, 0.2f, 0.3f, 0f), false);

        // ---- top-left: pause button + speedometer
        Image pauseBg;
        ui.pauseButton = RoundButton("PauseButton", H, AnchTL, new Vector2(92f, -92f), 104f, A(C("#0D1322"), 0.78f), out pauseBg);
        var bar1 = Img("Bar1", pauseBg.transform, AnchMC, AnchMC, new Vector2(-13f, 0f), new Vector2(11f, 40f), spSquare, C("#FFF8E7"));
        var bar2 = Img("Bar2", pauseBg.transform, AnchMC, AnchMC, new Vector2(13f, 0f), new Vector2(11f, 40f), spSquare, C("#FFF8E7"));
        bar1.raycastTarget = false; bar2.raycastTarget = false;

        var speedo = Img("Speedometer", H, AnchTL, AnchMC, new Vector2(276f, -98f), new Vector2(184f, 184f), spCircle, A(C("#0D1322"), 0.72f));
        var speedoRing = Img("Ring", speedo.transform, AnchMC, AnchMC, Vector2.zero, new Vector2(196f, 196f), spRing, A(C("#FFF8E7"), 0.35f));
        speedoRing.raycastTarget = false;
        // speed arc ticks
        for (int k = 0; k < 9; k++)
        {
            // Angle is measured counter-clockwise from 12 o'clock (same convention as the needle's Z rotation).
            float ang = Mathf.Lerp(128f, -128f, k / 8f) * Mathf.Deg2Rad;
            var tick = Img("Tick" + k, speedo.transform, AnchMC, AnchMC, new Vector2(-Mathf.Sin(ang) * 76f, Mathf.Cos(ang) * 76f), new Vector2(5f, 12f), spSquare, A(C("#FFF8E7"), k >= 7 ? 0.9f : 0.45f));
            tick.rectTransform.localRotation = Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg);
            tick.color = k >= 7 ? C("#FF4D6A") : A(C("#FFF8E7"), 0.45f);
        }
        var needle = Rect("Needle", speedo.transform, AnchMC, AnchMC, new Vector2(0f, 14f), Vector2.zero);
        var blade = Img("Blade", needle, AnchMC, new Vector2(0.5f, 0.12f), Vector2.zero, new Vector2(7f, 70f), spSquare, C("#FFD23F"));
        blade.raycastTarget = false;
        ui.speedNeedle = needle;
        ui.speedText = Txt("SpeedText", speedo.transform, AnchMC, AnchMC, new Vector2(0f, -18f), new Vector2(170f, 78f), "0", 60f, C("#FFF8E7"));
        ui.speedText.text = "0";
        Txt("Kmh", speedo.transform, AnchMC, AnchMC, new Vector2(0f, -58f), new Vector2(120f, 30f), "km/h", 22f, C("#22E0B0"));

        // ---- top-centre: TIME chip + countdown bar
        var timerChip = Img("TimerChip", H, AnchTC, AnchMC, new Vector2(0f, -64f), new Vector2(440f, 100f), spRound, A(C("#0D1322"), 0.84f), false, true);
        var timerDot = Img("Dot", timerChip.transform, AnchMC, AnchMC, new Vector2(-184f, 6f), new Vector2(22f, 22f), spCircle, C("#FFD23F"));
        timerDot.raycastTarget = false;
        ui.timerText = Txt("TimerText", timerChip.transform, AnchMC, AnchMC, new Vector2(14f, 6f), new Vector2(390f, 60f), "TIME 00:45", 50f, C("#FFD23F"));
        var timerBarBg = Img("TimerBarBg", timerChip.transform, AnchMC, AnchMC, new Vector2(0f, -32f), new Vector2(370f, 10f), spSquare, A(C("#FFF8E7"), 0.18f));
        timerBarBg.raycastTarget = false;
        ui.timerFill = Img("TimerFill", timerBarBg.transform, AnchMC, AnchMC, Vector2.zero, new Vector2(370f, 10f), spSquare, C("#22E0B0"));
        ui.timerFill.type = Image.Type.Filled;
        ui.timerFill.fillMethod = Image.FillMethod.Horizontal;
        ui.timerFill.fillOrigin = 0;
        ui.timerFill.fillAmount = 1f;
        ui.timerFill.raycastTarget = false;

        // ---- route progress chip under the timer
        var routeChip = Img("RouteChip", H, AnchTC, AnchMC, new Vector2(0f, -158f), new Vector2(520f, 78f), spRound, A(C("#0D1322"), 0.62f), false, true);
        var badge = Img("StopBadge", routeChip.transform, AnchMC, AnchMC, new Vector2(-190f, 2f), new Vector2(112f, 46f), spRound, C("#FFD23F"), false, true);
        ui.stopChipText = Txt("StopText", badge.transform, AnchMC, AnchMC, Vector2.zero, new Vector2(112f, 46f), "STOP 1", 26f, C("#0D1322"));
        ui.routeText = Txt("RouteText", routeChip.transform, AnchMC, AnchMC, new Vector2(38f, 12f), new Vector2(350f, 36f), "0 m / 1,200 m", 28f, C("#FFF8E7"));
        var routeBarBg = Img("RouteBarBg", routeChip.transform, AnchMC, AnchMC, new Vector2(38f, -20f), new Vector2(350f, 10f), spSquare, A(C("#FFF8E7"), 0.18f));
        routeBarBg.raycastTarget = false;
        ui.routeFill = Img("RouteFill", routeBarBg.transform, AnchMC, AnchMC, Vector2.zero, new Vector2(350f, 10f), spSquare, C("#22E0B0"));
        ui.routeFill.type = Image.Type.Filled;
        ui.routeFill.fillMethod = Image.FillMethod.Horizontal;
        ui.routeFill.fillOrigin = 0;
        ui.routeFill.fillAmount = 0f;
        ui.routeFill.raycastTarget = false;

        // ---- top-right: settings gear
        Image gearBg;
        ui.hudSettingsButton = RoundButton("HudSettingsButton", H, AnchTR, new Vector2(-92f, -92f), 104f, A(C("#0D1322"), 0.78f), out gearBg);
        var gearIcon = Img("Gear", gearBg.transform, AnchMC, AnchMC, Vector2.zero, new Vector2(60f, 60f), spGear, C("#FFF8E7"));
        gearIcon.raycastTarget = false;

        // ---- touch driving controls
        var touch = Group("TouchControls", H);
        ui.touchControlsGroup = touch;
        Transform T = touch.transform;

        // steering pad (bottom-left)
        var steerZone = Img("SteerZone", T, AnchBL, AnchMC, new Vector2(268f, 236f), new Vector2(500f, 470f), spCircle, new Color(0f, 0f, 0f, 0f), true);
        var padDisc = Img("PadDisc", steerZone.transform, AnchMC, AnchMC, new Vector2(0f, 12f), new Vector2(300f, 300f), spCircle, A(C("#0D1322"), 0.38f));
        padDisc.raycastTarget = false;
        var wheel = (RectTransform)Rect("Wheel", steerZone.transform, AnchMC, AnchMC, new Vector2(0f, 12f), new Vector2(310f, 310f)).transform;
        var wheelImg = Img("WheelIcon", wheel, AnchMC, AnchMC, Vector2.zero, new Vector2(310f, 310f), spWheel, A(C("#FFF8E7"), 0.94f));
        wheelImg.raycastTarget = false;
        var wheelTrim = Img("WheelTrim", steerZone.transform, AnchMC, AnchMC, new Vector2(0f, 12f), new Vector2(310f, 310f), spRing, A(C("#FFD23F"), 0.55f));
        wheelTrim.raycastTarget = false;
        Txt("SteerLabel", steerZone.transform, AnchMC, AnchMC, new Vector2(0f, -184f), new Vector2(300f, 40f), "DRAG TO STEER", 26f, A(C("#FFF8E7"), 0.85f));
        var ts = steerZone.gameObject.AddComponent<TouchSteer>();
        ts.wheel = wheel;
        ts.maxDragScreenFraction = 0.11f;
        ts.maxWheelAngle = 120f;
        ts.deadZone = 0.05f;
        ui.touchSteer = ts;

        // BOOST pedal (bottom-right)
        ui.boostBackground = Img("BoostButton", T, AnchBR, AnchMC, new Vector2(-146f, 152f), new Vector2(196f, 196f), spCircle, new Color(0.92f, 0.42f, 0.10f, 0.94f), true);
        var boostRing = Img("Ring", ui.boostBackground.transform, AnchMC, AnchMC, Vector2.zero, new Vector2(208f, 208f), spRing, A(C("#FFF8E7"), 0.55f));
        boostRing.raycastTarget = false;
        Txt("BoostLabel", ui.boostBackground.transform, AnchMC, AnchMC, new Vector2(0f, 8f), new Vector2(190f, 60f), "BOOST", 42f, C("#FFF8E7"));
        Txt("HoldLabel", ui.boostBackground.transform, AnchMC, AnchMC, new Vector2(0f, -38f), new Vector2(160f, 30f), "HOLD", 20f, A(C("#FFF8E7"), 0.85f));
        ui.boostButton = ui.boostBackground.gameObject.AddComponent<HoldButton>();

        // HORN button
        Image hornBg;
        ui.hornButton = RoundButton("HornButton", T, AnchBR, new Vector2(-334f, 118f), 124f, A(C("#0D1322"), 0.78f), out hornBg);
        ButtonLabel(ui.hornButton, "HORN", 30f, C("#FFF8E7"), Vector2.zero, new Vector2(120f, 50f));

        // small round HUD buttons bottom-centre: RESET + SOUND
        Image resetBg;
        ui.hudRestartButton = RoundButton("HudRestartButton", T, AnchBC, new Vector2(150f, 84f), 92f, A(C("#0D1322"), 0.72f), out resetBg);
        ButtonLabel(ui.hudRestartButton, "RESET", 22f, C("#FFF8E7"), Vector2.zero, new Vector2(90f, 40f));
        Image muteBg;
        ui.hudMuteButton = RoundButton("HudMuteButton", T, AnchBC, new Vector2(262f, 84f), 92f, A(C("#0D1322"), 0.72f), out muteBg);
        ui.muteText = ButtonLabel(ui.hudMuteButton, "SOUND ON", 17f, C("#22E0B0"), Vector2.zero, new Vector2(104f, 40f));

        // ---- desktop keyboard hint
        var hint = Group("DesktopHint", H);
        ui.desktopHintGroup = hint;
        var hintBg = Img("HintBg", hint.transform, AnchBC, AnchMC, new Vector2(0f, 44f), new Vector2(1040f, 52f), spRound, A(C("#0D1322"), 0.55f), false, true);
        Txt("HintText", hint.transform, AnchBC, AnchMC, new Vector2(0f, 44f), new Vector2(1000f, 44f), "A / D or Left / Right  steer   |   SPACE hold to boost   |   H horn   |   R restart   |   ESC pause", 25f, C("#FFF8E7"), TextAlignmentOptions.Center, FontStyles.Normal);

        // ---- big "-5s" crash popup
        ui.penaltyText = Txt("PenaltyText", H, AnchMC, AnchMC, new Vector2(0f, 170f), new Vector2(700f, 150f), "-5s", 116f, C("#FF4D6A"));
        Outline(ui.penaltyText, C("#0D1322"), 0.22f);
        ui.penaltyText.gameObject.SetActive(false);
    }


    // ----------------------------------------------------------------- Title
    static void BuildTitle(Transform safe, UIManager ui)
    {
        var title = Group("Title", safe);
        ui.titleGroup = title;
        Transform R = title.transform;

        ImgStretch("Dim", R, spSquare, A(C("#0D1322"), 0.30f), false);
        Img("TopScrim", R, AnchTC, AnchTC, Vector2.zero, new Vector2(1920f, 360f), spSquare, A(C("#0D1322"), 0.42f));
        Img("BottomScrim", R, AnchBC, AnchBC, Vector2.zero, new Vector2(1920f, 160f), spSquare, A(C("#0D1322"), 0.36f));

        var bigTitle = Txt("BigTitle", R, AnchTC, AnchMC, new Vector2(0f, -206f), new Vector2(1700f, 220f), "TRUCK RUSH", 190f, C("#FFD23F"));
        Outline(bigTitle, C("#0D1322"), 0.24f);
        var sub = Txt("Subtitle", R, AnchTC, AnchMC, new Vector2(0f, -334f), new Vector2(1300f, 50f), "I N D I A N   H I G H W A Y   H A U L E R", 36f, C("#FFF8E7"));
        Outline(sub, C("#0D1322"), 0.14f);

        var stopPill = Img("StopPill", R, AnchTC, AnchMC, new Vector2(0f, -400f), new Vector2(440f, 58f), spRound, A(C("#0D1322"), 0.72f), false, true);
        ui.titleStopText = Txt("TitleStopText", stopPill.transform, AnchMC, AnchMC, Vector2.zero, new Vector2(440f, 58f), "STOP 1  |  1.2 km", 32f, C("#FFD23F"));
        ui.titleBestText = Txt("TitleBestText", R, AnchTC, AnchMC, new Vector2(0f, -456f), new Vector2(900f, 44f), "BEST  0 m", 32f, C("#FFF8E7"));

        ui.playButton = MakeButton("PlayButton", R, AnchTC, AnchMC, new Vector2(0f, -594f), new Vector2(600f, 136f), "TAP TO START", C("#FFD23F"), C("#0D1322"), 58f, out _, spRound);
        // glowing halo behind the play button
        var halo = Img("Halo", ui.playButton.transform, AnchMC, AnchMC, Vector2.zero, new Vector2(640f, 176f), spRound, A(C("#FFD23F"), 0.22f));
        halo.raycastTarget = false;
        halo.transform.SetAsFirstSibling();

        Txt("EnterHint", R, AnchTC, AnchMC, new Vector2(0f, -684f), new Vector2(900f, 34f), "tap the button  |  or press ENTER", 26f, C("#22E0B0"), TextAlignmentOptions.Center, FontStyles.Normal);
        var tag = Txt("Tagline", R, AnchTC, AnchMC, new Vector2(0f, -730f), new Vector2(1400f, 40f), "DODGE TRAFFIC  |  GRAB FUEL CANS  |  BEAT THE CLOCK", 28f, A(C("#FFF8E7"), 0.9f));
        Outline(tag, C("#0D1322"), 0.12f);

        Image gearBg;
        ui.titleSettingsButton = RoundButton("TitleSettingsButton", R, AnchTR, new Vector2(-92f, -92f), 104f, A(C("#0D1322"), 0.78f), out gearBg);
        var gearIcon = Img("Gear", gearBg.transform, AnchMC, AnchMC, Vector2.zero, new Vector2(60f, 60f), spGear, C("#FFF8E7"));
        gearIcon.raycastTarget = false;
    }

    // ----------------------------------------------------------------- Paused
    static void BuildPause(Transform safe, UIManager ui)
    {
        var pause = Group("Pause", safe);
        ui.pauseGroup = pause;
        Transform R = pause.transform;

        ImgStretch("Dim", R, spSquare, A(C("#0D1322"), 0.6f), true);
        var panel = Img("Panel", R, AnchMC, AnchMC, Vector2.zero, new Vector2(620f, 740f), spRound, A(C("#0D1322"), 0.95f), false, true);
        Txt("Heading", panel.transform, AnchMC, AnchMC, new Vector2(0f, 286f), new Vector2(560f, 92f), "PAUSED", 74f, C("#FFD23F"));
        Txt("Sub", panel.transform, AnchMC, AnchMC, new Vector2(0f, 218f), new Vector2(560f, 44f), "Take a chai break - the load can wait.", 27f, A(C("#FFF8E7"), 0.82f), TextAlignmentOptions.Center, FontStyles.Normal);

        ui.resumeButton = MakeButton("ResumeButton", panel.transform, AnchMC, AnchMC, new Vector2(0f, 116f), new Vector2(440f, 94f), "RESUME", C("#FFD23F"), C("#0D1322"), 44f, out _);
        ui.pauseRestartButton = MakeButton("PauseRestartButton", panel.transform, AnchMC, AnchMC, new Vector2(0f, 4f), new Vector2(440f, 94f), "RESTART", C("#22406E"), C("#FFF8E7"), 42f, out _);
        ui.pauseSettingsButton = MakeButton("PauseSettingsButton", panel.transform, AnchMC, AnchMC, new Vector2(0f, -108f), new Vector2(440f, 94f), "SETTINGS", C("#22406E"), C("#FFF8E7"), 42f, out _);
        ui.quitToTitleButton = MakeButton("QuitButton", panel.transform, AnchMC, AnchMC, new Vector2(0f, -220f), new Vector2(440f, 94f), "QUIT TO TITLE", C("#7E2A3E"), C("#FFF8E7"), 38f, out _);
    }

    // ----------------------------------------------------------------- Ended (delivered / time's up)
    static void BuildEnded(Transform safe, UIManager ui)
    {
        var ended = Group("Ended", safe);
        ui.endedGroup = ended;
        Transform R = ended.transform;

        var panel = Img("Panel", R, AnchMC, AnchMC, new Vector2(0f, -8f), new Vector2(960f, 760f), spRound, A(C("#0D1322"), 0.94f), false, true);
        Txt("PanelStripe", panel.transform, AnchMC, AnchMC, new Vector2(0f, 338f), new Vector2(140f, 12f), "", 10f, C("#FFD23F"));
        ui.resultTitle = Txt("ResultTitle", panel.transform, AnchMC, AnchMC, new Vector2(0f, 280f), new Vector2(920f, 110f), "LOAD DELIVERED!", 88f, C("#FFD23F"));
        Outline(ui.resultTitle, C("#0D1322"), 0.2f);
        ui.resultSubtitle = Txt("ResultSubtitle", panel.transform, AnchMC, AnchMC, new Vector2(0f, 198f), new Vector2(880f, 44f), "", 30f, A(C("#FFF8E7"), 0.86f), TextAlignmentOptions.Center, FontStyles.Normal);
        ui.resultDistance = Txt("ResultDistance", panel.transform, AnchMC, AnchMC, new Vector2(0f, 112f), new Vector2(880f, 78f), "0 m  /  1,200 m", 62f, C("#FFF8E7"));
        ui.resultExtra = Txt("ResultExtra", panel.transform, AnchMC, AnchMC, new Vector2(0f, 42f), new Vector2(880f, 40f), "", 28f, C("#22E0B0"), TextAlignmentOptions.Center, FontStyles.Normal);
        ui.resultBest = Txt("ResultBest", panel.transform, AnchMC, AnchMC, new Vector2(0f, -8f), new Vector2(880f, 44f), "BEST  0 m", 34f, C("#FFD23F"));

        ui.againButton = MakeButton("AgainButton", panel.transform, AnchMC, AnchMC, new Vector2(0f, -116f), new Vector2(520f, 116f), "NEXT STOP", C("#FFD23F"), C("#0D1322"), 48f, out ui.againLabel);
        ui.endedTitleButton = MakeButton("EndedTitleButton", panel.transform, AnchMC, AnchMC, new Vector2(0f, -244f), new Vector2(380f, 86f), "GARAGE", C("#22406E"), C("#FFF8E7"), 36f, out _);
    }

    // ----------------------------------------------------------------- Settings
    static Slider MakeSliderRow(Transform panel, float y, string label, out TextMeshProUGUI valueText)
    {
        Txt("Label_" + label, panel, AnchMC, AnchMC, new Vector2(-262f, y), new Vector2(260f, 50f), label, 36f, C("#FFF8E7"), TextAlignmentOptions.Left);
        var track = Img("Slider_" + label, panel, AnchMC, AnchMC, new Vector2(52f, y), new Vector2(400f, 22f), spKnob, A(C("#FFF8E7"), 0.24f), true);
        track.raycastTarget = true;

        var fillArea = Rect("FillArea", track.transform, AnchMC, AnchMC, Vector2.zero, new Vector2(400f, 22f));
        fillArea.anchorMin = new Vector2(0f, 0f); fillArea.anchorMax = new Vector2(1f, 1f);
        fillArea.offsetMin = new Vector2(3f, 0f); fillArea.offsetMax = new Vector2(-3f, 0f);
        var fill = Img("Fill", fillArea, AnchMC, AnchMC, Vector2.zero, Vector2.zero, spKnob, C("#FFD23F"));
        fill.raycastTarget = false;

        var handleArea = Rect("HandleArea", track.transform, AnchMC, AnchMC, Vector2.zero, new Vector2(400f, 48f));
        handleArea.anchorMin = new Vector2(0f, 0.5f); handleArea.anchorMax = new Vector2(1f, 0.5f);
        handleArea.offsetMin = new Vector2(0f, -24f); handleArea.offsetMax = new Vector2(0f, 24f);
        var handle = Img("Handle", handleArea, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(46f, 0f), spKnob, C("#FFF8E7"), true);
        handle.rectTransform.anchorMin = new Vector2(0f, 0f);
        handle.rectTransform.anchorMax = new Vector2(0f, 1f);
        handle.rectTransform.sizeDelta = new Vector2(46f, 0f);
        handle.rectTransform.anchoredPosition = Vector2.zero;

        var s = track.gameObject.AddComponent<Slider>();
        s.fillRect = fill.rectTransform;
        s.handleRect = handle.rectTransform;
        s.targetGraphic = handle;
        s.direction = Slider.Direction.LeftToRight;
        s.wholeNumbers = false;
        s.minValue = 0f;
        s.maxValue = 1f;
        s.value = 1f;

        valueText = Txt("Value_" + label, panel, AnchMC, AnchMC, new Vector2(342f, y), new Vector2(120f, 50f), "100%", 36f, C("#FFD23F"), TextAlignmentOptions.Right);
        return s;
    }

    static void BuildSettings(Transform safe, UIManager ui)
    {
        var settings = Group("Settings", safe);
        ui.settingsGroup = settings;
        Transform R = settings.transform;

        ImgStretch("Dim", R, spSquare, A(C("#0D1322"), 0.5f), true);
        var panel = Img("Panel", R, AnchMC, AnchMC, Vector2.zero, new Vector2(900f, 780f), spRound, A(C("#0D1322"), 0.96f), false, true);
        Txt("Heading", panel.transform, AnchMC, AnchMC, new Vector2(0f, 306f), new Vector2(800f, 90f), "SETTINGS", 68f, C("#FFD23F"));
        ui.masterSlider = MakeSliderRow(panel.transform, 172f, "MASTER", out ui.masterValueText);
        ui.engineSlider = MakeSliderRow(panel.transform, 62f, "ENGINE", out ui.engineValueText);
        ui.sfxSlider = MakeSliderRow(panel.transform, -48f, "EFFECTS", out ui.sfxValueText);
        Txt("Tip", panel.transform, AnchMC, AnchMC, new Vector2(0f, -142f), new Vector2(820f, 36f), "Changes apply instantly and are saved on this device.", 24f, A(C("#FFF8E7"), 0.62f), TextAlignmentOptions.Center, FontStyles.Normal);
        ui.settingsBackButton = MakeButton("BackButton", panel.transform, AnchMC, AnchMC, new Vector2(0f, -286f), new Vector2(380f, 96f), "BACK", C("#FFD23F"), C("#0D1322"), 44f, out _);
    }
}

