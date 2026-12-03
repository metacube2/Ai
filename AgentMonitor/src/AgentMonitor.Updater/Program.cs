using System.Diagnostics;
using System.Text.Json;
using AgentMonitor.Core.Update;

namespace AgentMonitor.Updater;

/// <summary>
/// AgentMonitorUpdater.exe (seit 03.12.2026).
///
///   --installiere --pid &lt;n&gt; --ziel &lt;%LOCALAPPDATA%\AgentMonitor&gt; --quelle &lt;entpacktes Release&gt;
///                 --alt &lt;Version&gt; --neu &lt;Version&gt; [--port 47811] [--sicherung &lt;Ordnername&gt;]
///       wartet auf das Ende des Monitors, sichert app, kopiert, startet mit --hidden, prueft /health, sonst Rueckfall.
///       Ergebnis in update\ergebnis.json, Verlauf in update\update.log.
///   --pruefe-release &lt;zip&gt; [--geheimnis-datei &lt;datei&gt;]… [--namen-datei &lt;datei&gt;]…
///       prueft ein Release-Zip vor der Veroeffentlichung (Rueckgabe 0 = in Ordnung, 1 = Verstoesse, 2 = Aufruf falsch).
///   --version
/// </summary>
internal static class Program
{
    private static int Main(string[] args)
    {
        try
        {
            if (Has(args, "--version"))
            {
                Console.WriteLine(AppVersion.Clean(AppVersion.InformationalOf(typeof(Program).Assembly)));
                return 0;
            }
            if (Get(args, "--pruefe-release") is { } zip) return CheckRelease(zip, GetAll(args, "--geheimnis-datei"), GetAll(args, "--namen-datei"));
            if (Has(args, "--installiere")) return Install(args);
            Console.Error.WriteLine("Aufruf: --installiere … | --pruefe-release <zip> [--geheimnis-datei <datei>] [--namen-datei <datei>] | --version");
            return 2;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 3;
        }
    }

    private static int CheckRelease(string zip, IReadOnlyList<string> secretFiles, IReadOnlyList<string> nameFiles)
    {
        if (!File.Exists(zip))
        {
            Console.Error.WriteLine($"Zip fehlt: {zip}");
            return 2;
        }
        var secrets = ReadLines(secretFiles);
        var names = ReadLines(nameFiles);
        var problems = ReleaseCheck.CheckZip(zip, secrets, names);
        if (problems.Count == 0)
        {
            Console.WriteLine($"Release-Pruefung in Ordnung: {Path.GetFileName(zip)} (bekannte Geheimnisse geprueft: {secrets.Count}, gesperrte Namen geprueft: {names.Count})");
            return 0;
        }
        Console.WriteLine($"Release-Pruefung: {problems.Count} Verstoss/Verstoesse in {Path.GetFileName(zip)}");
        foreach (var p in problems) Console.WriteLine("  - " + p);
        return 1;
    }

    /// <summary>Zeilen aus lokalen Listen (UTF-8), leere und mit # beginnende ausgelassen; fehlende Dateien zaehlen nicht.</summary>
    private static List<string> ReadLines(IReadOnlyList<string> files)
    {
        var list = new List<string>();
        foreach (var f in files)
        {
            if (!File.Exists(f)) continue;
            list.AddRange(File.ReadAllLines(f).Select(l => l.Trim()).Where(l => l.Length > 0 && !l.StartsWith('#')));
        }
        return list;
    }

    private static int Install(string[] args)
    {
        var root = Get(args, "--ziel") ?? throw new ArgumentException("--ziel fehlt");
        var source = Get(args, "--quelle") ?? throw new ArgumentException("--quelle fehlt");
        var request = new InstallRequest(
            Root: root,
            Source: source,
            OldVersion: Get(args, "--alt") ?? "unbekannt",
            NewVersion: Get(args, "--neu") ?? "unbekannt",
            Pid: int.TryParse(Get(args, "--pid"), out var pid) ? pid : 0,
            Port: int.TryParse(Get(args, "--port"), out var port) ? port : 47811,
            BackupName: Get(args, "--sicherung"));

        var updateDir = Path.Combine(root, "update");
        Directory.CreateDirectory(updateDir);
        var host = new RealInstallHost(Path.Combine(updateDir, "update.log"));
        var result = new UpdateInstaller(host).Run(request);

        var outcome = new UpdateOutcome
        {
            Version = request.NewVersion,
            OldVersion = request.OldVersion,
            Success = result.Success,
            RolledBack = result.RolledBack,
            Message = result.Message,
            Time = DateTimeOffset.Now,
        };
        File.WriteAllText(Path.Combine(updateDir, "ergebnis.json"), JsonSerializer.Serialize(outcome, UpdateOutcome.Json));
        host.Log("Ergebnis: " + result.Message);
        return result.Success ? 0 : 1;
    }

