namespace AgentMonitor.Core.Mail;

/// <summary>Werkzeuge einer Analyse: verfuegbare eingebaute Werkzeuge, Freigaben und Sperren.</summary>
public sealed record AnalysisToolSet(
    IReadOnlyList<string> BuiltinTools,
    IReadOnlyList<string> Allowed,
    IReadOnlyList<string> Disallowed);

/// <summary>
/// Baut die Werkzeugliste und die Befehlszeile fuer die stille Analyse mit <c>claude -p</c>.
/// Geprueft am 26.11.2026 gegen Claude Code 2.1.332:
/// <list type="bullet">
/// <item><c>--restricted</c> ignoriert die Einstellungsdateien (u. a. die 115 Bash-Freigaben in
/// <c>.claude/settings.local.json</c> des Repos und den Auto-Modus) und gibt Bash nur, wenn <c>--tools</c> es nennt.</item>
/// <item><c>--permission-mode dontAsk</c> lehnt alles ab, was nicht in <c>--allowedTools</c> steht, auch nicht
/// erlaubte MCP-Werkzeuge. Ausnahme: Claude Code gibt reine Lesebefehle (<c>echo</c>, <c>git status</c>) selbst frei;
/// deshalb kommt Bash nur in <c>--tools</c>, wenn ein SAP-Schalter an ist.</item>
/// <item>Muster <c>Bash(befehl *)</c> greifen als Praefix; <c>&amp;&amp;</c>, <c>;</c>, <c>&gt;</c> und <c>$(…)</c> werden abgelehnt.</item>
/// </list>
/// </summary>
public static class AnalysisCommand
{
    /// <summary>Immer erlaubt: lesen, suchen, Doku-Suche, nur lesende Mail-/Teams-Suche.</summary>
    public static readonly string[] AlwaysAllowed =
    [
        "Read",
        "Grep",
        "Glob",
        // Laedt nur Werkzeugbeschreibungen; ohne es sind die verzoegert geladenen M365-Werkzeuge nicht aufrufbar (getestet 26.11.).
        "ToolSearch",
        "mcp__doku-suche__qdrant-find",
        "mcp__claude_ai_Microsoft_365__outlook_email_search",
        "mcp__claude_ai_Microsoft_365__read_resource",
        "mcp__claude_ai_Microsoft_365__chat_message_search",
    ];

    /// <summary>Befehlsform fuer T76 (DPAPI-Ablage; -NonInteractive, damit ein fehlendes Passwort nicht haengen bleibt).</summary>
    public const string T76Prefix = "powershell -NoProfile -NonInteractive -ExecutionPolicy Bypass -File .tmp_sap_probe/RunSapProbe.ps1";

    public static readonly string[] T76Allowed =
    [
        $"Bash({T76Prefix} table-read *)",
        $"Bash({T76Prefix} abap-read *)",
    ];

    public static readonly string[] P76Scripts =
    [
        ".tmp_sap_probe/P76Lesen.vbs",
        ".tmp_sap_probe/P76Se16Export.vbs",
        ".tmp_sap_probe/P76SitzungSchliessen.vbs",
    ];

    public static IEnumerable<string> P76Allowed => P76Scripts.Select(s => $"Bash(cscript //nologo {s} *)");

    /// <summary>Immer gesperrt, unabhaengig von den Schaltern (zusaetzlich zu dontAsk).</summary>
    public static readonly string[] AlwaysDisallowed =
    [
        "Edit",
        "Write",
        "NotebookEdit",
        "PowerShell",
        "WebFetch",
        "WebSearch",
        "Agent",
        "mcp__claude_ai_Claude_Docs",
        "mcp__claude_ai_Claude_Data",
    ];

    public static AnalysisToolSet Tools(AnalysisPermissions p)
    {
        var allowed = new List<string>(AlwaysAllowed);
        if (p.T76Read) allowed.AddRange(T76Allowed);
        if (p.P76Read) allowed.AddRange(P76Allowed);
        var builtin = new List<string> { "Read", "Grep", "Glob", "ToolSearch" };
        if (p.T76Read || p.P76Read) builtin.Add("Bash");
        return new AnalysisToolSet(builtin, allowed, AlwaysDisallowed);
    }

    /// <summary>
    /// Argumente fuer claude.exe (ohne Shell, jedes Element ein Argument). Der Prompt geht ueber stdin.
    /// </summary>
    public static IReadOnlyList<string> Arguments(AnalysisPermissions p, string mailFolder, string? mcpConfigPath)
    {
        var tools = Tools(p);
        var args = new List<string>
        {
            "-p",
            "--output-format", "json",
            "--restricted",
            "--permission-mode", "dontAsk",
            "--permission-prompts", "none",
            "--no-session-persistence",
            "--tools", string.Join(",", tools.BuiltinTools),
            "--add-dir", mailFolder,
        };
        if (!string.IsNullOrEmpty(mcpConfigPath))
        {
            args.Add("--mcp-config");
            args.Add(mcpConfigPath);
        }
        // Variadische Optionen zuletzt, jede Freigabe als eigenes Argument (Muster enthalten Leerzeichen).
        args.Add("--allowedTools");
        args.AddRange(tools.Allowed);
        args.Add("--disallowedTools");
        args.AddRange(tools.Disallowed);
        return args;
    }
}
