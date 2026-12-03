using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace AgentMonitor.Core.Ampel;

public enum AmpelLadeStatus
{
    Ok,
    /// <summary>Datei fehlt: leere Ampel mit Hinweis.</summary>
    Fehlt,
    /// <summary>Datei unlesbar (kaputtes JSON, gesperrt): Fehlermeldung, letzter guter Stand bleibt.</summary>
    Fehler,
}

public sealed record AmpelLadeErgebnis(AmpelLadeStatus Status, AmpelDatei? Datei, string? Fehler);

/// <summary>Lesen und atomares Schreiben von ampel.json (UTF-8 ohne BOM, Umlaute unverändert).</summary>
public static class AmpelStore
{
    public const string DateiName = "ampel.json";

    /// <summary>%LOCALAPPDATA%\AgentMonitor\ampel\ampel.json</summary>
    public static string StandardPfad => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AgentMonitor", "ampel", DateiName);

    private static readonly JsonSerializerOptions Lesen = new()
    {
        PropertyNameCaseInsensitive = true,
        AllowTrailingCommas = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    private static readonly JsonSerializerOptions Schreiben = new()
    {
        WriteIndented = true,
        NewLine = "\n",
        // Lokale Datei, kein HTML: Umlaute und Anfuehrungszeichen bleiben lesbar.
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static readonly UTF8Encoding Utf8OhneBom = new(false);

    public static AmpelLadeErgebnis Parse(string json)
    {
        try
        {
            var d = JsonSerializer.Deserialize<AmpelDatei>(json, Lesen);
            if (d is null) return new(AmpelLadeStatus.Fehler, null, "Die Datei enthält kein JSON-Objekt.");
            d.Gruppen ??= new();
            d.Gruppen.RemoveAll(g => g is null);
            foreach (var g in d.Gruppen)
            {
                g.Name ??= "";
                g.Punkte ??= new();
                g.Punkte.RemoveAll(p => p is null);
                foreach (var p in g.Punkte)
                {
                    p.Id ??= "";
                    p.Farbe ??= AmpelFarben.Grau;
                    p.Titel ??= "";
                    p.Stand ??= "";
                }
            }
            return new(AmpelLadeStatus.Ok, d, null);
        }
        catch (JsonException ex)
        {
            var wo = ex.LineNumber is { } z ? $" (Zeile {z + 1})" : "";
            return new(AmpelLadeStatus.Fehler, null, $"ampel.json ist kein gültiges JSON{wo}: {ex.Message}");
        }
    }

    /// <summary>Liest die Datei; gesperrt wird einige Male erneut versucht.</summary>
    public static AmpelLadeErgebnis Laden(string pfad, int versuche = 5, int warteMs = 150)
    {
        for (var i = 1; ; i++)
        {
            try
            {
                if (!File.Exists(pfad)) return new(AmpelLadeStatus.Fehlt, null, null);
                string json;
                using (var fs = new FileStream(pfad, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var r = new StreamReader(fs, Utf8OhneBom, detectEncodingFromByteOrderMarks: true))
                    json = r.ReadToEnd();
                return Parse(json);
            }
            catch (FileNotFoundException)
            {
                return new(AmpelLadeStatus.Fehlt, null, null);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                if (i >= versuche) return new(AmpelLadeStatus.Fehler, null, "ampel.json ist nicht lesbar: " + ex.Message);
                Thread.Sleep(warteMs);
            }
        }
    }

    public static string ZuJson(AmpelDatei d) => JsonSerializer.Serialize(d, Schreiben) + "\n";

    /// <summary>Schreibt atomar: temporaere Datei im selben Ordner, dann ersetzen.</summary>
    public static void Speichern(string pfad, AmpelDatei d, int versuche = 10, int warteMs = 100)
    {
        var ordner = Path.GetDirectoryName(Path.GetFullPath(pfad))!;
        Directory.CreateDirectory(ordner);
        var tmp = Path.Combine(ordner, $"{Path.GetFileName(pfad)}.{Guid.NewGuid():N}.tmp");
        try
        {
            using (var fs = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                var bytes = Utf8OhneBom.GetBytes(ZuJson(d));
                fs.Write(bytes, 0, bytes.Length);
                fs.Flush(flushToDisk: true);
            }
            for (var i = 1; ; i++)
            {
                try
                {
                    // MoveFileEx mit Ersetzen: auch dann richtig, wenn die Zieldatei noch fehlt (File.Replace nicht).
                    File.Move(tmp, pfad, overwrite: true);
                    return;
                }
                catch (Exception ex) when ((ex is IOException or UnauthorizedAccessException) && i < versuche)
                {
                    Thread.Sleep(warteMs);
                }
            }
        }
        finally
        {
            try { if (File.Exists(tmp)) File.Delete(tmp); } catch (Exception) { }
        }
    }
}

/// <summary>
/// Was die Anzeige zeigt: letzter guter Stand, dazu Hinweis (Datei fehlt) oder Fehler (Datei kaputt).
/// Ein Fehler verdraengt den letzten guten Stand nicht.
/// </summary>
public sealed class AmpelZustand
{
    public AmpelDatei? Datei { get; private set; }
    public bool Fehlt { get; private set; } = true;
    public string? Fehler { get; private set; }

    public AmpelSummen Summen => AmpelSummen.Aus(Datei);

    public void Uebernehmen(AmpelLadeErgebnis e)
    {
        switch (e.Status)
        {
            case AmpelLadeStatus.Ok:
                Datei = e.Datei;
                Fehlt = false;
                Fehler = null;
                break;
            case AmpelLadeStatus.Fehlt:
                Datei = null;
                Fehlt = true;
                Fehler = null;
                break;
            default:
                Fehler = e.Fehler ?? "ampel.json ist nicht lesbar.";
                break;
        }
    }
}