    private static bool Has(string[] args, string name) => args.Any(a => a.Equals(name, StringComparison.OrdinalIgnoreCase));

    private static string? Get(string[] args, string name)
    {
        for (var i = 0; i < args.Length - 1; i++)
            if (args[i].Equals(name, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
        return null;
    }

    private static IReadOnlyList<string> GetAll(string[] args, string name)
    {
        var list = new List<string>();
        for (var i = 0; i < args.Length - 1; i++)
            if (args[i].Equals(name, StringComparison.OrdinalIgnoreCase)) list.Add(args[i + 1]);
        return list;
    }
}

/// <summary>Echtes Dateisystem, echte Prozesse, echte Pruefung von /health.</summary>
internal sealed class RealInstallHost(string logFile) : IInstallHost
{
    public bool WaitForExit(int pid, TimeSpan timeout)
    {
        try
        {
            using var p = Process.GetProcessById(pid);
            return p.WaitForExit((int)timeout.TotalMilliseconds);
        }
        catch (ArgumentException)
        {
            return true; // schon beendet
        }
        catch (InvalidOperationException)
        {
            return true;
        }
    }

    public bool DirectoryExists(string dir) => Directory.Exists(dir);
    public bool FileExists(string file) => File.Exists(file);

    public IReadOnlyList<string> ListFiles(string dir) =>
        Directory.Exists(dir)
            ? Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(dir, f)).ToList()
            : [];

    public IReadOnlyList<string> ListDirectories(string dir) =>
        Directory.Exists(dir) ? Directory.EnumerateDirectories(dir).Select(d => Path.GetFileName(d)).ToList() : [];

    public DateTime DirectoryCreated(string dir) => Directory.GetCreationTimeUtc(dir);
    public void CreateDirectory(string dir) => Directory.CreateDirectory(dir);

    public void CopyFile(string source, string target)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.Copy(source, target, overwrite: true);
    }

    public void DeleteFile(string file) => File.Delete(file);
    public void DeleteDirectory(string dir)
    {
        if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
    }

    public void StartMonitor(string exe, string arguments)
    {
        try
        {
            if (!File.Exists(exe))
            {
                Log($"Monitor fehlt: {exe}");
                return;
            }
            Process.Start(new ProcessStartInfo(exe, arguments)
            {
                UseShellExecute = true,
                WorkingDirectory = Path.GetDirectoryName(exe)!,
            })?.Dispose();
        }
        catch (Exception ex)
        {
            Log($"Start misslungen: {ex.Message}");
        }
    }

    public bool WaitHealthy(int port, TimeSpan timeout)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(3) };
        var until = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < until)
        {
            try
            {
                using var resp = http.GetAsync($"http://127.0.0.1:{port}/health").GetAwaiter().GetResult();
                if (resp.IsSuccessStatusCode) return true;
            }
            catch (Exception)
            {
                // noch nicht bereit
            }
            Thread.Sleep(1000);
        }
        return false;
    }

    public void StopMonitorsAt(string appDir)
    {
        var dir = Path.GetFullPath(appDir).TrimEnd('\\') + "\\";
        foreach (var p in Process.GetProcessesByName("AgentMonitor"))
        {
            try
            {
                var path = p.MainModule?.FileName;
                if (path is not null && path.StartsWith(dir, StringComparison.OrdinalIgnoreCase))
                {
                    Log($"Beende Monitor PID {p.Id}");
                    p.Kill();
                    p.WaitForExit(5000);
                }
            }
            catch (Exception)
            {
            }
            finally
            {
                p.Dispose();
            }
        }
    }

    public void Sleep(TimeSpan time) => Thread.Sleep(time);

    public void Log(string line)
    {
        try
        {
            if (File.Exists(logFile) && new FileInfo(logFile).Length > 512 * 1024)
                File.Move(logFile, logFile + ".alt", overwrite: true);
            File.AppendAllText(logFile, $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss} [Helfer] {line}{Environment.NewLine}");
        }
        catch (Exception)
        {
        }
    }
}
