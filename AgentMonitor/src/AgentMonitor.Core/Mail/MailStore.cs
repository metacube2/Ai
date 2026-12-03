using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AgentMonitor.Core.Mail;

/// <summary>Gespeicherter Zustand des Mail-Wächters (zustand.json im Mailordner).</summary>
public sealed class MailWatchState
{
    /// <summary>Stichtag: aeltere Mails werden nie verarbeitet. Beim ersten Abruf heute 00:00.</summary>
    public DateTimeOffset? Cutoff { get; set; }
    /// <summary>Bereits verarbeitete Mails (Outlook-EntryID); werden nie zweimal abgelegt oder analysiert.</summary>
    public HashSet<string> ProcessedEntryIds { get; set; } = new(StringComparer.Ordinal);
    public List<MailCard> Cards { get; set; } = [];
    public List<ReplyEntry> Replies { get; set; } = [];
    public DateTimeOffset? LastPoll { get; set; }
}

/// <summary>
/// Ablage unter %LOCALAPPDATA%\AgentMonitor\mail: je Mail ein Ordner <c>JJJJ-MM-TT_HHMM_kurzid</c> mit
/// mail.txt, Anhaengen, prompt.txt, antwort_roh.json und analyse.json.
/// </summary>
public sealed class MailStore
{
    public const string MailFile = "mail.txt";
    public const string PromptFile = "prompt.txt";
    public const string RawFile = "antwort_roh.json";
    public const string AnalysisFile = "analyse.json";
    public const string ErrorFile = "fehler.txt";
    public const string SentLogFile = "gesendet.txt";
    public const string StateFile = "zustand.json";

    private static readonly string[] Reserved = [MailFile, PromptFile, RawFile, AnalysisFile, ErrorFile, SentLogFile, StateFile];

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public string Root { get; }

    public MailStore(string root) => Root = root;

    public static string DefaultRoot =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AgentMonitor", "mail");

    /// <summary>Kurze, stabile Kennung aus der EntryID (8 Hex-Zeichen aus SHA-256).</summary>
    public static string ShortId(string entryId)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(entryId));
        return Convert.ToHexString(hash, 0, 4).ToLowerInvariant();
    }

    /// <summary>Ordnername <c>JJJJ-MM-TT_HHMM_kurzid</c> in Ortszeit der Mail.</summary>
    public static string FolderName(DateTimeOffset received, string entryId) =>
        $"{received:yyyy-MM-dd_HHmm}_{ShortId(entryId)}";

    /// <summary>Text der Ablage: Von, An, Datum, Betreff, Text.</summary>
    public static string FormatMail(MailMessageData m)
    {
        var sb = new StringBuilder();
        sb.Append("Von: ").Append(m.SenderName);
        if (m.SenderAddress.Length > 0) sb.Append(" <").Append(m.SenderAddress).Append('>');
        sb.AppendLine();
        sb.Append("An: ").AppendLine(m.To.Length > 0 ? m.To : m.TextBlocked ? "(per Outlook-COM gesperrt)" : "");
        if (m.Cc.Length > 0) sb.Append("Cc: ").AppendLine(m.Cc);
        sb.Append("Datum: ").AppendLine(m.Received.ToString("dd.MM.yyyy HH:mm 'UTC'zzz"));
        sb.Append("Betreff: ").AppendLine(m.Subject);
        if (m.AttachmentNames.Count > 0) sb.Append("Anhänge: ").AppendLine(string.Join(", ", m.AttachmentNames));
        sb.AppendLine();
        if (m.TextBlocked)
            sb.AppendLine("[Text per Outlook-COM gesperrt: Outlook stuft externe Programme auf diesem Laptop als nicht " +
                          "vertrauenswürdig ein (Richtlinie der IT). Die Analyse liest den Text nur lesend über die " +
                          "Microsoft-365-Mailsuche.]");
        else
            sb.AppendLine(m.Body.Replace("\r\n", "\n").Replace("\n", Environment.NewLine).TrimEnd());
        return sb.ToString();
    }

    /// <summary>
    /// Sicherer Dateiname fuer einen Anhang: nur der Name (kein Pfad), ungueltige Zeichen ersetzt, keine
    /// Kollision mit den Dateien der Ablage.
    /// </summary>
    public static string SafeAttachmentName(string name, ISet<string> taken)
    {
        var n = (name ?? "").Replace('/', '_').Replace('\\', '_');
        foreach (var c in Path.GetInvalidFileNameChars()) n = n.Replace(c, '_');
        n = n.Trim().TrimStart('.').Trim();
        if (n.Length == 0) n = "anhang";
        if (n.Length > 120) n = n[..80] + "_" + n[^39..];
        if (Reserved.Any(r => string.Equals(r, n, StringComparison.OrdinalIgnoreCase))) n = "anhang_" + n;
        var candidate = n;
        var i = 2;
        while (taken.Contains(candidate))
        {
            candidate = Path.GetFileNameWithoutExtension(n) + $"_{i++}" + Path.GetExtension(n);
        }
        taken.Add(candidate);
        return candidate;
    }

    public string FolderPath(MailCard card) => Path.Combine(Root, card.Folder);

    public string CreateFolder(string folderName)
    {
        var path = Path.Combine(Root, folderName);
        Directory.CreateDirectory(path);
        return path;
    }

    public void WriteText(string folder, string file, string content) =>
        File.WriteAllText(Path.Combine(folder, file), content, new UTF8Encoding(false));

    public void AppendText(string folder, string file, string content) =>
        File.AppendAllText(Path.Combine(folder, file), content, new UTF8Encoding(false));

    public string SerializeAnalysis(AnalysisResult r) => JsonSerializer.Serialize(r, Json);

    public MailWatchState LoadState()
    {
        try
        {
            var path = Path.Combine(Root, StateFile);
            if (File.Exists(path))
            {
                var s = JsonSerializer.Deserialize<MailWatchState>(File.ReadAllText(path), Json);
                if (s is not null)
                {
                    s.ProcessedEntryIds = new HashSet<string>(s.ProcessedEntryIds, StringComparer.Ordinal);
                    return s;
                }
            }
        }
        catch (Exception)
        {
            // Unlesbar: lieber neu beginnen als abstuerzen. Stichtag wird neu auf heute gesetzt.
        }
        return new MailWatchState();
    }

    public void SaveState(MailWatchState state)
    {
        Directory.CreateDirectory(Root);
        var path = Path.Combine(Root, StateFile);
        var tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(state, Json), new UTF8Encoding(false));
        File.Move(tmp, path, overwrite: true);
    }
}
