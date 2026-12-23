using UnityEngine;

/// <summary>Art bible "Sunny Indian Highway": one source for every colour in Truck Rush.
/// Stylized toy-diorama daylight: warm saturated truck against cool grey asphalt, bright blue sky,
/// lush green roadside and colourful dhaba / petrol-pump set dressing.</summary>
public static class Palette
{
    // Road
    public static readonly Color Asphalt = Hex("#3C4149");
    public static readonly Color AsphaltDark = Hex("#2E3239");
    public static readonly Color LineYellow = Hex("#FFD23F");
    public static readonly Color LineWhite = Hex("#F4F6F8");
    public static readonly Color Dirt = Hex("#C99A5B");
    public static readonly Color KerbRed = Hex("#D64545");

    // Ground & sky
    public static readonly Color Grass = Hex("#5DBB46");
    public static readonly Color GrassDark = Hex("#3E9138");
    public static readonly Color Water = Hex("#2F9BE0");
    public static readonly Color Hill = Hex("#3F9A62");
    public static readonly Color HillFar = Hex("#6FB7A8");
    public static readonly Color Sky = Hex("#57B4F2");
    public static readonly Color Cloud = Hex("#FFFFFF");

    // Hero truck - the iconic Indian lorry
    public static readonly Color TruckCab = Hex("#F0512B");        // bright vermilion cab
    public static readonly Color TruckCabTrim = Hex("#FFD23F");    // yellow banding
    public static readonly Color CargoYellow = Hex("#F7B52C");     // painted cargo body
    public static readonly Color CargoGreen = Hex("#1FA35C");
    public static readonly Color CargoPink = Hex("#E84A8A");
    public static readonly Color CargoCyan = Hex("#25B6C9");
    public static readonly Color TarpBlue = Hex("#1F6FE5");        // blue tarpaulin over the load
    public static readonly Color TarpLightBlue = Hex("#3B8CF5");
    public static readonly Color Chrome = Hex("#CBD1D9");
    public static readonly Color Tyre = Hex("#1C1D22");
    public static readonly Color Hub = Hex("#9AA1AB");
    public static readonly Color Glass = Hex("#1B2C3E");
    public static readonly Color Headlight = Hex("#FFF2B0");
    public static readonly Color Taillight = Hex("#E23B3B");
    public static readonly Color Chassis = Hex("#2A2D33");

    // Traffic
    public static readonly Color CarWhite = Hex("#F2F3F5");
    public static readonly Color CarSilver = Hex("#B4BCC6");
    public static readonly Color CarRed = Hex("#D93A3A");
    public static readonly Color CarBlue = Hex("#2F80D9");
    public static readonly Color CarYellow = Hex("#F6C431");
    public static readonly Color AutoGreen = Hex("#2E9E4F");
    public static readonly Color AutoYellow = Hex("#F5C531");
    public static readonly Color BusRed = Hex("#D5402F");
    public static readonly Color BusBlue = Hex("#2B6CC4");
    public static readonly Color TrafficDark = Hex("#22262C");

    // Scenery
    public static readonly Color TreeLeaf = Hex("#2F9E4F");
    public static readonly Color TreeLeafLight = Hex("#57C463");
    public static readonly Color Trunk = Hex("#7A4B2A");
    public static readonly Color WallCream = Hex("#F5E4C3");
    public static readonly Color WallPink = Hex("#F28CB1");
    public static readonly Color WallBlue = Hex("#6EC6FF");
    public static readonly Color WallYellow = Hex("#FFDD73");
    public static readonly Color RoofRed = Hex("#C0392B");
    public static readonly Color RoofBlue = Hex("#2B5FA8");
    public static readonly Color PumpOrange = Hex("#F58220");
    public static readonly Color PumpBlue = Hex("#1F5FBF");
    public static readonly Color SignGreen = Hex("#1B8A4B");
    public static readonly Color SignRed = Hex("#D63B2F");
    public static readonly Color PoleGrey = Hex("#5A616B");
    public static readonly Color StoneWhite = Hex("#F7F5EF");

    // Accents / feedback
    public static readonly Color Accent = Hex("#22E0B0");        // mint: positive feedback, progress
    public static readonly Color AccentWarm = Hex("#FFD23F");    // amber: timer, fuel, coins
    public static readonly Color Danger = Hex("#FF4D6A");        // crash / penalty
    public static readonly Color Ink = Hex("#0D1322");           // panels, scrims, text shadow
    public static readonly Color Paper = Hex("#FFF8E7");         // primary light text
    public static readonly Color SunLight = Hex("#FFF1D6");
    public static readonly Color FillLight = Hex("#9CC4FF");

    public static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out var c);
        return c;
    }

    public static Color WithAlpha(Color c, float a) { c.a = a; return c; }

    /// <summary>HDR emissive version of a palette colour (for unlit glowing materials).</summary>
    public static Color Emissive(Color c, float intensity) => new Color(c.r * intensity, c.g * intensity, c.b * intensity, 1f);
}
