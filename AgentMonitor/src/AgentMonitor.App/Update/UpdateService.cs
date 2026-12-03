using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;
using AgentMonitor.Core;
using AgentMonitor.Core.Update;

namespace AgentMonitor.App.Update;

/// <summary>Was der Monitor zwischen zwei Starts ueber Updates weiss: update\zustand.json.</summary>
public sealed class UpdateState
{
    public FeedCache Feed { get; set; } = new();
    public DateTimeOffset? LastCheck { get; set; }
    public string? LastError { get; set; }
    /// <summary>Diese Version ist beim Installieren gescheitert (Rueckfall); automatisch nicht noch einmal versuchen.</summary>
    public string? FailedVersion { get; set; }
}

/// <summary>
/// Auto-Update ueber GitHub Releases (seit 03.12.2026). Prueft 2 Minuten nach dem Start und dann alle
/// 6 Stunden, laedt ein neueres Release nach %LOCALAPPDATA%\AgentMonitor\update, prueft SHA256, entpackt und installiert,
/// sobald keine Claude-Sitzung arbeitet. Installiert wird vom Helfer AgentMonitorUpdater.exe aus dem entpackten Release,
/// waehrend der Monitor beendet ist. Fehler (offline, Abruflimit) landen still in update\update.log.
/// </summary>
public sealed class UpdateService : IDisposable
{
    public static readonly TimeSpan FirstCheckDelay = TimeSpan.FromMinutes(2);
    public static readonly TimeSpan CheckInterval = TimeSpan.FromHours(6);

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(15) };

    private readonly Func<UpdateSettings> _settings;
    private readonly Action _saveSettings;
    private readonly Func<int> _port;
    private readonly MonitorState _state;
    private readonly Func<DateTimeOffset?> _lastHook;
    private readonly Func<bool> _mailBusy;
    private readonly Dispatcher _dispatcher;
    private readonly DispatcherTimer _timer;
    private readonly UpdateClient _client;
    private UpdateState _persist;
    private DateTimeOffset _nextCheck;
    private int _working; // 0 = frei, 1 = Pruefung/Download laeuft
    private ReleaseInfo? _available;
    private string? _readyDir;
    private bool _installing;

    public static string Root => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AgentMonitor");
    public static string UpdateDir => Path.Combine(Root, "update");
    private static string StatePath => Path.Combine(UpdateDir, "zustand.json");
    private static string OutcomePath => Path.Combine(UpdateDir, "ergebnis.json");
    private static string LogPath => Path.Combine(UpdateDir, "update.log");

    /// <summary>Eigene Version ohne Commit, z. B. „1.4.0“.</summary>
    public string CurrentVersion { get; }

    /// <summary>Anzeige mit Commit, z. B. „1.4.0 (abc1234)“.</summary>
    public string CurrentDisplay { get; }

    /// <summary>Kurzstand fuer Tray und Fenster.</summary>
    public string Status { get; private set; } = "noch nicht geprüft";

    /// <summary>Kurzer Hinweis fuer die Fusszeile, leer wenn nichts ansteht.</summary>
    public string FooterHint { get; private set; } = "";

    public ReleaseInfo? Available => _available;

    /// <summary>Installiert nur die Fassung unter %LOCALAPPDATA%\AgentMonitor\app (nie einen Entwicklungsstand).</summary>
    public bool IsInstalledCopy { get; }

    /// <summary>Meldung fuer den Tray (Titel, Text).</summary>
    public event Action<string, string>? Notify;

    public event Action? Changed;

    /// <summary>Der Helfer laeuft; die App muss sich jetzt beenden.</summary>
    public event Action? ExitRequested;

    public UpdateService(Func<UpdateSettings> settings, Action saveSettings, Func<int> port, MonitorState state,
        Func<DateTimeOffset?> lastHook, Func<bool> mailBusy, Dispatcher dispatcher)
    {
        _settings = settings;
        _saveSettings = saveSettings;
        _port = port;
        _state = state;
        _lastHook = lastHook;
        _mailBusy = mailBusy;
        _dispatcher = dispatcher;

        var info = AppVersion.InformationalOf(typeof(UpdateService).Assembly);
        CurrentVersion = AppVersion.Clean(info);
        CurrentDisplay = AppVersion.Commit(info) is { } c ? $"{CurrentVersion} ({c})" : CurrentVersion;
        _client = new UpdateClient(Http, CurrentVersion);

        var appDir = Path.GetFullPath(AppContext.BaseDirectory).TrimEnd('\\');
        IsInstalledCopy = string.Equals(appDir, Path.Combine(Root, UpdatePackage.AppFolder), StringComparison.OrdinalIgnoreCase);

        _persist = LoadState();
        _nextCheck = DateTimeOffset.Now + FirstCheckDelay;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
        _timer.Tick += (_, _) => Tick();
    }

    public void Start()
    {
        ReportOutcome();
        if (!_settings().Check) SetStatus("automatische Prüfung aus", "");
        else SetStatus($"erste Prüfung in {FirstCheckDelay.TotalMinutes:0} Minuten", "");
        _timer.Start();
    }

    public void Dispose() => _timer.Stop();

    private void Tick()
    {
        var now = DateTimeOffset.Now;
        if (_settings().Check && now >= _nextCheck)
        {
            _nextCheck = now + CheckInterval;
            _ = CheckAsync(manual: false);
        }
        // Eine Version, deren Installation schon einmal scheiterte, nie automatisch (auch nicht nach „Nach Updates suchen“):
        // sonst Schleife aus Laden, Beenden, Scheitern.
        if (_readyDir is not null && _available is not null && _settings().AutoInstall && !_installing &&
            !string.Equals(_available.Version, _persist.FailedVersion, StringComparison.Ordinal))
            TryInstall(manual: false);
    }

    /// <summary>Tray „Nach Updates suchen“: sofort pruefen, auch wenn die automatische Pruefung aus ist.</summary>
    public Task CheckNowAsync() => CheckAsync(manual: true);

    private async Task CheckAsync(bool manual)
    {
        if (Interlocked.Exchange(ref _working, 1) == 1) return;
        try
        {
            SetStatus("prüfe …", FooterHint);
            CleanupOldStaging();
            FeedResult feed;
            using (var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30)))
                feed = await _client.FetchAsync(_persist.Feed, cts.Token).ConfigureAwait(false);
            _persist.LastCheck = DateTimeOffset.Now;
            _persist.LastError = null;
            SaveState();

            AppVersion.TryParse(CurrentVersion, out var current);
            var newer = ReleaseFeed.SelectNewer(feed.Releases, current);
            if (newer is null)
            {
                _available = null;
                _readyDir = null;
                Log($"Kein neueres Release (aktuell {CurrentVersion}, {feed.Releases.Count} Release(s) mit {AppVersion.TagPrefix}" +
                    $"{(feed.NotModified ? ", unverändert seit letzter Abfrage" : "")})");
                SetStatus($"aktuell (geprüft {DateTimeOffset.Now:HH:mm})", "");
                if (manual) RaiseNotify("Agenten-Monitor", $"Kein Update: {CurrentVersion} ist aktuell.");
                return;
            }

            _available = newer;
            Log($"Release {newer.Version} gefunden ({newer.Tag})");
            if (!manual && string.Equals(_persist.FailedVersion, newer.Version, StringComparison.Ordinal))
            {
                SetStatus($"Update {newer.Version} war fehlgeschlagen; nur von Hand installieren", $"Update {newer.Version} fehlgeschlagen");
                return;
            }
            if (!_settings().AutoInstall && !manual)
            {
                SetStatus($"Update {newer.Version} verfügbar (Tray › Update › Jetzt installieren)", $"Update {newer.Version} verfügbar");
                RaiseNotify("Agenten-Monitor", $"Update {newer.Version} verfügbar. Installieren im Tray unter Update.");
                return;
            }
            if (!IsInstalledCopy)
            {
                SetStatus($"Update {newer.Version} verfügbar (dieser Monitor läuft nicht aus {Path.Combine(Root, "app")})",
                    $"Update {newer.Version} verfügbar");
                return;
            }
            await DownloadAsync(newer).ConfigureAwait(false);
            if (string.Equals(_persist.FailedVersion, newer.Version, StringComparison.Ordinal))
                SetStatus($"Update {newer.Version} bereit; scheiterte schon einmal, nur von Hand (Jetzt installieren)", $"Update {newer.Version} bereit");
            if (manual && _readyDir is not null && !_settings().AutoInstall)
                RaiseNotify("Agenten-Monitor", $"Update {newer.Version} bereit. Installieren im Tray unter Update.");
        }
        catch (Exception ex)
        {
            _persist.LastError = ex.Message;
            SaveState();
            Log("Prüfung fehlgeschlagen: " + ex.Message);
            SetStatus($"Prüfung fehlgeschlagen ({Short(ex.Message)})", FooterHint);
            if (manual) RaiseNotify("Agenten-Monitor", "Update-Prüfung fehlgeschlagen: " + Short(ex.Message));
        }
        finally
        {
            Interlocked.Exchange(ref _working, 0);
            _ = _dispatcher.BeginInvoke(() => Changed?.Invoke());
        }
    }

    private async Task DownloadAsync(ReleaseInfo release)
    {
        SetStatus($"lade Update {release.Version} …", $"lade Update {release.Version}");
        Log($"Lade {release.ZipName} ({release.ZipSize / 1024 / 1024} MB)");
        using var cts = new CancellationTokenSource(TimeSpan.FromMinutes(20));
        _readyDir = await _client.DownloadAsync(release, UpdateDir, cts.Token).ConfigureAwait(false);
        Log($"Update {release.Version} geprüft (SHA256) und entpackt nach {_readyDir}");
        SetStatus($"Update {release.Version} bereit, installiert sich, sobald keine Sitzung arbeitet", $"Update {release.Version} bereit");
    }

    /// <summary>Tray „Jetzt installieren“: laedt bei Bedarf und installiert; fragt nicht nach dem Ruhezustand.</summary>
    public async Task InstallNowAsync()
    {
        if (!IsInstalledCopy)
        {
            RaiseNotify("Agenten-Monitor", $"Update nur für die Fassung unter {Path.Combine(Root, "app")}.");
            return;
        }
        if (_available is null) await CheckAsync(manual: true);
        if (_available is null) return;
        if (_readyDir is null)
        {
            if (Interlocked.Exchange(ref _working, 1) == 1) return;
            try { await DownloadAsync(_available); }
            catch (Exception ex)
            {
                Log("Download fehlgeschlagen: " + ex.Message);
                SetStatus($"Download fehlgeschlagen ({Short(ex.Message)})", FooterHint);
                RaiseNotify("Agenten-Monitor", "Download fehlgeschlagen: " + Short(ex.Message));
                return;
            }
            finally { Interlocked.Exchange(ref _working, 0); }
        }
        _dispatcher.Invoke(() => TryInstall(manual: true));
    }

    private void TryInstall(bool manual)
    {
        if (_readyDir is null || _available is null || _installing) return;
        if (!manual)
        {
            var gate = UpdatePolicy.Decide(_state.Activity(), _lastHook(), _mailBusy(), DateTimeOffset.Now);
            if (!gate.Allowed)
            {
                SetStatus($"Update {_available.Version} bereit, wartet ({gate.Reason})", $"Update {_available.Version} bereit");
                return;
            }
        }
        var helper = Path.Combine(_readyDir, UpdatePackage.AppFolder, UpdatePackage.HelperExe);
        if (!File.Exists(helper))
        {
            Log("Helfer fehlt im entpackten Release: " + helper);
            _readyDir = null;
            return;
        }
        try
        {
            var psi = new ProcessStartInfo(helper)
            {
                // ShellExecute: keine geerbten Handles (der Port des Empfangs muss mit dem Monitor frei werden), kein Fenster.
                UseShellExecute = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                WorkingDirectory = UpdateDir,
                Arguments = string.Join(' ',
                    "--installiere",
                    "--pid", Environment.ProcessId.ToString(),
                    "--ziel", Quote(Root),
                    "--quelle", Quote(_readyDir),
                    "--alt", CurrentVersion,
                    "--neu", _available.Version,
                    "--port", _port().ToString()),
            };
            Process.Start(psi)?.Dispose();
            _installing = true;
            Log($"Helfer gestartet, Monitor beendet sich für Update {_available.Version}");
            ExitRequested?.Invoke();
        }
        catch (Exception ex)
        {
            Log("Helfer nicht gestartet: " + ex.Message);
            SetStatus($"Update {_available.Version}: Helfer nicht gestartet ({Short(ex.Message)})", FooterHint);
        }
    }

    /// <summary>Ergebnis des letzten Helferlaufs einmal melden; nach einem Rueckfall die Version sperren.</summary>
    private void ReportOutcome()
    {
        try
        {
            if (!File.Exists(OutcomePath)) return;
            var o = JsonSerializer.Deserialize<UpdateOutcome>(File.ReadAllText(OutcomePath));
            if (o is null || o.Reported) return;
            o.Reported = true;
            File.WriteAllText(OutcomePath, JsonSerializer.Serialize(o, UpdateOutcome.Json));
            if (o.Success)
            {
                Log($"Gestartet nach Update {o.OldVersion} -> {o.Version} (laufende Version {CurrentVersion})");
                RaiseNotify("Agenten-Monitor", $"Update {o.Version} installiert.");
                SetStatus($"Update {o.Version} installiert ({o.Time:dd.MM. HH:mm})", "");
            }
            else
            {
                // Jeder Fehlschlag sperrt die Version fuer das automatische Installieren (auch ohne Rueckfall, z. B. volle
                // Platte bei der Sicherung), sonst laedt und beendet sich der Monitor immer wieder. Von Hand geht es weiter.
                _persist.FailedVersion = o.Version;
                SaveState();
                RaiseNotify("Agenten-Monitor", o.Message);
                SetStatus(o.Message, "");
            }
        }
        catch (Exception ex)
        {
            Log("Ergebnis unlesbar: " + ex.Message);
        }
    }

    /// <summary>Alte entpackte Releases und Zips wegraeumen (der Helfer laeuft dann laengst nicht mehr).</summary>
    private void CleanupOldStaging()
    {
        try
        {
            if (!Directory.Exists(UpdateDir)) return;
            foreach (var d in Directory.EnumerateDirectories(UpdateDir, "neu_*"))
            {
                if (_readyDir is not null && string.Equals(Path.GetFullPath(d), Path.GetFullPath(_readyDir), StringComparison.OrdinalIgnoreCase)) continue;
                try { Directory.Delete(d, recursive: true); } catch (Exception) { }
            }
            foreach (var f in Directory.EnumerateFiles(UpdateDir, "AgentMonitor_win-x64_*"))
            {
                if (_available is not null && Path.GetFileName(f).StartsWith(_available.ZipName, StringComparison.OrdinalIgnoreCase)) continue;
                try { File.Delete(f); } catch (Exception) { }
            }
        }
        catch (Exception)
        {
        }
    }

    public void SetCheck(bool on)
    {
        _settings().Check = on;
        _saveSettings();
        if (on) _nextCheck = DateTimeOffset.Now + TimeSpan.FromSeconds(30);
        SetStatus(on ? "automatische Prüfung an" : "automatische Prüfung aus", FooterHint);
    }

    public void SetAutoInstall(bool on)
    {
        _settings().AutoInstall = on;
        _saveSettings();
        Changed?.Invoke();
    }

    private void SetStatus(string status, string footer)
    {
        Status = status;
        FooterHint = footer;
        _dispatcher.BeginInvoke(() => Changed?.Invoke());
    }

    private void RaiseNotify(string title, string text) => _dispatcher.BeginInvoke(() => Notify?.Invoke(title, text));

    private static string Short(string s) => s.Length > 90 ? s[..90] + " …" : s;

    private static string Quote(string s) => "\"" + s.TrimEnd('\\') + "\"";

    private static UpdateState LoadState()
    {
        try
        {
            if (File.Exists(StatePath)) return JsonSerializer.Deserialize<UpdateState>(File.ReadAllText(StatePath)) ?? new();
        }
        catch (Exception)
        {
        }
        return new();
    }

    private void SaveState()
    {
        try
        {
            Directory.CreateDirectory(UpdateDir);
            File.WriteAllText(StatePath, JsonSerializer.Serialize(_persist, UpdateOutcome.Json));
        }
        catch (Exception)
        {
        }
    }

    public static void Log(string line)
    {
        try
        {
            Directory.CreateDirectory(UpdateDir);
            if (File.Exists(LogPath) && new FileInfo(LogPath).Length > 512 * 1024) File.Move(LogPath, LogPath + ".alt", overwrite: true);
            File.AppendAllText(LogPath, $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss} [Monitor] {line}{Environment.NewLine}");
        }
        catch (Exception)
        {
        }
    }
}
