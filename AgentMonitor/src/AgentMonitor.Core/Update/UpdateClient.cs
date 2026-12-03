using System.Net;
using System.Net.Http.Headers;

namespace AgentMonitor.Core.Update;

/// <summary>Letzte Antwort der Release-Liste, damit eine Antwort 304 (unveraendert) die alte Auswahl wiederverwendet.</summary>
public sealed class FeedCache
{
    public string? ETag { get; set; }
    public List<ReleaseInfo> Releases { get; set; } = [];
}

public sealed record FeedResult(IReadOnlyList<ReleaseInfo> Releases, bool NotModified);

/// <summary>
/// Spricht mit GitHub (seit 03.12.2026): Release-Liste ohne Token mit ETag/If-None-Match, Download von Zip und Pruefsumme.
/// Der HttpClient kommt von aussen (Standard-Proxy des Systems). Fehler werfen; der Aufrufer protokolliert still.
/// </summary>
public sealed class UpdateClient(HttpClient http, string version)
{
    /// <summary>Nur Produkt und Version, nichts ueber Benutzer oder Rechner.</summary>
    public string UserAgent { get; } = $"AgentMonitor/{version}";

    public string FeedUrl { get; init; } = ReleaseFeed.ApiUrl;

    public async Task<FeedResult> FetchAsync(FeedCache cache, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, FeedUrl);
        req.Headers.UserAgent.ParseAdd(UserAgent);
        req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        req.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
        if (!string.IsNullOrEmpty(cache.ETag) && EntityTagHeaderValue.TryParse(cache.ETag, out var tag))
            req.Headers.IfNoneMatch.Add(tag);

        using var resp = await http.SendAsync(req, HttpCompletionOption.ResponseContentRead, ct).ConfigureAwait(false);
        if (resp.StatusCode == HttpStatusCode.NotModified)
            return new FeedResult(cache.Releases, NotModified: true);
        if (!resp.IsSuccessStatusCode)
        {
            var reset = resp.Headers.TryGetValues("x-ratelimit-remaining", out var rem) && rem.FirstOrDefault() == "0" ? " (Abruflimit erreicht)" : "";
            throw new HttpRequestException($"GitHub antwortet {(int)resp.StatusCode}{reset}");
        }
        var json = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        var releases = ReleaseFeed.Parse(json);
        cache.ETag = resp.Headers.ETag?.ToString();
        cache.Releases = releases.ToList();
        return new FeedResult(releases, NotModified: false);
    }

    /// <summary>
    /// Laedt Pruefsumme und Zip nach <paramref name="updateDir"/>, prueft SHA256 und entpackt nach
    /// <c>neu_&lt;version&gt;</c>. Gibt den entpackten Ordner zurueck. Bei falscher Pruefsumme wird das Zip geloescht.
    /// </summary>
    public async Task<string> DownloadAsync(ReleaseInfo release, string updateDir, CancellationToken ct)
    {
        Directory.CreateDirectory(updateDir);
        var shaText = await GetStringAsync(release.ShaUrl, ct).ConfigureAwait(false);
        var expected = UpdatePackage.ParseShaFile(shaText, release.ZipName)
                       ?? throw new InvalidDataException("Pruefsummen-Datei unlesbar oder fuer ein anderes Zip");

        var zip = Path.Combine(updateDir, release.ZipName);
        if (!(File.Exists(zip) && UpdatePackage.VerifySha256(zip, expected)))
        {
            var part = zip + ".part";
            using (var req = new HttpRequestMessage(HttpMethod.Get, release.ZipUrl))
            {
                req.Headers.UserAgent.ParseAdd(UserAgent);
                req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/octet-stream"));
                using var resp = await http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false);
                resp.EnsureSuccessStatusCode();
                await using var src = await resp.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
                await using var dst = File.Create(part);
                await src.CopyToAsync(dst, ct).ConfigureAwait(false);
            }
            File.Move(part, zip, overwrite: true);
            if (!UpdatePackage.VerifySha256(zip, expected))
            {
                try { File.Delete(zip); } catch (IOException) { }
                throw new InvalidDataException("Pruefsumme stimmt nicht: Download verworfen");
            }
        }

        var staging = Path.Combine(updateDir, "neu_" + release.Version);
        UpdatePackage.ExtractSafely(zip, staging);
        return staging;
    }

    private async Task<string> GetStringAsync(string url, CancellationToken ct)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.UserAgent.ParseAdd(UserAgent);
        req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/octet-stream"));
        using var resp = await http.SendAsync(req, ct).ConfigureAwait(false);
        resp.EnsureSuccessStatusCode();
        return await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
    }
}
