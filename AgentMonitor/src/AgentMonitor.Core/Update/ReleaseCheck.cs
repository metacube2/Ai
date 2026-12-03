using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace AgentMonitor.Core.Update;

/// <summary>Eine Datei im Release-Zip: Pfad mit „/“ und Inhalt auf Abruf.</summary>
public sealed record ReleaseEntry(string Path, Func<byte[]> Content);

/// <summary>
/// Prueft ein Release-Zip vor der Veroeffentlichung im oeffentlichen Repo (seit 03.12.2026). Aufgerufen von
/// <c>paket\Baue-Release.ps1</c> ueber <c>AgentMonitorUpdater.exe --pruefe-release</c>, damit genau diese Pruefung laeuft.
/// Verboten sind: Dateien ausserhalb von <c>app/</c>, <c>werkzeug/ampel.exe</c> und <c>release.json</c>; Schluessel,
/// Einstellungen und Daten des Monitors; Mailadressen und Schluessel-Muster in Textdateien und in den eigenen Programmen
/// (Konstanten stehen im Programm, deshalb auch dort als UTF-8 und UTF-16 gesucht); bekannte Geheimnisse ueberall.
/// </summary>
public static partial class ReleaseCheck
{
    /// <summary>Dateinamen, die nie in ein Release duerfen (Schluessel, Einstellungen, Daten, vom Monitor geschriebene Dateien).</summary>
    public static readonly IReadOnlySet<string> ForbiddenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "tts_schluessel.txt", "tts_schluessel.bin", "paket_tts_schluessel.txt", "schluessel.bin",
        "settings.json", "dauern.json", "planverbrauch.json", "tageszahlen.json", "ampel.json",
        Mail.AnalysisPrompt.TemplateFileName, Mail.DraftRegister.TaskFileName, Mail.DraftRegister.FileName,
        Mail.DraftRegister.OrderFileName, Mail.DraftRegister.PreparedFileName,
        "debug-events.jsonl", "vorlesen_letzte.mp3", "ergebnis.json", "zustand.json", ".env", "credentials.json",
    };

    public static readonly IReadOnlySet<string> ForbiddenExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        ".pdb", ".eml", ".msg", ".mp3", ".wav", ".bak", ".key", ".pfx", ".pem", ".p12", ".log", ".xlsx", ".docx", ".zip",
    };

    private static readonly HashSet<string> TextExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".json", ".txt", ".md", ".xml", ".config", ".ps1", ".cmd", ".bat", ".csv", ".ini", ".yml", ".yaml", ".html", ".htm",
    };

    /// <summary>Platzhalter und erfundene Adressen, die erlaubt sind (Beispieldomains nach RFC 2606, Hinweistext der Einstellungsseite).</summary>
    public static bool IsAllowedAddress(string address)
    {
        var a = address.ToLowerInvariant();
        var domain = a[(a.IndexOf('@') + 1)..];
        return a == "name@firma.com"
               || domain is "example.com" or "example.org" or "example.net"
               || domain.EndsWith(".example", StringComparison.Ordinal)
               || domain.EndsWith(".test", StringComparison.Ordinal)
               || domain.EndsWith(".invalid", StringComparison.Ordinal);
    }

    [GeneratedRegex(@"[A-Za-z0-9._%+\-]{1,64}@[A-Za-z0-9\-]{1,63}(\.[A-Za-z0-9\-]{1,63})*\.[A-Za-z]{2,24}")]
    private static partial Regex MailRegex();

    [GeneratedRegex(@"sk-ant-[A-Za-z0-9_\-]{16,}|ghp_[A-Za-z0-9]{30,}|github_pat_[A-Za-z0-9_]{30,}|gh[ousr]_[A-Za-z0-9]{30,}|AKIA[0-9A-Z]{16}|-----BEGIN [A-Z ]*PRIVATE KEY-----|xox[abp]-[A-Za-z0-9\-]{10,}")]
    private static partial Regex KeyRegex();

    /// <summary>Eigene Programme (nicht die .NET-Laufzeit): dort koennten Konstanten mit Adressen stehen.</summary>
    public static bool IsOwnAssembly(string path)
    {
        var name = System.IO.Path.GetFileName(path);
        return name.StartsWith("AgentMonitor", StringComparison.OrdinalIgnoreCase) && (name.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
               || name.Equals(UpdatePackage.AmpelExe, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Liste der Verstoesse; leer = darf veroeffentlicht werden.</summary>
    /// <param name="secrets">Bekannte Geheimnisse (z. B. der Paket-Schluessel des Sprachdienstes); duerfen in keiner Datei stehen.</param>
    /// <param name="names">Gesperrte Namen (Personen, Firma, Benutzerpfad) aus einer lokalen Liste ausserhalb des Repos (seit 1.4.1);
    /// gesucht mit Gross-/Kleinschreibung, ab 4 Zeichen, in Textdateien und den eigenen Programmen, nicht in der .NET-Laufzeit.</param>
    public static IReadOnlyList<string> Check(IEnumerable<ReleaseEntry> entries, IEnumerable<string>? secrets = null,
        IEnumerable<string>? names = null)
    {
        var problems = new List<string>();
        var nameList = (names ?? []).Select(n => n.Trim()).Where(n => n.Length >= 4).Distinct().ToList();
        var secretList = (secrets ?? [])
            .Select(s => s.Trim())
            .Where(s => s.Length >= 8)
            .Distinct()
            .ToList();
        var any = false;
        var hasMonitor = false;
        foreach (var e in entries)
        {
            var path = e.Path.Replace('\\', '/');
            if (path.EndsWith('/')) continue; // Ordner-Eintrag
            any = true;
            var name = System.IO.Path.GetFileName(path);
            var ext = System.IO.Path.GetExtension(path);

            if (path.Contains("../") || path.StartsWith('/') || path.Contains(':'))
            {
                problems.Add($"{path}: Pfad ausserhalb des Release");
                continue;
            }
            var allowedPlace = path.StartsWith(UpdatePackage.AppFolder + "/", StringComparison.Ordinal)
                               || path == $"{UpdatePackage.ToolFolder}/{UpdatePackage.AmpelExe}"
                               || path == UpdatePackage.ManifestFile;
            if (!allowedPlace) problems.Add($"{path}: nicht erlaubt (nur app/…, werkzeug/ampel.exe, release.json)");
            if (ForbiddenNames.Contains(name)) problems.Add($"{path}: verbotene Datei (Schlüssel, Einstellungen oder Daten)");
            else if (ForbiddenExtensions.Contains(ext)) problems.Add($"{path}: verbotene Dateiart {ext}");
            if (path == $"{UpdatePackage.AppFolder}/{UpdatePackage.MonitorExe}") hasMonitor = true;

            var isText = TextExtensions.Contains(ext);
            var isOwn = IsOwnAssembly(path);
            if (!isText && !isOwn && secretList.Count == 0) continue;

            var bytes = e.Content();
            var views = new List<string> { Encoding.UTF8.GetString(bytes) };
            if (!isText) views.Add(Encoding.Unicode.GetString(bytes)); // UTF-16LE: Zeichenketten in .NET-Programmen
            if (!isText && bytes.Length > 1)
                views.Add(Encoding.Unicode.GetString(bytes, 1, bytes.Length - 1)); // ungerader Versatz

            foreach (var secret in secretList)
                if (views.Any(v => v.Contains(secret, StringComparison.Ordinal)))
                    problems.Add($"{path}: enthält ein bekanntes Geheimnis (Schlüssel)");

            if (!isText && !isOwn) continue;
            foreach (var n in nameList)
                if (views.Any(v => v.Contains(n, StringComparison.Ordinal)))
                    problems.Add($"{path}: enthält einen gesperrten Namen aus der lokalen Liste ({Mask(n)})");
            foreach (var v in views)
            {
                foreach (Match m in MailRegex().Matches(v))
                    if (!IsAllowedAddress(m.Value)) problems.Add($"{path}: Mailadresse {Mask(m.Value)}");
                foreach (Match m in KeyRegex().Matches(v))
                    problems.Add($"{path}: Schlüssel-Muster {Mask(m.Value)}");
            }
        }
        if (!any) problems.Add("Release ist leer");
        else if (!hasMonitor) problems.Add($"{UpdatePackage.AppFolder}/{UpdatePackage.MonitorExe} fehlt");
        return problems.Distinct().ToList();
    }

    public static IReadOnlyList<string> CheckZip(string zipFile, IEnumerable<string>? secrets = null, IEnumerable<string>? names = null)
    {
        using var zip = ZipFile.OpenRead(zipFile);
        var entries = zip.Entries.Select(en => new ReleaseEntry(en.FullName, () =>
        {
            using var s = en.Open();
            using var ms = new MemoryStream();
            s.CopyTo(ms);
            return ms.ToArray();
        })).ToList();
        return Check(entries, secrets, names);
    }

    /// <summary>Im Bericht nie den vollen Fund zeigen (er koennte selbst das Geheimnis sein).</summary>
    private static string Mask(string s) => s.Length <= 6 ? "***" : s[..3] + "…" + s[^2..];
}
