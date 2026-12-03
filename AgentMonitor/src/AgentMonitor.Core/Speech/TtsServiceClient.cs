using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AgentMonitor.Core.Speech;

/// <summary>
/// Client fuer den Sprachdienst tts.ingok.ch (Qwen3-TTS auf einem eigenen Mac), uebernommen aus VideoDoku
/// (`VideoDoku.Core/Tts.cs`, Stand 17.11.2026) und auf das Noetige gekuerzt, damit das Paket ohne VideoDoku baut.
/// GET voices · POST speak {text,voice,language,format} → 200 Audio oder 202 Job · GET jobs/{id} · GET jobs/{id}/audio.
/// Authentifizierung: Authorization: Bearer &lt;Schluessel&gt;.
/// </summary>
public sealed class TtsServiceClient
{
    public const string DefaultBaseUrl = "https://tts.ingok.ch/api/tts/v1/";

    private readonly HttpClient _http;
    private readonly TimeSpan _pollInterval;

    public TtsServiceClient(HttpClient http, string apiKey, TimeSpan? pollInterval = null)
    {
        _http = http;
        _http.BaseAddress ??= new Uri(DefaultBaseUrl);
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", NormalizeKey(apiKey));
        _pollInterval = pollInterval ?? TimeSpan.FromSeconds(2);
    }

    /// <summary>
    /// Bereinigt einen eingefuegten Schluessel: Leerraum und unsichtbare Zeichen weg, ein mitkopierter Name wie
    /// „video-doku=“ wird entfernt (die Schluessel sind base64url ohne „=“), Anfuehrungszeichen weg.
    /// </summary>
    public static string NormalizeKey(string raw)
    {
        var k = new string(raw.Where(c => !char.IsWhiteSpace(c) && c != '﻿' && c != '​' && c != '‌' && c != '‍').ToArray());
        var eq = k.IndexOf('=');
        if (eq > 0 && k[..eq].All(c => char.IsLetterOrDigit(c) || c is '-' or '_')) k = k[(eq + 1)..];
        return k.Trim('"', '\'');
    }

    /// <summary>Stimmen, die fuer diesen Schluessel freigegeben sind (Ids).</summary>
    public async Task<IReadOnlyList<string>> VoicesAsync(CancellationToken ct)
    {
        using var resp = await _http.GetAsync("voices", ct);
        await EnsureOk(resp, ct);
        return ParseVoices(await resp.Content.ReadAsStringAsync(ct));
    }

    /// <summary>Toleriert ["horst", …] und {"voices":[{"id":"horst","name":"Horst"}, …]}.</summary>
    public static IReadOnlyList<string> ParseVoices(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var arr = root.ValueKind == JsonValueKind.Array ? root
            : root.ValueKind == JsonValueKind.Object && root.TryGetProperty("voices", out var v) ? v : default;
        var list = new List<string>();
        if (arr.ValueKind != JsonValueKind.Array) return list;
        foreach (var e in arr.EnumerateArray())
        {
            if (e.ValueKind == JsonValueKind.String && e.GetString() is { Length: > 0 } s) list.Add(s);
            else if (e.ValueKind == JsonValueKind.Object && e.TryGetProperty("id", out var id) && id.GetString() is { Length: > 0 } sid) list.Add(sid);
        }
        return list;
    }

    /// <summary>Spricht den Text; liefert MP3-Bytes.</summary>
    public async Task<byte[]> SpeakAsync(string text, string voice, string language, CancellationToken ct)
    {
        using var resp = await _http.PostAsJsonAsync("speak", new SpeakRequest(text, voice, language, "mp3"), ct);
        if (resp.StatusCode == HttpStatusCode.Accepted)
        {
            var job = await resp.Content.ReadFromJsonAsync<JobInfo>(ct)
                      ?? throw new InvalidOperationException("Sprachdienst: Antwort 202 ohne Job-ID.");
            return await WaitForJobAsync(job.Id ?? job.JobId ?? throw new InvalidOperationException("Sprachdienst: Job-ID fehlt."), ct);
        }
        await EnsureOk(resp, ct);
        return await resp.Content.ReadAsByteArrayAsync(ct);
    }

    private async Task<byte[]> WaitForJobAsync(string id, CancellationToken ct)
    {
        while (true)
        {
            await Task.Delay(_pollInterval, ct);
            using var st = await _http.GetAsync($"jobs/{Uri.EscapeDataString(id)}", ct);
            await EnsureOk(st, ct);
            var info = await st.Content.ReadFromJsonAsync<JobInfo>(ct);
            var status = info?.Status?.ToLowerInvariant();
            if (status is "done" or "finished" or "completed" or "fertig")
            {
                using var audio = await _http.GetAsync($"jobs/{Uri.EscapeDataString(id)}/audio", ct);
                await EnsureOk(audio, ct);
                return await audio.Content.ReadAsByteArrayAsync(ct);
            }
            if (status is "failed" or "error" or "fehler")
                throw new InvalidOperationException($"Sprachdienst: Auftrag fehlgeschlagen ({info?.Error ?? "ohne Angabe"}).");
        }
    }

    private static async Task EnsureOk(HttpResponseMessage resp, CancellationToken ct)
    {
        if (resp.IsSuccessStatusCode) return;
        var detail = "";
        try { detail = (await resp.Content.ReadAsStringAsync(ct)).Trim(); } catch (Exception) { }
        if (detail.Length > 200) detail = detail[..200];
        var msg = resp.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "Schlüssel fehlt oder ist ungültig (401).",
            HttpStatusCode.Forbidden => "Diese Stimme ist für den Schlüssel nicht freigegeben (403).",
            HttpStatusCode.RequestEntityTooLarge => "Text zu lang (413).",
            (HttpStatusCode)429 => "Zu viele Anfragen (429).",
            _ => $"HTTP {(int)resp.StatusCode}.",
        };
        throw new HttpRequestException($"Sprachdienst: {msg} {detail}".Trim(), null, resp.StatusCode);
    }

    private sealed record SpeakRequest(
        [property: JsonPropertyName("text")] string Text,
        [property: JsonPropertyName("voice")] string Voice,
        [property: JsonPropertyName("language")] string Language,
        [property: JsonPropertyName("format")] string Format);

    private sealed class JobInfo
    {
        [JsonPropertyName("id")] public string? Id { get; set; }
        [JsonPropertyName("job_id")] public string? JobId { get; set; }
        [JsonPropertyName("status")] public string? Status { get; set; }
        [JsonPropertyName("error")] public string? Error { get; set; }
    }
}
