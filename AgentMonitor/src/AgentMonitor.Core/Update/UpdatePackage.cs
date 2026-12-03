using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace AgentMonitor.Core.Update;

/// <summary>
/// Pruefsumme und Entpacken eines Release-Zips (seit 03.12.2026).
/// Aufbau des Zips: <c>app/…</c> (Monitor, Statuszeile, Update-Helfer mit .NET-Laufzeit), optional <c>werkzeug/ampel.exe</c>,
/// <c>release.json</c>. Nie Einstellungen, Daten oder Schluessel (siehe <see cref="ReleaseCheck"/>).
/// </summary>
public static partial class UpdatePackage
{
    public const string AppFolder = "app";
    public const string ToolFolder = "werkzeug";
    public const string AmpelExe = "ampel.exe";
    public const string MonitorExe = "AgentMonitor.exe";
    public const string HelperExe = "AgentMonitorUpdater.exe";
    public const string ManifestFile = "release.json";

    [GeneratedRegex("^[0-9a-fA-F]{64}$")]
    private static partial Regex HexRegex();

    /// <summary>
    /// Liest die Pruefsumme aus einer .sha256-Datei. Erlaubt „&lt;hex&gt;“ allein oder „&lt;hex&gt;  &lt;datei&gt;“ (sha256sum);
    /// nennt die Zeile eine Datei, muss es das erwartete Zip sein.
    /// </summary>
    public static string? ParseShaFile(string text, string expectedFileName)
    {
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length == 0) continue;
            var parts = line.Split((char[]?)null, 2, StringSplitOptions.RemoveEmptyEntries);
            if (!HexRegex().IsMatch(parts[0])) continue;
            if (parts.Length == 2)
            {
                var name = parts[1].TrimStart('*').Trim();
                if (!string.Equals(Path.GetFileName(name), expectedFileName, StringComparison.OrdinalIgnoreCase)) continue;
            }
            return parts[0].ToLowerInvariant();
        }
        return null;
    }

    public static string Sha256Hex(Stream stream) => Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();

    public static string Sha256Hex(string file)
    {
        using var fs = File.OpenRead(file);
        return Sha256Hex(fs);
    }

    /// <summary>Stimmt die Datei mit der erwarteten Pruefsumme ueberein (ohne Gross-/Kleinschreibung)?</summary>
    public static bool VerifySha256(string file, string expectedHex) =>
        HexRegex().IsMatch(expectedHex.Trim()) &&
        string.Equals(Sha256Hex(file), expectedHex.Trim(), StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Entpackt in einen leeren Zielordner. Eintraege, die ausserhalb des Ziels landen wuerden („../“, absolute Pfade),
    /// brechen ab. Danach muss <c>app/AgentMonitor.exe</c> und <c>app/AgentMonitorUpdater.exe</c> da sein.
    /// </summary>
    public static void ExtractSafely(string zipFile, string targetDir)
    {
        if (Directory.Exists(targetDir)) Directory.Delete(targetDir, recursive: true);
        Directory.CreateDirectory(targetDir);
        var root = Path.GetFullPath(targetDir).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        using var zip = ZipFile.OpenRead(zipFile);
        foreach (var entry in zip.Entries)
        {
            var dest = Path.GetFullPath(Path.Combine(root, entry.FullName));
            if (!dest.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"Eintrag ausserhalb des Ziels im Zip: {entry.FullName}");
            if (entry.FullName.EndsWith('/') || entry.FullName.EndsWith('\\'))
            {
                Directory.CreateDirectory(dest);
                continue;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            entry.ExtractToFile(dest, overwrite: true);
        }
        var problem = CheckLayout(targetDir);
        if (problem is not null) throw new InvalidDataException(problem);
    }

    /// <summary>Null, wenn der entpackte Ordner ein vollstaendiges Release ist, sonst der Grund.</summary>
    public static string? CheckLayout(string dir)
    {
        if (!File.Exists(Path.Combine(dir, AppFolder, MonitorExe))) return $"{AppFolder}/{MonitorExe} fehlt im Release";
        if (!File.Exists(Path.Combine(dir, AppFolder, HelperExe))) return $"{AppFolder}/{HelperExe} fehlt im Release";
        return null;
    }
}
