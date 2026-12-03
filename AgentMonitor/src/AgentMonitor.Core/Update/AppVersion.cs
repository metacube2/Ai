using System.Reflection;

namespace AgentMonitor.Core.Update;

/// <summary>
/// Versionsnummer des Monitors (seit 03.12.2026). Quelle ist <c>Directory.Build.props</c> im Repo; das SDK haengt an die
/// InformationalVersion oft „+&lt;Commit&gt;“ an, das wird fuer Anzeige und Vergleich abgeschnitten.
/// </summary>
public static class AppVersion
{
    /// <summary>Praefix der Release-Tags im oeffentlichen Repo (trennt sie von den Releases anderer Werkzeuge).</summary>
    public const string TagPrefix = "agentmonitor-v";

    /// <summary>„1.4.0+abc123“ → „1.4.0“; leer bleibt leer.</summary>
    public static string Clean(string? informational)
    {
        if (string.IsNullOrWhiteSpace(informational)) return "";
        var s = informational.Trim();
        var plus = s.IndexOf('+');
        return plus >= 0 ? s[..plus] : s;
    }

    /// <summary>Commit aus „1.4.0+abc123def“ (gekuerzt auf 7 Zeichen) oder null.</summary>
    public static string? Commit(string? informational)
    {
        if (string.IsNullOrWhiteSpace(informational)) return null;
        var plus = informational.IndexOf('+');
        if (plus < 0 || plus == informational.Length - 1) return null;
        var c = informational[(plus + 1)..].Trim();
        return c.Length > 7 ? c[..7] : c;
    }

    /// <summary>
    /// Liest „1.4.0“, „v1.4.0“, „1.4“ oder „1.4.0.2“ als Zahlen (1.10 &gt; 1.9). Vorabversionen („1.5.0-beta“) und alles
    /// andere liefern false: Sie werden nie automatisch installiert.
    /// </summary>
    public static bool TryParse(string? text, out Version version)
    {
        version = new Version(0, 0);
        if (string.IsNullOrWhiteSpace(text)) return false;
        var s = Clean(text);
        if (s.StartsWith('v') || s.StartsWith('V')) s = s[1..];
        var parts = s.Split('.');
        if (parts.Length is < 2 or > 4) return false;
        var nums = new int[parts.Length];
        for (var i = 0; i < parts.Length; i++)
        {
            if (parts[i].Length == 0 || !parts[i].All(char.IsAsciiDigit) || !int.TryParse(parts[i], out nums[i])) return false;
        }
        version = nums.Length switch
        {
            2 => new Version(nums[0], nums[1], 0),
            3 => new Version(nums[0], nums[1], nums[2]),
            _ => new Version(nums[0], nums[1], nums[2], nums[3]),
        };
        return true;
    }

    /// <summary>Vergleich als Zahlen; fehlende Stellen zaehlen als 0 (1.4 == 1.4.0).</summary>
    public static int Compare(Version a, Version b) => Normalize(a).CompareTo(Normalize(b));

    private static Version Normalize(Version v) =>
        new(v.Major, v.Minor, Math.Max(0, v.Build), Math.Max(0, v.Revision));

    /// <summary>Kurzform fuer Anzeige und Dateinamen: drei Stellen, die vierte nur wenn ungleich 0.</summary>
    public static string Format(Version v) =>
        v.Revision > 0 ? $"{v.Major}.{v.Minor}.{Math.Max(0, v.Build)}.{v.Revision}" : $"{v.Major}.{v.Minor}.{Math.Max(0, v.Build)}";

    /// <summary>InformationalVersion der Assembly (z. B. des Monitors), roh.</summary>
    public static string InformationalOf(Assembly? assembly) =>
        assembly?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
        ?? assembly?.GetName().Version?.ToString()
        ?? "0.0.0";

    /// <summary>Name des Release-Zips fuer eine Version.</summary>
    public static string ZipName(string version) => $"AgentMonitor_win-x64_{version}.zip";

    /// <summary>Name der Pruefsummen-Datei neben dem Zip.</summary>
    public static string ShaName(string version) => ZipName(version) + ".sha256";
}
