using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AgentMonitor.Core.Ampel;

// Ampel fuer den Stand der Themen (seit 03.12.2026). Die Datei pflegt Claude ueber das Werkzeug
// ampel.exe (AmpelCommands), der Monitor zeigt sie im Fenster „Ampel“ und als Summen im Kopfzeilenknopf.

/// <summary>Inhalt von ampel.json (Schema Version 1).</summary>
public sealed class AmpelDatei
{
    [JsonPropertyName("version")] public int Version { get; set; } = 1;

    /// <summary>Letzte Aenderung der Datei, „JJJJ-MM-TT HH:mm“ (Ortszeit).</summary>
    [JsonPropertyName("geaendert")] public string? Geaendert { get; set; }

    [JsonPropertyName("gruppen")] public List<AmpelGruppe> Gruppen { get; set; } = new();

    /// <summary>Unbekannte Felder bleiben beim Zurueckschreiben erhalten.</summary>
    [JsonExtensionData] public Dictionary<string, JsonElement>? Weitere { get; set; }

    [JsonIgnore] public IEnumerable<AmpelPunkt> AllePunkte => Gruppen.SelectMany(g => g.Punkte);
}

public sealed class AmpelGruppe
{
    [JsonPropertyName("name")] public string Name { get; set; } = "";
    [JsonPropertyName("punkte")] public List<AmpelPunkt> Punkte { get; set; } = new();
    [JsonExtensionData] public Dictionary<string, JsonElement>? Weitere { get; set; }
}

public sealed class AmpelPunkt
{
    [JsonPropertyName("id")] public string Id { get; set; } = "";
    /// <summary>rot, gelb, gruen oder grau (grau = wartet/spaeter).</summary>
    [JsonPropertyName("farbe")] public string Farbe { get; set; } = AmpelFarben.Grau;
    [JsonPropertyName("titel")] public string Titel { get; set; } = "";
    [JsonPropertyName("stand")] public string Stand { get; set; } = "";
    [JsonPropertyName("wer")][JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Wer { get; set; }
    [JsonPropertyName("todo")][JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? Todo { get; set; }
    [JsonPropertyName("geaendert")] public string? Geaendert { get; set; }
    [JsonExtensionData] public Dictionary<string, JsonElement>? Weitere { get; set; }
}

public static class AmpelFarben
{
    public const string Rot = "rot", Gelb = "gelb", Gruen = "gruen", Grau = "grau";

    /// <summary>Anzeigereihenfolge in jeder Gruppe: rot, gelb, grau, gruen.</summary>
    public static readonly string[] Reihenfolge = { Rot, Gelb, Grau, Gruen };

    /// <summary>Gueltige Farbe in Normalform, sonst null. Nimmt auch „grün“ und Grossschreibung.</summary>
    public static string? Normalisieren(string? farbe)
    {
        var f = (farbe ?? "").Trim().ToLowerInvariant().Replace("ü", "ue");
        return f is Rot or Gelb or Gruen or Grau ? f : null;
    }

    /// <summary>Farbe fuer Anzeige und Summen; Unbekanntes zaehlt als grau.</summary>
    public static string Anzeige(string? farbe) => Normalisieren(farbe) ?? Grau;

    public static int Rang(string? farbe) => Array.IndexOf(Reihenfolge, Anzeige(farbe));
}

/// <summary>Summen je Farbe.</summary>
public readonly record struct AmpelSummen(int Rot, int Gelb, int Gruen, int Grau)
{
    public int Gesamt => Rot + Gelb + Gruen + Grau;

    public static AmpelSummen Aus(AmpelDatei? datei)
    {
        int r = 0, y = 0, g = 0, x = 0;
        foreach (var p in datei?.AllePunkte ?? Enumerable.Empty<AmpelPunkt>())
        {
            switch (AmpelFarben.Anzeige(p.Farbe))
            {
                case AmpelFarben.Rot: r++; break;
                case AmpelFarben.Gelb: y++; break;
                case AmpelFarben.Gruen: g++; break;
                default: x++; break;
            }
        }
        return new AmpelSummen(r, y, g, x);
    }

    /// <summary>Kurzfassung als Text, z. B. „2 rot · 5 gelb · 7 grün“ (grau nur, wenn vorhanden).</summary>
    public string Text()
    {
        if (Gesamt == 0) return "keine Punkte";
        var t = $"{Rot} rot · {Gelb} gelb · {Gruen} grün";
        return Grau > 0 ? t + $" · {Grau} grau" : t;
    }
}

public static class AmpelAnsicht
{
    /// <summary>Punkte einer Gruppe in Anzeigereihenfolge: rot, gelb, grau, gruen; gleiche Farbe in Dateireihenfolge.</summary>
    public static IReadOnlyList<AmpelPunkt> Sortiert(AmpelGruppe gruppe) =>
        gruppe.Punkte.Select((p, i) => (p, i))
            .OrderBy(x => AmpelFarben.Rang(x.p.Farbe)).ThenBy(x => x.i)
            .Select(x => x.p).ToList();
}

/// <summary>Uhr fuer Zeitstempel; in Tests ersetzbar. Claude schreibt Zeiten nie von Hand.</summary>
public static class AmpelZeit
{
    public const string Format = "yyyy-MM-dd HH:mm";

    public static string Text(DateTime t) => t.ToString(Format, CultureInfo.InvariantCulture);
}
