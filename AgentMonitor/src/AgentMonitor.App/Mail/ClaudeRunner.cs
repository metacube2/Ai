using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AgentMonitor.Core.Mail;

namespace AgentMonitor.App.Mail;

/// <summary>
/// Startet claude.exe direkt (ohne Shell, jedes Argument einzeln), Prompt ueber stdin als UTF-8 ohne BOM.
/// Beim Zeitlimit wird der ganze Prozessbaum beendet (MCP-Server laufen als Kindprozesse).
/// </summary>
public sealed class ClaudeRunner : IAnalysisRunner
{
    public async Task<AnalysisRun> RunAsync(IReadOnlyList<string> arguments, string stdin, string workDir, TimeSpan timeout, CancellationToken ct)
    {
        var exe = FindClaude() ?? throw new FileNotFoundException("claude.exe nicht gefunden (PATH, npm, ~/.local/bin).");
        var psi = new ProcessStartInfo(exe)
        {
            WorkingDirectory = workDir,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(false),
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,
        };
        foreach (var a in arguments) psi.ArgumentList.Add(a);

        using var p = Process.Start(psi) ?? throw new InvalidOperationException("claude liess sich nicht starten.");
        var stdout = p.StandardOutput.ReadToEndAsync(ct);
        var stderr = p.StandardError.ReadToEndAsync(ct);
        await p.StandardInput.WriteAsync(stdin).ConfigureAwait(false);
        p.StandardInput.Close();

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(timeout);
        var timedOut = false;
        try
        {
            await p.WaitForExitAsync(cts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            timedOut = true;
            try { p.Kill(entireProcessTree: true); } catch (Exception) { }
        }
        string o = "", e = "";
        try { o = await stdout.ConfigureAwait(false); } catch (Exception) { }
        try { e = await stderr.ConfigureAwait(false); } catch (Exception) { }
        return new AnalysisRun(timedOut ? -1 : p.ExitCode, o, e, timedOut);
    }

    /// <summary>Sucht claude.exe: PATH, npm-Installation, ~/.local/bin.</summary>
    public static string? FindClaude()
    {
        foreach (var dir in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator))
        {
            try
            {
                var c = Path.Combine(dir.Trim(), "claude.exe");
                if (File.Exists(c)) return c;
            }
            catch (Exception) { }
        }
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        foreach (var c in new[]
                 {
                     Path.Combine(appData, "npm", "node_modules", "@anthropic-ai", "claude-code", "bin", "claude.exe"),
                     Path.Combine(home, ".local", "bin", "claude.exe"),
                 })
        {
            if (File.Exists(c)) return c;
        }
        return null;
    }
}
