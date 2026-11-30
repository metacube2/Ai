using System.Text.Json.Nodes;

namespace TrafagSalesExporter.Services.Shopfloor;

/// <summary>
/// Zielwerte aus <c>shopfloor_config.json</c>, Block <c>ziele</c> (Mail Fabio 27.11.2026, Punkte 19 und 20).
/// <list type="bullet">
/// <item><c>materialverfuegbarkeit_pct</c>: Materialverfuegbarkeit ZD05 ist gruen ab diesem Wert (einschliesslich), Standard 99,6.</item>
/// <item><c>radar_verzug_pct</c>: Radar Verzug Einkauf und GFS ist gruen unter diesem Wert, rot ab diesem Wert, Standard 0,6.</item>
/// </list>
/// Ohne Eintrag gelten die Standardwerte.
/// </summary>
public static class ShopfloorZiele
{
    public sealed record Werte(double MaterialverfuegbarkeitPct, double RadarVerzugPct);

    public static readonly Werte Standard = new(99.6, 0.6);

    public static Werte Lesen(string rawConfigJson)
    {
        var root = SfJson.ParseObject(rawConfigJson);
        if (root["ziele"] is not JsonObject z) return Standard;
        return new Werte(
            SfJson.AsDouble(z["materialverfuegbarkeit_pct"]) ?? Standard.MaterialverfuegbarkeitPct,
            SfJson.AsDouble(z["radar_verzug_pct"]) ?? Standard.RadarVerzugPct);
    }

    /// <summary>Materialverfuegbarkeit im Ziel: ab dem Zielwert einschliesslich (99,60 % ist gruen).</summary>
    public static bool? MatVerfImZiel(double? pct, Werte w) => pct is null ? null : Math.Round(pct.Value, 2) >= w.MaterialverfuegbarkeitPct;

    /// <summary>Radar im Ziel: strikt unter dem Zielwert (0,60 % ist rot).</summary>
    public static bool? RadarImZiel(double? pct, Werte w) => pct is null ? null : pct.Value < w.RadarVerzugPct;
}
