using System.Text.Json;
using System.Text.RegularExpressions;

namespace AgentMonitor.Core.Update;

/// <summary>Alles, was der Update-Helfer am Rechner tut; im Test durch ein Fake-Dateisystem ersetzt.</summary>
public interface IInstallHost
{
    bool WaitForExit(int pid, TimeSpan timeout);
    bool DirectoryExists(string dir);
    bool FileExists(string file);
    /// <summary>Alle Dateien unter <paramref name="dir"/>, relativ, rekursiv.</summary>
    IReadOnlyList<string> ListFiles(string dir);
    /// <summary>Unterordner direkt unter <paramref name="dir"/> (nur Namen).</summary>
    IReadOnlyList<string> ListDirectories(string dir);
    DateTime DirectoryCreated(string dir);
    void CreateDirectory(string dir);
    /// <summary>Kopiert und ueberschreibt; legt den Zielordner an. Wirft bei gesperrter Datei.</summary>
    void CopyFile(string source, string target);
    void DeleteFile(string file);
    void DeleteDirectory(string dir);
    void StartMonitor(string exe, string arguments);
    bool WaitHealthy(int port, TimeSpan timeout);
    /// <summary>Beendet Monitor-Prozesse, deren Programm unter <paramref name="appDir"/> liegt (nach misslungenem Start).</summary>
    void StopMonitorsAt(string appDir);
    void Sleep(TimeSpan time);
    void Log(string line);
}

/// <param name="Root">%LOCALAPPDATA%\AgentMonitor</param>
/// <param name="Source">Entpacktes Release mit <c>app\</c> und optional <c>werkzeug\ampel.exe</c>.</param>
/// <param name="Pid">Prozess des alten Monitors; der Helfer wartet auf sein Ende.</param>
/// <param name="Port">Port fuer die Pruefung <c>/health</c>.</param>
/// <param name="BackupName">Name der Sicherung; leer = <c>app_vorher_&lt;alteVersion&gt;</c>.</param>
public sealed record InstallRequest(string Root, string Source, string OldVersion, string NewVersion, int Pid, int Port, string? BackupName = null);

public sealed record InstallResult(bool Success, bool RolledBack, string Message, string? BackupDir);

/// <summary>Ergebnis fuer den neu gestarteten Monitor: update\ergebnis.json.</summary>
public sealed class UpdateOutcome
{
    public string Version { get; set; } = "";
    public string OldVersion { get; set; } = "";
    public bool Success { get; set; }
    public bool RolledBack { get; set; }
    public string Message { get; set; } = "";
    public DateTimeOffset Time { get; set; }
    /// <summary>Hat der Monitor das Ergebnis schon gemeldet?</summary>
    public bool Reported { get; set; }

    public static readonly JsonSerializerOptions Json = new() { WriteIndented = true };
}

/// <summary>
/// Installiert ein entpacktes Release (seit 03.12.2026). Laeuft im Hilfsprogramm <c>AgentMonitorUpdater.exe</c> aus dem
/// entpackten Release, nie aus <c>app</c> selbst. Ablauf:
/// <list type="number">
/// <item>auf das Ende des alten Monitors warten; laeuft er weiter, wird nichts angefasst</item>
/// <item><c>app</c> nach <c>app_vorher_&lt;alteVersion&gt;</c> kopieren (kein Umbenennen: die Statuszeile kann jederzeit
/// eine Datei in <c>app</c> offen haben)</item>
/// <item>Dateien des Releases ueber <c>app</c> kopieren, je Datei mit Wiederholung; Dateien, die nur im alten <c>app</c>
/// liegen (z. B. die Mail-Analysevorlage), bleiben; <c>werkzeug\ampel.exe</c>, wenn das Release es enthaelt</item>
/// <item>Monitor mit <c>--hidden</c> starten (wie der Autostart) und <c>/health</c> pruefen</item>
/// <item>misslingt etwas: Rueckfall, d. h. Sicherung zurueckkopieren, neu hinzugekommene Dateien loeschen, alten Monitor starten</item>
/// </list>
/// Daten- und Einstellungsordner (<c>ampel</c>, <c>mail</c>, <c>status</c>, <c>update</c>, %APPDATA%) werden nie angefasst.
/// </summary>
public sealed partial class UpdateInstaller(IInstallHost host)
{
    public int CopyAttempts { get; init; } = 40;
    public TimeSpan RetryDelay { get; init; } = TimeSpan.FromMilliseconds(500);
    public TimeSpan ExitTimeout { get; init; } = TimeSpan.FromSeconds(60);
    public TimeSpan HealthTimeout { get; init; } = TimeSpan.FromSeconds(40);
    /// <summary>So viele Sicherungen des Updaters (app_vorher_&lt;Version&gt;) bleiben liegen; von Hand angelegte nie geloescht.</summary>
    public int KeepBackups { get; init; } = 2;

