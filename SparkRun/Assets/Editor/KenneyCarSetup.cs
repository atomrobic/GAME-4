using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static class KenneyCarSetup
{
    const string BaseFolder = "Assets/Custom/KenneyCarKit";
    const string MatPath = BaseFolder + "/KenneyCarColormap.mat";
    const string TexPath = BaseFolder + "/Textures/colormap.png";
    const string ScenePath = "Assets/Scenes/Main.unity";

    static readonly string[] TrafficModelPool =
    {
        "sedan.fbx",
        "taxi.fbx",
        "police.fbx",
        "suv.fbx",
        "sedan-sports.fbx",
        "hatchback-sports.fbx",
        "van.fbx",
        "suv-luxury.fbx",
        "ambulance.fbx",
        "delivery-flat.fbx",
        "garbage-truck.fbx",
        "truck-flat.fbx"
    };

    public static void ApplyAndSave()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        Material carMat = EnsureMaterial();
        if (carMat == null)
        {
            Debug.LogError("[KenneyCarSetup] Could not create or load KenneyCarColormap.mat");
            EditorApplication.Exit(1);
            return;
        }

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        SetupPlayerTruck(carMat);
        SetupTrafficVehicles(carMat);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("[KenneyCarSetup] Successfully wired Kenney Car Kit models into Main.unity!");
        EditorApplication.Exit(0);
    }

    static Material EnsureMaterial()
    {
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(TexPath);
        if (tex != null)
        {
            var importer = AssetImporter.GetAtPath(TexPath) as TextureImporter;
            if (importer != null && importer.filterMode != FilterMode.Bilinear)
            {
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
        }

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Simple Lit");
        if (mat == null)
        {
            mat = new Material(urpLit);
            AssetDatabase.CreateAsset(mat, MatPath);
        }
        else if (urpLit != null && mat.shader != urpLit)
        {
            mat.shader = urpLit;
        }

        if (tex != null)
        {
            mat.SetTexture("_BaseMap", tex);
            mat.mainTexture = tex;
        }
        mat.SetColor("_BaseColor", Color.white);
        mat.SetFloat("_Smoothness", 0.62f);
        mat.SetFloat("_Metallic", 0.08f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void SetupPlayerTruck(Material carMat)
    {
        var truck = Object.FindFirstObjectByType<TruckController>();
        if (truck == null)
        {
            Debug.LogWarning("[KenneyCarSetup] TruckController not found in scene.");
            return;
        }

        Transform visualRoot = truck.visual != null ? truck.visual : truck.transform;
        DisableProceduralChildren(visualRoot, keepPrefix: "Kenney_");

        var choices = new (string label, string fbx)[]
        {
            ("TRUCK", "truck.fbx"),
            ("DELIVERY", "delivery.fbx"),
            ("FIRETRUCK", "firetruck.fbx")
        };

        var selector = truck.GetComponent<PlayerVehicleSelector>();
        if (selector == null) selector = truck.gameObject.AddComponent<PlayerVehicleSelector>();

        var options = new PlayerVehicleSelector.VehicleOption[choices.Length];
        for (int i = 0; i < choices.Length; i++)
        {
            string childName = "Kenney_" + choices[i].label;
            Transform existing = visualRoot.Find(childName);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BaseFolder}/Models/{choices[i].fbx}");
            if (prefab == null)
            {
                Debug.LogError($"[KenneyCarSetup] Missing model: {choices[i].fbx}");
                continue;
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, visualRoot);
            instance.name = childName;
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one * 1.45f;
            ApplyMaterialRecursively(instance, carMat);
            GroundAtZero(instance.transform);

            var front = new List<Transform>();
            var rear = new List<Transform>();
            CollectWheels(instance.transform, front, rear);

            options[i] = new PlayerVehicleSelector.VehicleOption
            {
                label = choices[i].label,
                root = instance,
                frontWheels = front.ToArray(),
                rearWheels = rear.ToArray()
            };
            instance.SetActive(i == 0);
        }

        selector.vehicles = options;
        if (options[0] != null)
        {
            if (options[0].frontWheels.Length > 0) truck.frontWheels = options[0].frontWheels;
            if (options[0].rearWheels.Length > 0) truck.rearWheels = options[0].rearWheels;
        }
        EditorUtility.SetDirty(truck);
        EditorUtility.SetDirty(selector);
    }

    static void SetupTrafficVehicles(Material carMat)
    {
        var manager = Object.FindFirstObjectByType<TrafficManager>();
        if (manager == null || manager.pool == null)
        {
            Debug.LogWarning("[KenneyCarSetup] TrafficManager or pool not found.");
            return;
        }

        for (int i = 0; i < manager.pool.Length; i++)
        {
            var tv = manager.pool[i];
            if (tv == null) continue;

            Transform visualRoot = tv.visual != null ? tv.visual : (tv.transform.childCount > 0 ? tv.transform.GetChild(0) : tv.transform);
            DisableProceduralChildren(visualRoot, keepPrefix: "Kenney_");

            string fbxName = PickTrafficModel(tv.kind, i);
            string childName = "Kenney_" + Path.GetFileNameWithoutExtension(fbxName);
            Transform existing = visualRoot.Find(childName);
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{BaseFolder}/Models/{fbxName}");
            if (prefab == null) continue;

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, visualRoot);
            instance.name = childName;
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one * 1.38f;
            ApplyMaterialRecursively(instance, carMat);
            GroundAtZero(instance.transform);

            EditorUtility.SetDirty(tv);
        }
    }

    static string PickTrafficModel(string kind, int index)
    {
        if (!string.IsNullOrEmpty(kind))
        {
            string k = kind.ToLowerInvariant();
            if (k.Contains("bus")) return index % 2 == 0 ? "ambulance.fbx" : "van.fbx";
            if (k.Contains("lorry") || k.Contains("truck")) return index % 2 == 0 ? "garbage-truck.fbx" : "delivery-flat.fbx";
            if (k.Contains("auto")) return "hatchback-sports.fbx";
        }
        return TrafficModelPool[index % TrafficModelPool.Length];
    }

    static void DisableProceduralChildren(Transform root, string keepPrefix)
    {
        var renderers = root.GetComponentsInChildren<MeshRenderer>(true);
        foreach (var r in renderers)
        {
            if (r.transform.name.StartsWith(keepPrefix)) continue;
            r.enabled = false;
        }
    }

    static void ApplyMaterialRecursively(GameObject go, Material mat)
    {
        foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
        {
            var mats = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < mats.Length; i++) mats[i] = mat;
            r.sharedMaterials = mats;
            r.shadowCastingMode = ShadowCastingMode.On;
            r.receiveShadows = true;
        }
    }

    static void GroundAtZero(Transform t)
    {
        var renderers = t.GetComponentsInChildren<MeshRenderer>(true);
        if (renderers.Length == 0) return;
        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
        float offset = -b.min.y;
        t.position += new Vector3(0f, offset, 0f);
    }

    static void CollectWheels(Transform root, List<Transform> front, List<Transform> rear)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            string n = t.name.ToLowerInvariant();
            if (!n.Contains("wheel")) continue;
            if (n.Contains("front")) front.Add(t);
            else if (n.Contains("back") || n.Contains("rear")) rear.Add(t);
        }
    }
}
