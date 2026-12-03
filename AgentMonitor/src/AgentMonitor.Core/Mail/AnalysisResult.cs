using System.Text.Json;

namespace AgentMonitor.Core.Mail;

public enum SapNeed
{
    None,
    T76,
    P76,
}

public sealed record DocHit(string Datei, string Abschnitt);

/// <summary>Das JSON, das die stille Analyse liefert.</summary>
public sealed class AnalysisResult
{
    public string Thema { get; set; } = "";
    public string Kurzfassung { get; set; } = "";
    public SapNeed Sap { get; set; } = SapNeed.None;
    public string SapGrund { get; set; } = "";
    public List<string> NaechsteSchritte { get; set; } = [];
    public List<DocHit> DokuTreffer { get; set; } = [];
    public List<string> OffeneFragen { get; set; } = [];
    public string? AntwortEntwurf { get; set; }
}

/// <summary>
/// Liest die Antwort von <c>claude -p --output-format json</c>. Aussen steht das Ergebnisobjekt von Claude Code
/// (<c>type</c>, <c>is_error</c>, <c>result</c>), im Feld <c>result</c> der Text des Modells, darin irgendwo unser JSON:
/// roh, in einem Codeblock oder mit Text davor und danach. Ist die Ausgabe gar kein Ergebnisobjekt, wird der
/// ganze Text als Modelltext behandelt.
/// </summary>
public static class AnalysisParser
{
    public sealed record Outcome(AnalysisResult? Result, string? Error, string ModelText);

    public static Outcome Parse(string raw, bool draftAllowed)
    {
        if (string.IsNullOrWhiteSpace(raw)) return new(null, "leere Antwort von claude", "");

        var text = raw;
        try
        {
            using var doc = JsonDocument.Parse(raw.Trim());
            var root = doc.RootElement;
            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("type", out var t) &&
                t.ValueKind == JsonValueKind.String && t.GetString() == "result")
            {
                var isError = root.TryGetProperty("is_error", out var e) && e.ValueKind == JsonValueKind.True;
                text = root.TryGetProperty("result", out var r) && r.ValueKind == JsonValueKind.String ? r.GetString() ?? "" : "";
                if (isError)
                {
                    var sub = root.TryGetProperty("subtype", out var s) && s.ValueKind == JsonValueKind.String ? s.GetString() : null;
                    return new(null, $"claude meldet Fehler{(sub is null ? "" : $" ({sub})")}: {Shorten(text, 300)}", text);
                }
            }
            else if (root.ValueKind == JsonValueKind.Object && LooksLikeAnalysis(root))
            {
                return new(Read(root, draftAllowed), null, raw);
            }
        }
        catch (JsonException)
        {
            // Kein reines JSON: unten im Text suchen.
        }

        foreach (var candidate in Candidates(text))
        {
            try
            {
                using var doc = JsonDocument.Parse(candidate, new JsonDocumentOptions { AllowTrailingCommas = true });
                if (doc.RootElement.ValueKind == JsonValueKind.Object && LooksLikeAnalysis(doc.RootElement))
                    return new(Read(doc.RootElement, draftAllowed), null, text);
            }
            catch (JsonException)
            {
            }
        }
        return new(null, "kein Analyse-JSON in der Antwort gefunden", text);
    }

    private static bool LooksLikeAnalysis(JsonElement e) =>
        e.TryGetProperty("kurzfassung", out _) || e.TryGetProperty("thema", out _);

    /// <summary>Moegliche JSON-Objekte im Text, das letzte zuerst (die Antwort steht am Schluss).</summary>
    private static IEnumerable<string> Candidates(string text)
    {
        var found = new List<string>();
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] != '{') continue;
            var end = MatchingBrace(text, i);
            if (end < 0) continue;
            found.Add(text.Substring(i, end - i + 1));
            i = end; // aeusserstes Objekt genuegt
        }
        found.Reverse();
        return found;
    }

    /// <summary>Passende schliessende Klammer, Zeichenketten und Escapes beachtet.</summary>
    private static int MatchingBrace(string s, int start)
    {
        var depth = 0;
        var inString = false;
        for (var i = start; i < s.Length; i++)
        {
            var c = s[i];
            if (inString)
            {
                if (c == '\\') i++;
                else if (c == '"') inString = false;
                continue;
            }
            if (c == '"') inString = true;
            else if (c == '{') depth++;
            else if (c == '}' && --depth == 0) return i;
        }
        return -1;
    }

    private static AnalysisResult Read(JsonElement e, bool draftAllowed)
    {
        var r = new AnalysisResult
        {
            Thema = Str(e, "thema"),
            Kurzfassung = Str(e, "kurzfassung"),
            NaechsteSchritte = StrList(e, "naechste_schritte"),
            OffeneFragen = StrList(e, "offene_fragen"),
        };
        if (e.TryGetProperty("sap", out var sap))
        {
            if (sap.ValueKind == JsonValueKind.Object)
            {
                r.Sap = ParseSap(Str(sap, "noetig"));
                r.SapGrund = Str(sap, "grund");
            }
            else if (sap.ValueKind == JsonValueKind.String)
            {
                r.Sap = ParseSap(sap.GetString());
            }
        }
        if (e.TryGetProperty("doku_treffer", out var hits) && hits.ValueKind == JsonValueKind.Array)
        {
            foreach (var h in hits.EnumerateArray())
            {
                if (h.ValueKind == JsonValueKind.Object) r.DokuTreffer.Add(new DocHit(Str(h, "datei"), Str(h, "abschnitt")));
                else if (h.ValueKind == JsonValueKind.String) r.DokuTreffer.Add(new DocHit(h.GetString() ?? "", ""));
            }
        }
        // Antwortentwurf nur, wenn der Schalter an ist; sonst verworfen, auch wenn das Modell einen liefert.
        var draft = Str(e, "antwort_entwurf");
        r.AntwortEntwurf = draftAllowed && draft.Trim().Length > 0 ? draft.Trim() : null;
        return r;
    }

    public static SapNeed ParseSap(string? value)
    {
        var v = (value ?? "").Trim().ToUpperInvariant();
        if (v.Contains("P76")) return SapNeed.P76;
        if (v.Contains("T76")) return SapNeed.T76;
        return SapNeed.None;
    }

    private static string Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) ? v.ValueKind switch
        {
            JsonValueKind.String => v.GetString() ?? "",
            JsonValueKind.Null or JsonValueKind.Undefined => "",
            _ => v.GetRawText(),
        } : "";

    private static List<string> StrList(JsonElement e, string name)
    {
        var list = new List<string>();
        if (!e.TryGetProperty(name, out var v)) return list;
        if (v.ValueKind == JsonValueKind.String)
        {
            if (v.GetString() is { Length: > 0 } one) list.Add(one);
            return list;
        }
        if (v.ValueKind != JsonValueKind.Array) return list;
        foreach (var x in v.EnumerateArray())
        {
            var s = x.ValueKind == JsonValueKind.String ? x.GetString() : x.GetRawText();
            if (!string.IsNullOrWhiteSpace(s)) list.Add(s!);
        }
        return list;
    }

    private static string Shorten(string s, int max) => s.Length <= max ? s : s[..max] + " …";
}