    public const string StartArguments = "--hidden";

    [GeneratedRegex(@"^app_vorher_\d+\.\d+(\.\d+){0,2}(_\d+)?$", RegexOptions.IgnoreCase)]
    private static partial Regex UpdaterBackupRegex();

    public static bool IsUpdaterBackup(string dirName) => UpdaterBackupRegex().IsMatch(dirName);

    /// <summary>Was bisher geschah; der Rueckfall braucht es auch nach einem unerwarteten Fehler.</summary>
    private sealed class Progress
    {
        public string? BackupDir;
        public bool BackupComplete;
        public bool Touched; // app oder ampel.exe wurde schon veraendert
        public readonly List<string> Added = [];
        public bool HadAmpel, NewAmpel, AmpelAdded;
    }

    /// <summary>
    /// Fuehrt das Update aus und wirft nie: Auch bei einem unerwarteten Fehler (z. B. Zugriff verweigert beim Auflisten) wird
    /// zurueckgefallen bzw. der alte Monitor gestartet, damit er nie ausbleibt.
    /// </summary>
    public InstallResult Run(InstallRequest r)
    {
        var p = new Progress();
        try
        {
            return RunCore(r, p);
        }
        catch (Exception ex)
        {
            host.Log($"Unerwarteter Fehler: {ex.GetType().Name}: {ex.Message}");
            try
            {
                if (p.Touched && p.BackupComplete) return Rollback(r, p, $"unerwarteter Fehler: {ex.Message}");
                if (p.BackupDir is not null && !p.BackupComplete) TryDeleteDirectory(p.BackupDir);
                host.StartMonitor(Path.Combine(r.Root, UpdatePackage.AppFolder, UpdatePackage.MonitorExe), StartArguments);
            }
            catch (Exception ex2)
            {
                host.Log($"Auch der Rückfall scheiterte: {ex2.Message}");
            }
            return new InstallResult(false, p.Touched, $"Update {r.NewVersion} fehlgeschlagen (unerwarteter Fehler: {ex.Message})", p.BackupDir);
        }
    }

    private InstallResult RunCore(InstallRequest r, Progress p)
    {
        var appDir = Path.Combine(r.Root, UpdatePackage.AppFolder);
        var srcApp = Path.Combine(r.Source, UpdatePackage.AppFolder);
        var monitorExe = Path.Combine(appDir, UpdatePackage.MonitorExe);
        var srcAmpel = Path.Combine(r.Source, UpdatePackage.ToolFolder, UpdatePackage.AmpelExe);
        var dstAmpel = Path.Combine(r.Root, UpdatePackage.ToolFolder, UpdatePackage.AmpelExe);
        var ampelBackup = AmpelBackupPath(r);
        host.Log($"Update {r.OldVersion} -> {r.NewVersion}, Quelle {r.Source}");

        if (!host.FileExists(Path.Combine(srcApp, UpdatePackage.MonitorExe)))
        {
            host.Log("Release unvollstaendig, nichts angefasst");
            host.StartMonitor(monitorExe, StartArguments);
            return new InstallResult(false, false, "Release unvollständig (AgentMonitor.exe fehlt), nichts geändert", null);
        }

        if (r.Pid > 0 && !host.WaitForExit(r.Pid, ExitTimeout))
        {
            // Der alte Monitor laeuft weiter: nichts anfassen. Ein Start waere wegen der Einzelinstanz ohne Wirkung.
            host.Log("Alter Monitor beendet sich nicht, nichts angefasst");
            return new InstallResult(false, false, "Der Monitor hat sich nicht beendet; nichts geändert", null);
        }

        // 1. Sicherung
        var backupDir = UniqueBackupDir(r.Root, string.IsNullOrWhiteSpace(r.BackupName) ? "app_vorher_" + r.OldVersion : r.BackupName!);
        p.BackupDir = backupDir;
        host.Log($"Sicherung nach {backupDir}");
        host.CreateDirectory(backupDir);
        if (host.DirectoryExists(appDir))
        {
            foreach (var rel in host.ListFiles(appDir))
            {
                if (!CopyWithRetry(Path.Combine(appDir, rel), Path.Combine(backupDir, rel)))
                {
                    host.Log($"Sicherung misslungen bei {rel}, nichts geändert");
                    TryDeleteDirectory(backupDir);
                    host.StartMonitor(monitorExe, StartArguments);
                    return new InstallResult(false, false, $"Sicherung misslungen ({rel}); alte Version läuft weiter", null);
                }
            }
        }
        p.HadAmpel = host.FileExists(dstAmpel);
        p.NewAmpel = host.FileExists(srcAmpel);
        if (p.HadAmpel && p.NewAmpel && !CopyWithRetry(dstAmpel, ampelBackup))
        {
            TryDeleteDirectory(backupDir);
            host.StartMonitor(monitorExe, StartArguments);
            return new InstallResult(false, false, "Sicherung von ampel.exe misslungen; alte Version läuft weiter", null);
        }
        p.BackupComplete = true;

        // 2. Neue Dateien darueber
        string? failure = null;
        foreach (var rel in host.ListFiles(srcApp))
        {
            var target = Path.Combine(appDir, rel);
            var existed = host.FileExists(target);
            p.Touched = true;
            if (!CopyWithRetry(Path.Combine(srcApp, rel), target))
            {
                failure = $"Datei gesperrt: {rel}";
                break;
            }
            if (!existed) p.Added.Add(rel);
        }
        if (failure is null && p.NewAmpel)
        {
            if (!CopyWithRetry(srcAmpel, dstAmpel)) failure = "ampel.exe gesperrt";
            else p.AmpelAdded = !p.HadAmpel;
        }

        // 3. Start und Pruefung
        if (failure is null)
        {
            host.Log("Starte neuen Monitor");
            host.StartMonitor(monitorExe, StartArguments);
            if (host.WaitHealthy(r.Port, HealthTimeout))
            {
                host.Log($"Neuer Monitor antwortet auf /health, Update {r.NewVersion} installiert");
                try { PruneBackups(r.Root, backupDir); }
                catch (Exception ex) { host.Log($"Alte Sicherungen nicht aufgeräumt: {ex.Message}"); }
                return new InstallResult(true, false, $"Update {r.NewVersion} installiert", backupDir);
            }
            failure = "neuer Monitor antwortet nicht auf /health";
            host.StopMonitorsAt(appDir);
        }

        // 4. Rueckfall
        return Rollback(r, p, failure);
    }

