using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AgentMonitor.Core;
using AgentMonitor.Core.Speech;

namespace AgentMonitor.App.Speech;

/// <summary>
/// Liest am Ende einer Antwort der Hauptsitzung die Zusammenfassung vor (seit 27.11.2026, Wunsch des Auftraggebers).
/// Laeuft ganz im Hintergrund: der Hook antwortet sofort, die Sprachausgabe folgt, eine nach der anderen.
/// Ohne Schluessel nimmt sie die Windows-Stimme; bei Fehlern des Dienstes bleibt es still (nur der Klang).
/// </summary>
public sealed class SpeechService : IDisposable
{
    private readonly Func<SpeechSettings> _settings;
    private readonly SpeechQueue _queue = new();
    private readonly SemaphoreSlim _signal = new(0);
    private readonly CancellationTokenSource _cts = new();
    private readonly Task _worker;
    private string? _fallbackVoice; // Stimme, die der Dienst statt der gewaehlten freigegeben hat (nach 403)

    public string? LastError { get; private set; }
    public DateTimeOffset? LastSpoken { get; private set; }

    public SpeechService(Func<SpeechSettings> settings)
    {
        _settings = settings;
        _worker = Task.Run(WorkAsync);
    }

    /// <summary>Vom Hook-Server: Ende einer Antwort. Unteragenten und leere Antworten werden ignoriert.</summary>
    public void OnHook(HookEvent e)
    {
        if (e.Event != "Stop" || e.AgentId is not null) return;
        var s = _settings();
        if (!s.Enabled) return;
        var text = SpeechText.Extract(e.LastAssistantMessage, s.MaxChars);
        if (text is null) return;
        Enqueue(e.SessionId, text);
    }

    /// <summary>Probe aus dem Tray-Menue.</summary>
    public void Say(string text) => Enqueue("probe-" + Guid.NewGuid().ToString("N"), text);

    private void Enqueue(string session, string text)
    {
        _queue.MaxAge = TimeSpan.FromSeconds(Math.Max(5, _settings().MaxAgeSeconds));
        _queue.Enqueue(new SpeechItem(session, text, DateTimeOffset.Now));
        _signal.Release();
    }

    /// <summary>Stimmen, die der Dienst fuer den Schluessel freigibt; bei Fehler die bekannten.</summary>
    public async Task<IReadOnlyList<string>> VoicesAsync()
    {
        var key = TtsKeyStore.Load();
        if (key is null) return SpeechSettings.KnownVoices;
        try
        {
            using var http = NewHttp(TimeSpan.FromSeconds(10));
            var list = await new TtsServiceClient(http, key).VoicesAsync(CancellationToken.None);
            return list.Count > 0 ? list : SpeechSettings.KnownVoices;
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return SpeechSettings.KnownVoices;
        }
    }

    private HttpClient NewHttp(TimeSpan timeout)
    {
        var baseUrl = _settings().BaseUrl;
        if (!baseUrl.EndsWith('/')) baseUrl += "/";
        return new HttpClient { BaseAddress = new Uri(baseUrl), Timeout = timeout };
    }

    private async Task WorkAsync()
    {
        var ct = _cts.Token;
        while (!ct.IsCancellationRequested)
        {
            try { await _signal.WaitAsync(ct); }
            catch (OperationCanceledException) { return; }

            while (_queue.TryTake(DateTimeOffset.Now, out _) is { } item)
            {
                try { await SpeakAsync(item, ct); }
                catch (OperationCanceledException) when (ct.IsCancellationRequested) { return; }
                catch (Exception ex) { LastError = ex.Message; }
            }
        }
    }

    private async Task SpeakAsync(SpeechItem item, CancellationToken ct)
    {
        var s = _settings();
        var key = TtsKeyStore.Load();
        if (key is null)
        {
            if (s.WindowsFallback) { WindowsVoice.Speak(item.Text); LastSpoken = DateTimeOffset.Now; }
            else LastError = "Kein Schlüssel für den Sprachdienst eingetragen.";
            return;
        }

        byte[] mp3;
        using (var http = NewHttp(TimeSpan.FromSeconds(Math.Max(10, s.TimeoutSeconds))))
        {
            var client = new TtsServiceClient(http, key);
            var voice = _fallbackVoice ?? s.Voice;
            try
            {
                mp3 = await client.SpeakAsync(item.Text, voice, s.Language, ct);
            }
            catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Forbidden)
            {
                // Gewaehlte Stimme fuer diesen Schluessel nicht freigegeben: einmal eine freigegebene nehmen.
                var voices = await client.VoicesAsync(ct);
                var other = voices.FirstOrDefault(v => !v.Equals(voice, StringComparison.OrdinalIgnoreCase));
                if (other is null) throw;
                _fallbackVoice = other;
                LastError = $"Stimme „{voice}“ nicht freigegeben, nehme „{other}“.";
                mp3 = await client.SpeakAsync(item.Text, other, s.Language, ct);
            }
        }
        if (_queue.HasNewer(item)) return; // waehrenddessen kam schon die naechste Antwort derselben Sitzung
        Mp3Player.PlayAndWait(mp3);
        LastSpoken = DateTimeOffset.Now;
        if (_fallbackVoice is null) LastError = null;
    }

    /// <summary>Nach einem Stimmwechsel im Tray wieder mit der gewaehlten Stimme beginnen.</summary>
    public void ResetVoiceFallback() => _fallbackVoice = null;

    public void Dispose()
    {
        _cts.Cancel();
        try { _worker.Wait(TimeSpan.FromSeconds(1)); } catch (Exception) { }
        _cts.Dispose();
    }
}

/// <summary>Spielt MP3 ueber die Windows-Multimediaschnittstelle (winmm, ohne Zusatzpaket), blockierend.</summary>
internal static class Mp3Player
{
    [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
    private static extern int mciSendString(string command, StringBuilder? buffer, int bufferSize, IntPtr callback);

    private static readonly object Lock = new();

    public static void PlayAndWait(byte[] mp3)
    {
        lock (Lock)
        {
            var path = Path.Combine(MonitorSettings.Folder, "vorlesen_letzte.mp3");
            Directory.CreateDirectory(MonitorSettings.Folder);
            File.WriteAllBytes(path, mp3);
            const string alias = "agentmonitor_tts";
            mciSendString($"close {alias}", null, 0, IntPtr.Zero);
            if (mciSendString($"open \"{path}\" type mpegvideo alias {alias}", null, 0, IntPtr.Zero) != 0) return;
            try { mciSendString($"play {alias} wait", null, 0, IntPtr.Zero); }
            finally { mciSendString($"close {alias}", null, 0, IntPtr.Zero); }
        }
    }
}

/// <summary>Lokale Windows-Stimme (SAPI) als Ersatz ohne Schluessel; bevorzugt eine deutsche Stimme.</summary>
internal static class WindowsVoice
{
    public static void Speak(string text)
    {
        try
        {
            var type = Type.GetTypeFromProgID("SAPI.SpVoice");
            if (type is null) return;
            dynamic voice = Activator.CreateInstance(type)!;
            foreach (var lang in new[] { "Language=807", "Language=407" })
            {
                dynamic tokens = voice.GetVoices(lang, "");
                if (tokens.Count > 0) { voice.Voice = tokens.Item(0); break; }
            }
            voice.Speak(text, 0); // 0 = synchron
        }
        catch (Exception) { }
    }
}
