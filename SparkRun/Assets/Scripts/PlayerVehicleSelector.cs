using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Allows the player to choose between 3 vehicles (Truck, Delivery, Firetruck) on the title screen.</summary>
public class PlayerVehicleSelector : MonoBehaviour
{
    [Serializable]
    public class VehicleOption
    {
        public string label;
        public GameObject root;
        public Transform[] frontWheels;
        public Transform[] rearWheels;
    }

    public const string PrefKey = "sparkrun_vehicle";
    public VehicleOption[] vehicles = new VehicleOption[0];

    int selectedIndex;
    Button[] uiButtons;
    Image[] uiBackgrounds;
    TextMeshProUGUI[] uiLabels;

    static readonly Color ActiveBg = new Color(1f, 0.62f, 0.12f, 1f);
    static readonly Color InactiveBg = new Color(0.12f, 0.16f, 0.24f, 0.9f);
    static readonly Color ActiveText = new Color(0.08f, 0.09f, 0.12f, 1f);
    static readonly Color InactiveText = new Color(0.92f, 0.95f, 1f, 0.92f);

    void Start()
    {
        selectedIndex = Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, 0), 0, Mathf.Max(0, vehicles.Length - 1));
        ApplySelection(selectedIndex, save: false);
        BuildTitleSelectorUI();
        RefreshUI();
    }

    public void SelectVehicle(int index)
    {
        if (vehicles == null || vehicles.Length == 0) return;
        selectedIndex = Mathf.Clamp(index, 0, vehicles.Length - 1);
        ApplySelection(selectedIndex, save: true);
        RefreshUI();
    }

    void ApplySelection(int index, bool save)
    {
        if (vehicles == null || vehicles.Length == 0) return;
        for (int i = 0; i < vehicles.Length; i++)
        {
            if (vehicles[i]?.root != null)
                vehicles[i].root.SetActive(i == index);
        }

        var truck = GetComponent<TruckController>();
        if (truck != null && vehicles[index] != null)
        {
            if (vehicles[index].frontWheels != null && vehicles[index].frontWheels.Length > 0)
                truck.frontWheels = vehicles[index].frontWheels;
            if (vehicles[index].rearWheels != null && vehicles[index].rearWheels.Length > 0)
                truck.rearWheels = vehicles[index].rearWheels;
        }

        if (save)
        {
            PlayerPrefs.SetInt(PrefKey, index);
            PlayerPrefs.Save();
        }
    }

    void BuildTitleSelectorUI()
    {
        var ui = UIManager.Instance != null ? UIManager.Instance : FindFirstObjectByType<UIManager>();
        if (ui == null || ui.titleGroup == null || vehicles == null || vehicles.Length <= 1) return;

        var parent = ui.titleGroup.transform;
        var existing = parent.Find("VehicleSelectorBar");
        if (existing != null) Destroy(existing.gameObject);

        var bar = new GameObject("VehicleSelectorBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        var barRect = bar.GetComponent<RectTransform>();
        barRect.SetParent(parent, false);
        barRect.anchorMin = new Vector2(0.5f, 0.25f);
        barRect.anchorMax = new Vector2(0.5f, 0.25f);
        barRect.pivot = new Vector2(0.5f, 0.5f);
        barRect.anchoredPosition = Vector2.zero;
        barRect.sizeDelta = new Vector2(560f, 68f);

        var layout = bar.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 14f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = true;

        uiButtons = new Button[vehicles.Length];
        uiBackgrounds = new Image[vehicles.Length];
        uiLabels = new TextMeshProUGUI[vehicles.Length];

        TMP_FontAsset font = ui.titleBestText != null ? ui.titleBestText.font : TMP_Settings.defaultFontAsset;

        for (int i = 0; i < vehicles.Length; i++)
        {
            int idx = i;
            var btnGo = new GameObject($"VehicleBtn_{i}", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGo.transform.SetParent(bar.transform, false);

            var img = btnGo.GetComponent<Image>();
            img.color = InactiveBg;

            var btn = btnGo.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => SelectVehicle(idx));

            var txtGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            var txtRect = txtGo.GetComponent<RectTransform>();
            txtRect.SetParent(btnGo.transform, false);
            txtRect.anchorMin = Vector2.zero;
            txtRect.anchorMax = Vector2.one;
            txtRect.offsetMin = new Vector2(8f, 4f);
            txtRect.offsetMax = new Vector2(-8f, -4f);

            var tmp = txtGo.GetComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = string.IsNullOrEmpty(vehicles[i].label) ? $"VANDI {i + 1}" : vehicles[i].label;
            tmp.fontSize = 24f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = InactiveText;

            uiButtons[i] = btn;
            uiBackgrounds[i] = img;
            uiLabels[i] = tmp;
        }
    }

    void RefreshUI()
    {
        if (uiBackgrounds == null) return;
        for (int i = 0; i < uiBackgrounds.Length; i++)
        {
            bool active = i == selectedIndex;
            if (uiBackgrounds[i] != null) uiBackgrounds[i].color = active ? ActiveBg : InactiveBg;
            if (uiLabels[i] != null) uiLabels[i].color = active ? ActiveText : InactiveText;
        }
    }
}
