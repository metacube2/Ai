using System.Text.Json;

namespace AgentMonitor.Core.Update;

/// <summary>Ein installierbares Release: Version, Zip und Pruefsumme (beide als Asset vorhanden).</summary>
public sealed record ReleaseInfo(
    string Tag,
    string Version,
    string ZipName,
    string ZipUrl,
    long ZipSize,
    string ShaUrl,
    string? PageUrl,
    DateTimeOffset? Published)
{
    public Version ParsedVersion => AppVersion.TryParse(Version, out var v) ? v : new Version(0, 0);
}

/// <summary>
/// Liest die Antwort von <c>GET https://api.github.com/repos/{owner}/{repo}/releases</c> (seit 03.12.2026). Das Repo enthaelt auch
/// Releases anderer Werkzeuge; gezaehlt werden nur Tags mit <see cref="AppVersion.TagPrefix"/>, keine Entwuerfe, keine
/// Vorabversionen, und nur Releases mit genau benanntem Zip und .sha256 daneben.
/// </summary>
public static class ReleaseFeed
{
    public const string Owner = "metacube2";
    public const string Repo = "Ai";

    public static string ApiUrl => $"https://api.github.com/repos/{Owner}/{Repo}/releases?per_page=100";

    /// <summary>Alle passenden Releases, hoechste Version zuerst. Unlesbares JSON gibt eine leere Liste.</summary>
    public static IReadOnlyList<ReleaseInfo> Parse(string json)
    {
        var list = new List<ReleaseInfo>();
        JsonDocument doc;
        try { doc = JsonDocument.Parse(json); }
        catch (JsonException) { return list; }
        using (doc)
        {
            if (doc.RootElement.ValueKind != JsonValueKind.Array) return list;
            foreach (var r in doc.RootElement.EnumerateArray())
            {
                if (r.ValueKind != JsonValueKind.Object) continue;
                if (Bool(r, "draft") || Bool(r, "prerelease")) continue;
                var tag = Str(r, "tag_name");
                if (tag is null || !tag.StartsWith(AppVersion.TagPrefix, StringComparison.Ordinal)) continue;
                var verText = tag[AppVersion.TagPrefix.Length..];
                if (!AppVersion.TryParse(verText, out var ver)) continue;
                var version = AppVersion.Format(ver);
                var zipName = AppVersion.ZipName(version);
                var shaName = AppVersion.ShaName(version);
                // Tag „agentmonitor-v1.4“ sucht ebenfalls „…_1.4.0.zip“; ein Zip mit dem Text aus dem Tag gilt auch.
                var altZip = AppVersion.ZipName(verText);
                string? zipUrl = null, shaUrl = null;
                long zipSize = 0;
                if (r.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
                {
                    foreach (var a in assets.EnumerateArray())
                    {
                        var name = Str(a, "name");
                        var url = Str(a, "browser_download_url");
                        if (name is null || url is null) continue;
                        if (name == zipName || name == altZip)
                        {
                            zipUrl = url;
                            zipName = name;
                            zipSize = a.TryGetProperty("size", out var sz) && sz.TryGetInt64(out var l) ? l : 0;
                        }
                        else if (name == shaName || name == altZip + ".sha256") shaUrl = url;
                    }
                }
                if (zipUrl is null || shaUrl is null) continue;
                DateTimeOffset? published = DateTimeOffset.TryParse(Str(r, "published_at"), out var p) ? p : null;
                list.Add(new ReleaseInfo(tag, version, zipName, zipUrl, zipSize, shaUrl, Str(r, "html_url"), published));
            }
        }
        return list.OrderByDescending(x => x.ParsedVersion, Comparer<Version>.Create(AppVersion.Compare)).ToList();
    }

    /// <summary>Hoechstes Release, das neuer ist als <paramref name="current"/>, sonst null.</summary>
    public static ReleaseInfo? SelectNewer(IEnumerable<ReleaseInfo> releases, Version current) =>
        releases
            .Where(r => AppVersion.Compare(r.ParsedVersion, current) > 0)
            .OrderByDescending(r => r.ParsedVersion, Comparer<Version>.Create(AppVersion.Compare))
            .FirstOrDefault();

    public static ReleaseInfo? SelectNewer(string json, Version current) => SelectNewer(Parse(json), current);

    private static bool Bool(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;

    private static string? Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
}
