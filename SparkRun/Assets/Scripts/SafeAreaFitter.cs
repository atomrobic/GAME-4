using UnityEngine;

/// <summary>Fits this RectTransform to Screen.safeArea so HUD corners, the timer and the touch controls stay
/// clear of notches, punch-holes and rounded display cutouts on Android phones. Re-applies on rotation /
/// resolution changes.</summary>
[RequireComponent(typeof(RectTransform))]
public class SafeAreaFitter : MonoBehaviour
{
    RectTransform rt;
    Rect lastSafe;
    Vector2Int lastRes;

    void OnEnable()
    {
        rt = (RectTransform)transform;
        Apply();
    }

    void Update()
    {
        if (Screen.safeArea != lastSafe || Screen.width != lastRes.x || Screen.height != lastRes.y) Apply();
    }

    void Apply()
    {
        if (rt == null) rt = (RectTransform)transform;
        Rect safe = Screen.safeArea;
        lastSafe = safe;
        lastRes = new Vector2Int(Screen.width, Screen.height);
        if (Screen.width <= 0 || Screen.height <= 0) return;
        Vector2 min = new Vector2(safe.xMin / Screen.width, safe.yMin / Screen.height);
        Vector2 max = new Vector2(safe.xMax / Screen.width, safe.yMax / Screen.height);
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
