using System.IO.Compression;
using System.Net;
using System.Text;
using AgentMonitor.Core;
using AgentMonitor.Core.Update;

namespace AgentMonitor.Tests;

/// <summary>Auto-Update ueber GitHub Releases (seit 03.12.2026).</summary>
public class UpdateTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 12, 0, 0, TimeSpan.FromHours(1));
    private readonly string _tmp = Path.Combine(Path.GetTempPath(), "am-update-test-" + Guid.NewGuid().ToString("N"));

    public UpdateTests() => Directory.CreateDirectory(_tmp);

    public void Dispose()
    {
        try { Directory.Delete(_tmp, recursive: true); } catch (IOException) { }
    }

    // ------------------------------------------------------------------ Version

    [Theory]
    [InlineData("1.4.0+abc123def456", "1.4.0")]
    [InlineData("1.4.0", "1.4.0")]
    [InlineData(" 2.0.1 ", "2.0.1")]
    [InlineData("", "")]
    public void Version_ohne_Commit(string raw, string expected) => Assert.Equal(expected, AppVersion.Clean(raw));

    [Fact]
    public void Version_Commit_gekuerzt()
    {
        Assert.Equal("abc123d", AppVersion.Commit("1.4.0+abc123def456"));
        Assert.Null(AppVersion.Commit("1.4.0"));
    }

    [Theory]
    [InlineData("1.10.0", "1.9.0", 1)]
    [InlineData("1.4.0", "1.4", 0)]
    [InlineData("v1.4.1", "1.4.0", 1)]
    [InlineData("1.4.0", "1.4.0.1", -1)]
    [InlineData("2.0.0", "1.99.99", 1)]
    public void Versionsvergleich_als_Zahlen(string a, string b, int sign)
    {
        Assert.True(AppVersion.TryParse(a, out var va));
        Assert.True(AppVersion.TryParse(b, out var vb));
        Assert.Equal(sign, Math.Sign(AppVersion.Compare(va, vb)));
    }

    [Theory]
    [InlineData("1.5.0-beta")]
    [InlineData("1")]
    [InlineData("eins.zwei")]
    [InlineData("1..2")]
    [InlineData("")]
    public void Vorabversion_und_Unsinn_sind_keine_Version(string text) => Assert.False(AppVersion.TryParse(text, out _));

    [Fact]
    public void Eigene_Version_kommt_aus_Directory_Build_props()
    {
        var info = AppVersion.InformationalOf(typeof(AppVersion).Assembly);
        Assert.True(AppVersion.TryParse(info, out var v), info);
        Assert.True(AppVersion.Compare(v, new Version(1, 4, 0)) >= 0);
    }

    // ------------------------------------------------------------------ Release-Auswahl

    /// <summary>Gekuerzte Antwort von GET /repos/metacube2/Ai/releases (Feldnamen wie bei GitHub).</summary>
    private const string Feed = """
        [
          {"tag_name":"dashboard-2026-12-01","name":"Dashboard","draft":false,"prerelease":false,"published_at":"2026-12-01T10:00:00Z",
           "assets":[{"name":"AgentMonitor_win-x64_9.9.9.zip","browser_download_url":"https://x/fremd.zip","size":1}]},
          {"tag_name":"agentmonitor-v1.6.0","draft":true,"prerelease":false,
           "assets":[{"name":"AgentMonitor_win-x64_1.6.0.zip","browser_download_url":"https://x/160.zip","size":1},
                     {"name":"AgentMonitor_win-x64_1.6.0.zip.sha256","browser_download_url":"https://x/160.sha256","size":1}]},
          {"tag_name":"agentmonitor-v1.5.0","draft":false,"prerelease":true,
           "assets":[{"name":"AgentMonitor_win-x64_1.5.0.zip","browser_download_url":"https://x/150.zip","size":1},
                     {"name":"AgentMonitor_win-x64_1.5.0.zip.sha256","browser_download_url":"https://x/150.sha256","size":1}]},
          {"tag_name":"agentmonitor-v1.4.9","draft":false,"prerelease":false,
           "assets":[{"name":"AgentMonitor_win-x64_1.4.9.zip","browser_download_url":"https://x/149.zip","size":1}]},
          {"tag_name":"agentmonitor-v1.4.2","draft":false,"prerelease":false,"html_url":"https://github.com/x/142",
           "published_at":"2026-12-02T08:00:00Z",
           "assets":[{"name":"AgentMonitor_win-x64_1.4.2.zip","browser_download_url":"https://x/142.zip","size":83886080},
                     {"name":"AgentMonitor_win-x64_1.4.2.zip.sha256","browser_download_url":"https://x/142.sha256","size":90}]},
          {"tag_name":"agentmonitor-v1.4.10","draft":false,"prerelease":false,
           "assets":[{"name":"AgentMonitor_win-x64_1.4.10.zip","browser_download_url":"https://x/1410.zip","size":2},
                     {"name":"AgentMonitor_win-x64_1.4.10.zip.sha256","browser_download_url":"https://x/1410.sha256","size":2}]},
          {"tag_name":"agentmonitor-v1.3.0","draft":false,"prerelease":false,
           "assets":[{"name":"AgentMonitor_win-x64_1.3.0.zip","browser_download_url":"https://x/130.zip","size":1},
                     {"name":"AgentMonitor_win-x64_1.3.0.zip.sha256","browser_download_url":"https://x/130.sha256","size":1}]}
        ]
        """;

    [Fact]
    public void Release_Auswahl_nur_Praefix_ohne_Entwurf_Vorab_und_ohne_fehlende_Pruefsumme()
    {
        var all = ReleaseFeed.Parse(Feed);
        Assert.Equal(["1.4.10", "1.4.2", "1.3.0"], all.Select(r => r.Version));

        var pick = ReleaseFeed.SelectNewer(Feed, new Version(1, 4, 0))!;
        Assert.Equal("agentmonitor-v1.4.10", pick.Tag); // 1.4.10 > 1.4.2 (Zahlen, nicht Text)
        Assert.Equal("https://x/1410.zip", pick.ZipUrl);
        Assert.Equal("https://x/1410.sha256", pick.ShaUrl);
    }

    [Fact]
    public void Release_Auswahl_nichts_wenn_eigene_Version_gleich_oder_hoeher()
    {
        Assert.Null(ReleaseFeed.SelectNewer(Feed, new Version(1, 4, 10)));
        Assert.Null(ReleaseFeed.SelectNewer(Feed, new Version(2, 0, 0)));
        Assert.Equal("1.4.2", ReleaseFeed.Parse(Feed).Single(r => r.Version == "1.4.2").Version);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{}")]
    [InlineData("kein json")]
    [InlineData("""{"message":"API rate limit exceeded"}""")]
    public void Release_Auswahl_unlesbare_Antwort_gibt_nichts(string json) => Assert.Empty(ReleaseFeed.Parse(json));

    [Fact]
    public async Task Feed_mit_ETag_nutzt_bei_304_die_letzte_Antwort()
    {
        var handler = new FakeHandler();
        handler.Responses.Enqueue(() =>
        {
            var r = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Feed, Encoding.UTF8, "application/json") };
            r.Headers.ETag = new System.Net.Http.Headers.EntityTagHeaderValue("\"abc\"");
            return r;
        });
        handler.Responses.Enqueue(() => new HttpResponseMessage(HttpStatusCode.NotModified));
        var client = new UpdateClient(new HttpClient(handler), "1.4.0");
        var cache = new FeedCache();

        var first = await client.FetchAsync(cache, CancellationToken.None);
        var second = await client.FetchAsync(cache, CancellationToken.None);

        Assert.False(first.NotModified);
        Assert.True(second.NotModified);
        Assert.Equal(3, second.Releases.Count);
        Assert.Equal("\"abc\"", cache.ETag);
        Assert.Null(handler.Requests[0].IfNoneMatch);
        Assert.Equal("\"abc\"", handler.Requests[1].IfNoneMatch);
        Assert.All(handler.Requests, r => Assert.Equal("AgentMonitor/1.4.0", r.UserAgent)); // nur Produkt und Version
        Assert.Contains("per_page=100", handler.Requests[0].Url);
    }

    [Fact]
    public async Task Feed_Abruflimit_wirft_mit_Hinweis()
    {
        var handler = new FakeHandler();
        handler.Responses.Enqueue(() =>
        {
            var r = new HttpResponseMessage(HttpStatusCode.Forbidden);
            r.Headers.Add("x-ratelimit-remaining", "0");
            return r;
        });
        var client = new UpdateClient(new HttpClient(handler), "1.4.0");
        var ex = await Assert.ThrowsAsync<HttpRequestException>(() => client.FetchAsync(new FeedCache(), CancellationToken.None));
        Assert.Contains("Abruflimit", ex.Message);
    }

    // ------------------------------------------------------------------ Pruefsumme und Entpacken

    [Fact]
    public void Pruefsumme_lesen_und_pruefen()
    {
        var file = Path.Combine(_tmp, "AgentMonitor_win-x64_1.4.2.zip");
        File.WriteAllText(file, "Inhalt");
        var hash = UpdatePackage.Sha256Hex(file);

        Assert.Equal(hash, UpdatePackage.ParseShaFile(hash.ToUpperInvariant() + "  AgentMonitor_win-x64_1.4.2.zip\n", "AgentMonitor_win-x64_1.4.2.zip"));
        Assert.Equal(hash, UpdatePackage.ParseShaFile(hash, "AgentMonitor_win-x64_1.4.2.zip"));
        Assert.Null(UpdatePackage.ParseShaFile(hash + "  anderes.zip", "AgentMonitor_win-x64_1.4.2.zip"));
        Assert.Null(UpdatePackage.ParseShaFile("kaputt", "x.zip"));

        Assert.True(UpdatePackage.VerifySha256(file, hash.ToUpperInvariant()));
        Assert.False(UpdatePackage.VerifySha256(file, new string('0', 64)));
        File.AppendAllText(file, "!");
        Assert.False(UpdatePackage.VerifySha256(file, hash));
    }

    [Fact]
    public void Entpacken_lehnt_Pfade_ausserhalb_ab()
    {
        var zip = MakeZip(("app/AgentMonitor.exe", "x"u8.ToArray()), ("../boese.txt", "x"u8.ToArray()));
        Assert.Throws<InvalidDataException>(() => UpdatePackage.ExtractSafely(zip, Path.Combine(_tmp, "ziel")));
        Assert.False(File.Exists(Path.Combine(_tmp, "boese.txt")));
    }

    [Fact]
    public void Entpacken_verlangt_Monitor_und_Helfer()
    {
        var ok = MakeZip(("app/AgentMonitor.exe", "x"u8.ToArray()), ("app/AgentMonitorUpdater.exe", "x"u8.ToArray()),
            ("werkzeug/ampel.exe", "x"u8.ToArray()));
        UpdatePackage.ExtractSafely(ok, Path.Combine(_tmp, "ok"));
        Assert.True(File.Exists(Path.Combine(_tmp, "ok", "werkzeug", "ampel.exe")));

        var ohneHelfer = MakeZip(("app/AgentMonitor.exe", "x"u8.ToArray()));
        Assert.Throws<InvalidDataException>(() => UpdatePackage.ExtractSafely(ohneHelfer, Path.Combine(_tmp, "nein")));
    }

    // ------------------------------------------------------------------ Nur bei ruhenden Sitzungen

    [Fact]
    public void Installiert_nur_wenn_keine_Sitzung_arbeitet()
    {
        var quiet = new[] { new SessionActivity("a", false, Now.AddMinutes(-30)) };
        Assert.True(UpdatePolicy.Decide(quiet, Now.AddMinutes(-10), mailBusy: false, Now).Allowed);

        var busy = new[] { new SessionActivity("a", false, Now.AddMinutes(-30)), new SessionActivity("b", true, Now.AddMinutes(-20)) };
        var gate = UpdatePolicy.Decide(busy, Now.AddMinutes(-20), mailBusy: false, Now);
        Assert.False(gate.Allowed);
        Assert.Contains("arbeitet", gate.Reason);
    }

    [Fact]
    public void Wartet_kurz_nach_dem_letzten_Ereignis_und_waehrend_des_Mailabrufs()
    {
        var quiet = new[] { new SessionActivity("a", false, Now.AddMinutes(-1)) };
        Assert.False(UpdatePolicy.Decide(quiet, Now.AddMinutes(-1), false, Now).Allowed);
        Assert.True(UpdatePolicy.Decide(quiet, Now.AddMinutes(-4), false, Now).Allowed);
        Assert.False(UpdatePolicy.Decide(quiet, Now.AddMinutes(-4), mailBusy: true, Now).Allowed);
        Assert.True(UpdatePolicy.Decide([], null, false, Now).Allowed);
    }

    [Fact]
    public void Haengengebliebene_Sitzung_haelt_das_Update_nicht_ewig_auf()
    {
        var stale = new[] { new SessionActivity("alt", true, Now - UpdatePolicy.StaleBusy - TimeSpan.FromMinutes(1)) };
        Assert.True(UpdatePolicy.Decide(stale, Now - UpdatePolicy.StaleBusy, false, Now).Allowed);
    }

    [Fact]
    public void Aktivitaet_zaehlt_auch_ausgeblendete_Sitzungen()
    {
        var m = new MonitorState();
        m.Apply(Ev("UserPromptSubmit", "s1"), Now);
        m.Apply(Ev("UserPromptSubmit", "s2"), Now);
        m.HideSession("s2");
        m.Apply(Ev("PreToolUse", "s2", ""","tool_name":"Bash","tool_use_id":"t1","tool_input":{"command":"dotnet test"}"""), Now.AddSeconds(5));
        m.HideSession("s2");

        Assert.Equal(2, m.Activity().Count);
        Assert.True(m.Activity().Single(a => a.Id == "s1").Busy);
        Assert.False(UpdatePolicy.Decide(m.Activity(), Now, false, Now.AddMinutes(10)).Allowed);
    }

    private static HookEvent Ev(string name, string session, string extra = "") =>
        HookEvent.Parse($"{{\"hook_event_name\":\"{name}\",\"session_id\":\"{session}\",\"cwd\":\"C:\\\\repo\\\\P\"{extra}}}")!;

    // ------------------------------------------------------------------ Installation und Rueckfall

    private const string Root = @"C:\Daten\AgentMonitor";
    private const string Src = @"C:\Daten\AgentMonitor\update\neu_1.4.2";

    private static FakeHost Einrichtung()
    {
        var h = new FakeHost();
        h.Files[$@"{Root}\app\AgentMonitor.exe"] = "alt-exe";
        h.Files[$@"{Root}\app\AgentMonitor.dll"] = "alt-dll";
        h.Files[$@"{Root}\app\AgentMonitorStatus.exe"] = "alt-status";
        h.Files[$@"{Root}\app\mail-analyse-vorlage.txt"] = "eigene Vorlage";
        h.Files[$@"{Root}\werkzeug\ampel.exe"] = "alt-ampel";
        h.Files[$@"{Root}\ampel\ampel.json"] = "Daten";
        h.Files[$@"{Src}\app\AgentMonitor.exe"] = "neu-exe";
        h.Files[$@"{Src}\app\AgentMonitor.dll"] = "neu-dll";
        h.Files[$@"{Src}\app\AgentMonitorStatus.exe"] = "neu-status";
        h.Files[$@"{Src}\app\AgentMonitorUpdater.exe"] = "neu-helfer";
        h.Files[$@"{Src}\app\de\neu.resources.dll"] = "neu-res";
        h.Files[$@"{Src}\werkzeug\ampel.exe"] = "neu-ampel";
        return h;
    }

    private static InstallRequest Auftrag() => new(Root, Src, "1.4.0", "1.4.2", Pid: 4711, Port: 47811);

    private static UpdateInstaller Installer(FakeHost h) => new(h) { RetryDelay = TimeSpan.Zero, CopyAttempts = 3 };

    [Fact]
    public void Installation_sichert_kopiert_startet_und_laesst_Daten_in_Ruhe()
    {
        var h = Einrichtung();
        h.Healthy.Enqueue(true);
        var before = new Dictionary<string, string>(h.Files);

        var r = Installer(h).Run(Auftrag());

        Assert.True(r.Success, r.Message);
        Assert.Equal($@"{Root}\app_vorher_1.4.0", r.BackupDir);
        Assert.Equal("alt-exe", h.Files[$@"{Root}\app_vorher_1.4.0\AgentMonitor.exe"]);
        Assert.Equal("eigene Vorlage", h.Files[$@"{Root}\app_vorher_1.4.0\mail-analyse-vorlage.txt"]);
        Assert.Equal("neu-exe", h.Files[$@"{Root}\app\AgentMonitor.exe"]);
        Assert.Equal("neu-res", h.Files[$@"{Root}\app\de\neu.resources.dll"]);
        Assert.Equal("eigene Vorlage", h.Files[$@"{Root}\app\mail-analyse-vorlage.txt"]); // nur im alten app: bleibt
        Assert.Equal("neu-ampel", h.Files[$@"{Root}\werkzeug\ampel.exe"]);
        Assert.Equal(before[$@"{Root}\ampel\ampel.json"], h.Files[$@"{Root}\ampel\ampel.json"]);
        Assert.Equal([$@"{Root}\app\AgentMonitor.exe --hidden"], h.Started);
        Assert.Equal(4711, h.WaitedFor);
        // Nichts ausserhalb von app, app_vorher_*, werkzeug\ampel.exe und update\ geschrieben
        Assert.All(h.Writes, w => Assert.True(
            w.StartsWith($@"{Root}\app\") || w.StartsWith($@"{Root}\app_vorher_1.4.0\") || w == $@"{Root}\werkzeug\ampel.exe" ||
            w.StartsWith($@"{Root}\update\"), w));
    }

    [Fact]
    public void Kein_Health_gibt_Rueckfall_auf_die_Sicherung()
    {
        var h = Einrichtung();
        h.Healthy.Enqueue(false); // neuer Monitor antwortet nicht
        h.Healthy.Enqueue(true);  // alter laeuft wieder

        var r = Installer(h).Run(Auftrag());

        Assert.False(r.Success);
        Assert.True(r.RolledBack);
        Assert.Contains("Rückfall auf 1.4.0", r.Message);
        Assert.Equal("alt-exe", h.Files[$@"{Root}\app\AgentMonitor.exe"]);
        Assert.Equal("alt-status", h.Files[$@"{Root}\app\AgentMonitorStatus.exe"]);
        Assert.False(h.Files.ContainsKey($@"{Root}\app\AgentMonitorUpdater.exe")); // neu hinzugekommen: wieder weg
        Assert.False(h.Files.ContainsKey($@"{Root}\app\de\neu.resources.dll"));
        Assert.Equal("eigene Vorlage", h.Files[$@"{Root}\app\mail-analyse-vorlage.txt"]);
        Assert.Equal("alt-ampel", h.Files[$@"{Root}\werkzeug\ampel.exe"]);
        Assert.Equal([$@"{Root}\app"], h.Stopped);
        Assert.Equal(2, h.Started.Count);
    }

    [Fact]
    public void Gesperrte_Datei_wird_wiederholt_und_sonst_zurueckgefallen()
    {
        var h = Einrichtung();
        h.LockedTimes[$@"{Root}\app\AgentMonitorStatus.exe"] = 2; // Statuszeile laeuft gerade: zweimal gesperrt, dann frei
        h.Healthy.Enqueue(true);
        Assert.True(Installer(h).Run(Auftrag()).Success);
        Assert.Equal("neu-status", h.Files[$@"{Root}\app\AgentMonitorStatus.exe"]);

        var h2 = Einrichtung();
        h2.LockedTimes[$@"{Root}\app\AgentMonitorStatus.exe"] = 99; // bleibt gesperrt
        h2.Healthy.Enqueue(true);
        var r = Installer(h2).Run(Auftrag());
        Assert.False(r.Success);
        Assert.True(r.RolledBack);
        Assert.Equal("alt-exe", h2.Files[$@"{Root}\app\AgentMonitor.exe"]);
        Assert.Single(h2.Started); // nur der alte Monitor nach dem Rueckfall
    }

    [Fact]
    public void Beendet_sich_der_Monitor_nicht_wird_nichts_angefasst()
    {
        var h = Einrichtung();
        h.ExitOk = false;
        var before = new Dictionary<string, string>(h.Files);

        var r = Installer(h).Run(Auftrag());

        Assert.False(r.Success);
        Assert.False(r.RolledBack);
        Assert.Equal(before, h.Files);
        Assert.Empty(h.Writes);
    }

    [Fact]
    public void Sicherungen_des_Updaters_werden_auf_zwei_begrenzt_eigene_bleiben()
    {
        var h = Einrichtung();
        h.Dirs[$@"{Root}\app_vorher_1.3.0"] = new DateTime(2026, 11, 1);
        h.Dirs[$@"{Root}\app_vorher_1.3.5"] = new DateTime(2026, 11, 20);
        h.Dirs[$@"{Root}\app_vorher_2026-11-20"] = new DateTime(2026, 11, 20); // von Hand angelegt
        h.Healthy.Enqueue(true);

        Assert.True(Installer(h).Run(Auftrag()).Success);

        Assert.Contains($@"{Root}\app_vorher_1.3.0", h.DeletedDirs);
        Assert.DoesNotContain($@"{Root}\app_vorher_1.3.5", h.DeletedDirs);
        Assert.DoesNotContain($@"{Root}\app_vorher_2026-11-20", h.DeletedDirs);
        Assert.True(UpdateInstaller.IsUpdaterBackup("app_vorher_1.4.0_2"));
        Assert.False(UpdateInstaller.IsUpdaterBackup("app_vorher_2026-12-03_updater"));
    }

    [Fact]
    public void Unerwarteter_Fehler_beim_Kopieren_faellt_zurueck_und_wirft_nie()
    {
        var h = Einrichtung();
        h.ThrowOnList = $@"{Src}\app"; // z. B. Zugriff verweigert beim Auflisten des Releases
        h.Healthy.Enqueue(true);

        var r = Installer(h).Run(Auftrag());

        Assert.False(r.Success);
        Assert.Equal("alt-exe", h.Files[$@"{Root}\app\AgentMonitor.exe"]);
        Assert.Single(h.Started); // alter Monitor laeuft wieder
    }

    [Fact]
    public void Unerwarteter_Fehler_bei_der_Sicherung_startet_den_alten_Monitor()
    {
        var h = Einrichtung();
        h.ThrowOnList = $@"{Root}\app";
        var before = h.Files.Where(f => f.Key.StartsWith($@"{Root}\app\")).ToDictionary(f => f.Key, f => f.Value);

        var r = Installer(h).Run(Auftrag());

        Assert.False(r.Success);
        Assert.False(r.RolledBack);
        Assert.Equal(before, h.Files.Where(f => f.Key.StartsWith($@"{Root}\app\")).ToDictionary(f => f.Key, f => f.Value));
        Assert.Contains($@"{Root}\app_vorher_1.4.0", h.DeletedDirs); // angefangene Sicherung weg
        Assert.Single(h.Started);
    }

    [Fact]
    public void Fehler_beim_Aufraeumen_alter_Sicherungen_macht_das_Update_nicht_rueckgaengig()
    {
        var h = Einrichtung();
        h.ThrowOnListDirectories = true;
        h.Healthy.Enqueue(true);
        Assert.True(Installer(h).Run(Auftrag()).Success);
        Assert.Single(h.Started);
    }

    [Fact]
    public async Task Download_prueft_Pruefsumme_und_entpackt()
    {
        var zip = MakeZip(("app/AgentMonitor.exe", "x"u8.ToArray()), ("app/AgentMonitorUpdater.exe", "y"u8.ToArray()));
        var bytes = File.ReadAllBytes(zip);
        var hash = UpdatePackage.Sha256Hex(zip);
        var release = new ReleaseInfo("agentmonitor-v1.4.2", "1.4.2", "AgentMonitor_win-x64_1.4.2.zip", "https://x/zip", bytes.Length,
            "https://x/sha", null, null);
        var handler = new FakeHandler();
        handler.Responses.Enqueue(() => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent($"{hash}  AgentMonitor_win-x64_1.4.2.zip\n") });
        handler.Responses.Enqueue(() => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(bytes) });
        var dir = Path.Combine(_tmp, "update");

        var staging = await new UpdateClient(new HttpClient(handler), "1.4.0").DownloadAsync(release, dir, CancellationToken.None);

        Assert.Equal(Path.Combine(dir, "neu_1.4.2"), staging);
        Assert.Equal("y", File.ReadAllText(Path.Combine(staging, "app", "AgentMonitorUpdater.exe")));
        Assert.False(File.Exists(Path.Combine(dir, "AgentMonitor_win-x64_1.4.2.zip.part")));
    }

    [Fact]
    public async Task Download_mit_falscher_Pruefsumme_wird_verworfen()
    {
        var zip = MakeZip(("app/AgentMonitor.exe", "x"u8.ToArray()), ("app/AgentMonitorUpdater.exe", "y"u8.ToArray()));
        var bytes = File.ReadAllBytes(zip);
        var release = new ReleaseInfo("agentmonitor-v1.4.2", "1.4.2", "AgentMonitor_win-x64_1.4.2.zip", "https://x/zip", bytes.Length,
            "https://x/sha", null, null);
        var handler = new FakeHandler();
        handler.Responses.Enqueue(() => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(new string('a', 64)) });
        handler.Responses.Enqueue(() => new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(bytes) });
        var dir = Path.Combine(_tmp, "update");

        await Assert.ThrowsAsync<InvalidDataException>(() =>
            new UpdateClient(new HttpClient(handler), "1.4.0").DownloadAsync(release, dir, CancellationToken.None));

        Assert.False(File.Exists(Path.Combine(dir, "AgentMonitor_win-x64_1.4.2.zip")));
        Assert.False(Directory.Exists(Path.Combine(dir, "neu_1.4.2")));
    }

    [Fact]
    public void Vorhandene_Sicherung_wird_nicht_ueberschrieben()
    {
        var h = Einrichtung();
        h.Dirs[$@"{Root}\app_vorher_1.4.0"] = new DateTime(2026, 12, 1);
        h.Healthy.Enqueue(true);
        Assert.Equal($@"{Root}\app_vorher_1.4.0_2", Installer(h).Run(Auftrag()).BackupDir);
    }

    // ------------------------------------------------------------------ Release-Pruefung

    private static ReleaseEntry E(string path, string text) => new(path, () => Encoding.UTF8.GetBytes(text));

    private static List<ReleaseEntry> Sauber() =>
    [
        E("app/", ""),
        E("app/AgentMonitor.exe", "MZ"),
        new("app/AgentMonitor.Core.dll", () => Encoding.Unicode.GetBytes("Hinweis name@firma.com und erika@firma.example")),
        E("app/AgentMonitor.deps.json", "{}"),
        E("app/coreclr.dll", "irgendwas@laufzeit.com"), // fremde Laufzeit: Adressen dort sind nicht unsere
        E("werkzeug/ampel.exe", "MZ"),
        E("release.json", """{"version":"1.4.2"}"""),
    ];

    [Fact]
    public void Release_Pruefung_sauberes_Release_ist_in_Ordnung() => Assert.Empty(ReleaseCheck.Check(Sauber()));

    [Theory]
    [InlineData("app/tts_schluessel.txt")]
    [InlineData("tts_schluessel.txt")]
    [InlineData("app/settings.json")]
    [InlineData("app/mail-analyse-vorlage.txt")]
    [InlineData("app/AgentMonitor.pdb")]
    [InlineData("ampel/ampel.json")]
    [InlineData("mail/2026-12-03/mail.txt")]
    [InlineData("werkzeug/anderes.exe")]
    [InlineData("ANLEITUNG.md")]
    public void Release_Pruefung_verbotene_Dateien(string path)
    {
        var list = Sauber();
        list.Add(E(path, "x"));
        Assert.NotEmpty(ReleaseCheck.Check(list));
    }

    [Fact]
    public void Release_Pruefung_findet_Mailadresse_im_Text_und_als_Konstante_im_Programm()
    {
        var text = Sauber();
        text.Add(E("app/info.txt", "Kontakt: echte.person@firma.ch"));
        Assert.Contains(ReleaseCheck.Check(text), p => p.Contains("Mailadresse"));

        var dll = Sauber();
        dll.Add(new ReleaseEntry("app/AgentMonitor.App.dll", () => Encoding.Unicode.GetBytes("Vorgabe echte.person@firma.ch")));
        var problems = ReleaseCheck.Check(dll);
        Assert.Contains(problems, p => p.Contains("Mailadresse"));
        Assert.DoesNotContain(problems, p => p.Contains("echte.person")); // Bericht zeigt den Fund nur gekuerzt
    }

    [Fact]
    public void Release_Pruefung_findet_bekanntes_Geheimnis_und_Schluessel_Muster()
    {
        var list = Sauber();
        list.Add(new ReleaseEntry("app/System.Irgendwas.dll", () => Encoding.Unicode.GetBytes("xx GeheimerSchluessel123 xx")));
        Assert.Contains(ReleaseCheck.Check(list, ["GeheimerSchluessel123"]), p => p.Contains("Geheimnis"));

        var muster = Sauber();
        muster.Add(E("app/appsettings.json", """{"key":"sk-ant-abcdefghijklmnopqrstuvwx"}"""));
        Assert.Contains(ReleaseCheck.Check(muster), p => p.Contains("Schlüssel-Muster"));
    }

    [Fact]
    public void Release_Pruefung_findet_gesperrte_Namen_nur_in_eigenen_Dateien()
    {
        var list = Sauber();
        list.Add(new ReleaseEntry("app/AgentMonitor.Extra.dll", () => Encoding.Unicode.GetBytes("Gruss Musterfrau")));
        list.Add(E("app/System.Fremd.dll", "Musterfrau")); // .NET-Laufzeit: nicht unsere Sache
        var problems = ReleaseCheck.Check(list, names: ["Musterfrau", "abc"]); // unter 4 Zeichen: ignoriert
        Assert.Single(problems);
        Assert.Contains("AgentMonitor.Extra.dll", problems[0]);
        Assert.DoesNotContain("Musterfrau", problems[0]); // nur gekuerzt
        Assert.Empty(ReleaseCheck.Check(Sauber(), names: ["Musterfrau"]));
    }

    [Fact]
    public void Release_Pruefung_aus_einem_echten_Zip()
    {
        var bad = MakeZip(("app/AgentMonitor.exe", "MZ"u8.ToArray()), ("tts_schluessel.txt", "abc"u8.ToArray()));
        Assert.Contains(ReleaseCheck.CheckZip(bad), p => p.Contains("tts_schluessel.txt"));
        var leer = MakeZip();
        Assert.Contains(ReleaseCheck.CheckZip(leer), p => p.Contains("leer"));
    }

    // ------------------------------------------------------------------ Hilfen

    private string MakeZip(params (string Name, byte[] Data)[] entries)
    {
        var file = Path.Combine(_tmp, Guid.NewGuid().ToString("N") + ".zip");
        using var zip = ZipFile.Open(file, ZipArchiveMode.Create);
        foreach (var (name, data) in entries)
        {
            using var s = zip.CreateEntry(name).Open();
            s.Write(data);
        }
        return file;
    }

    private sealed class FakeHandler : HttpMessageHandler
    {
        public Queue<Func<HttpResponseMessage>> Responses { get; } = new();
        public List<(string Url, string? IfNoneMatch, string UserAgent)> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add((request.RequestUri!.ToString(), request.Headers.IfNoneMatch.FirstOrDefault()?.ToString(),
                request.Headers.UserAgent.ToString()));
            return Task.FromResult(Responses.Dequeue()());
        }
    }

    /// <summary>Dateisystem im Speicher: Pfad → Inhalt; gesperrte Dateien werfen eine Anzahl Male.</summary>
    private sealed class FakeHost : IInstallHost
    {
        public Dictionary<string, string> Files { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, DateTime> Dirs { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, int> LockedTimes { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Queue<bool> Healthy { get; } = new();
        public List<string> Started { get; } = [];
        public List<string> Stopped { get; } = [];
        public List<string> Writes { get; } = [];
        public List<string> DeletedDirs { get; } = [];
        public bool ExitOk { get; set; } = true;
        public int WaitedFor { get; private set; }
        private int _clock;

        public bool WaitForExit(int pid, TimeSpan timeout)
        {
            WaitedFor = pid;
            return ExitOk;
        }

        public bool DirectoryExists(string dir) =>
            Dirs.ContainsKey(dir) || Files.Keys.Any(f => f.StartsWith(dir + "\\", StringComparison.OrdinalIgnoreCase));

        public bool FileExists(string file) => Files.ContainsKey(file);

        public string? ThrowOnList { get; set; }
        public bool ThrowOnListDirectories { get; set; }

        public IReadOnlyList<string> ListFiles(string dir) =>
            string.Equals(dir, ThrowOnList, StringComparison.OrdinalIgnoreCase)
                ? throw new UnauthorizedAccessException("Zugriff verweigert")
                : Files.Keys.Where(f => f.StartsWith(dir + "\\", StringComparison.OrdinalIgnoreCase))
                    .Select(f => f[(dir.Length + 1)..]).OrderBy(f => f).ToList();

        public IReadOnlyList<string> ListDirectories(string dir) => ThrowOnListDirectories
            ? throw new IOException("Laufwerk weg")
            : Dirs.Keys.Concat(Files.Keys.Select(f => Path.GetDirectoryName(f)!))
                .Where(d => string.Equals(Path.GetDirectoryName(d), dir, StringComparison.OrdinalIgnoreCase))
                .Select(d => Path.GetFileName(d)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

        public DateTime DirectoryCreated(string dir) => Dirs.TryGetValue(dir, out var t) ? t : new DateTime(2026, 12, 3).AddMinutes(_clock++);

        public void CreateDirectory(string dir)
        {
            Dirs.TryAdd(dir, new DateTime(2026, 12, 3, 12, 0, 0));
            Writes.Add(dir + "\\");
        }

        public void CopyFile(string source, string target)
        {
            if (LockedTimes.TryGetValue(target, out var n) && n > 0)
            {
                LockedTimes[target] = n - 1;
                throw new IOException("gesperrt");
            }
            Files[target] = Files[source];
            var dir = Path.GetDirectoryName(target)!;
            if (!Dirs.ContainsKey(dir) && IsBackup(dir)) Dirs[dir] = new DateTime(2026, 12, 3, 12, 0, 0);
            Writes.Add(target);
        }

        private static bool IsBackup(string dir) => Path.GetFileName(dir).StartsWith("app_vorher_", StringComparison.OrdinalIgnoreCase);

        public void DeleteFile(string file)
        {
            Files.Remove(file);
            Writes.Add(file);
        }

        public void DeleteDirectory(string dir)
        {
            DeletedDirs.Add(dir);
            Dirs.Remove(dir);
            foreach (var f in Files.Keys.Where(f => f.StartsWith(dir + "\\", StringComparison.OrdinalIgnoreCase)).ToList()) Files.Remove(f);
        }

        public void StartMonitor(string exe, string arguments) => Started.Add($"{exe} {arguments}");
        public bool WaitHealthy(int port, TimeSpan timeout) => Healthy.Count > 0 && Healthy.Dequeue();
        public void StopMonitorsAt(string appDir) => Stopped.Add(appDir);
        public void Sleep(TimeSpan time) { }
        public void Log(string line) { }
    }
}