    private static string AmpelBackupPath(InstallRequest r) => Path.Combine(r.Root, "update", "ampel_vorher.exe");

    private InstallResult Rollback(InstallRequest r, Progress p, string failure)
    {
        var appDir = Path.Combine(r.Root, UpdatePackage.AppFolder);
        var dstAmpel = Path.Combine(r.Root, UpdatePackage.ToolFolder, UpdatePackage.AmpelExe);
        var backupDir = p.BackupDir!;
        host.Log($"Rückfall: {failure}");
        var restoreOk = true;
        foreach (var rel in host.ListFiles(backupDir))
            restoreOk &= CopyWithRetry(Path.Combine(backupDir, rel), Path.Combine(appDir, rel));
        foreach (var rel in p.Added)
        {
            try { host.DeleteFile(Path.Combine(appDir, rel)); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { host.Log($"Nicht gelöscht: {rel}"); }
        }
        if (p.HadAmpel && p.NewAmpel) restoreOk &= CopyWithRetry(AmpelBackupPath(r), dstAmpel);
        if (p.AmpelAdded)
        {
            try { host.DeleteFile(dstAmpel); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        host.StartMonitor(Path.Combine(appDir, UpdatePackage.MonitorExe), StartArguments);
        var oldRuns = host.WaitHealthy(r.Port, HealthTimeout);
        host.Log(oldRuns ? "Alte Version läuft wieder" : "Alte Version antwortet nicht auf /health");
        var msg = $"Update {r.NewVersion} fehlgeschlagen ({failure}); " +
                  (!restoreOk ? $"Rückfall unvollständig, Sicherung unter {backupDir}"
                   : oldRuns ? $"Rückfall auf {r.OldVersion}"
                   : $"Rückfall auf {r.OldVersion}, der Monitor antwortet aber nicht (Sicherung unter {backupDir})");
        return new InstallResult(false, true, msg, backupDir);
    }

    private bool CopyWithRetry(string source, string target)
    {
        for (var i = 1; i <= CopyAttempts; i++)
        {
            try
            {
                host.CopyFile(source, target);
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                if (i == CopyAttempts) host.Log($"Kopieren misslungen: {source} -> {target}: {ex.Message}");
                else host.Sleep(RetryDelay);
            }
        }
        return false;
    }

    private string UniqueBackupDir(string root, string name)
    {
        var dir = Path.Combine(root, name);
        for (var i = 2; host.DirectoryExists(dir); i++) dir = Path.Combine(root, $"{name}_{i}");
        return dir;
    }

    private void TryDeleteDirectory(string dir)
    {
        try { host.DeleteDirectory(dir); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    /// <summary>Behaelt die neuesten <see cref="KeepBackups"/> Sicherungen des Updaters; von Hand benannte bleiben.</summary>
    private void PruneBackups(string root, string current)
    {
        var mine = host.ListDirectories(root)
            .Where(IsUpdaterBackup)
            .Select(n => Path.Combine(root, n))
            .OrderByDescending(d => string.Equals(d, current, StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(host.DirectoryCreated)
            .ToList();
        foreach (var old in mine.Skip(Math.Max(1, KeepBackups)))
        {
            host.Log($"Alte Sicherung gelöscht: {old}");
            TryDeleteDirectory(old);
        }
    }
}
