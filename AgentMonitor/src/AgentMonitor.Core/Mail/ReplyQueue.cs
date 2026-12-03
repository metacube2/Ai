using System.Globalization;
using System.Text;
using System.Text.Json;

namespace AgentMonitor.Core.Mail;

public enum ReplyState
{
    /// <summary>Vorschlag der Analyse, noch nichts gespeichert.</summary>
    Open,
    /// <summary>Als .eml/.json gespeichert; weiter im Register (DraftRegister).</summary>
    DraftSaved,
    /// <summary>Nicht mehr verwendet (Stand vor dem Register), nur damit alte Zustandsdateien lesbar bleiben.</summary>
    PreparedInOwa,
    /// <summary>Nicht mehr verwendet (Stand vor dem Register), nur damit alte Zustandsdateien lesbar bleiben.</summary>
    Skipped,
}

/// <summary>Ein Antwortvorschlag der Analyse. Haekchen standardmaessig aus.</summary>
public sealed class ReplyEntry
{
    public string Id { get; set; } = "";
    public string CardId { get; set; } = "";
    public string MailEntryId { get; set; } = "";
    public string Folder { get; set; } = "";
    /// <summary>Adresse des Originalabsenders aus der Absenderliste; einziger Empfaenger.</summary>
    public string Recipient { get; set; } = "";
    public string RecipientName { get; set; } = "";
    public string OriginalSubject { get; set; } = "";
    public DateTimeOffset OriginalReceived { get; set; }
    public string Subject { get; set; } = "";
    public string Body { get; set; } = "";
    public bool Checked { get; set; }
    public DateTimeOffset Created { get; set; }
    public bool Removed { get; set; }
    public string? Error { get; set; }
    public ReplyState State { get; set; } = ReplyState.Open;
    /// <summary>Id des zuletzt gespeicherten Entwurfs im Register.</summary>
    public string? DraftId { get; set; }
}

public sealed record DraftOutcome(ReplyEntry Entry, DraftRecord? Draft, string? Error);

/// <summary>
/// Antwortvorschlaege (Wunsch des Auftraggebers 26.11.2026). Der Monitor sendet NIE: Angehakte Vorschlaege werden als ungesendete
/// .eml (X-Unsent: 1) und .json unter mail\entwuerfe gespeichert und im Register (<see cref="DraftRegister"/>) gefuehrt.
/// </summary>
public static class ReplyQueue
{
    public const string DraftsFolderName = "entwuerfe";

    private static readonly CultureInfo DeCh = new("de-CH");

    /// <summary>Betreff der Antwort: „AW: …“, ohne doppeltes AW/RE.</summary>
    public static string ReplySubject(string subject)
    {
        var s = (subject ?? "").Trim();
        if (s.StartsWith("AW:", StringComparison.OrdinalIgnoreCase) || s.StartsWith("RE:", StringComparison.OrdinalIgnoreCase))
            return "AW: " + s[3..].Trim();
        return "AW: " + s;
    }

    /// <summary>
    /// Legt einen Vorschlag aus dem Antwortentwurf einer Analyse an. Nur wenn „Antworttext sofort erstellen“ an ist
    /// und die Analyse einen Entwurf hat; pro Karte hoechstens ein offener Vorschlag (ein neuer ersetzt den Text).
    /// </summary>
    public static ReplyEntry? AddFromAnalysis(List<ReplyEntry> replies, MailCard card, AnalysisResult analysis, bool draftEnabled, DateTimeOffset now)
    {
        if (!draftEnabled || string.IsNullOrWhiteSpace(analysis.AntwortEntwurf)) return null;
        var open = replies.FirstOrDefault(r => r.CardId == card.Id && r.State == ReplyState.Open && !r.Removed);
        if (open is not null)
        {
            open.Body = analysis.AntwortEntwurf!;
            open.Checked = false;
            open.Error = null;
            return open;
        }
        var e = new ReplyEntry
        {
            Id = $"{card.Id}_{now:HHmmss}",
            CardId = card.Id,
            MailEntryId = card.EntryId,
            Folder = card.Folder,
            Recipient = card.SenderAddress,
            RecipientName = card.SenderName.Length > 0 ? card.SenderName : card.WatchedName,
            OriginalSubject = card.Subject,
            OriginalReceived = card.Received,
            Subject = ReplySubject(card.Subject),
            Body = analysis.AntwortEntwurf!,
            Created = now,
            Checked = false,
        };
        replies.Add(e);
        return e;
    }

    /// <summary>Die Vorschlaege, die „Angehakte als Entwurf speichern“ speichern wuerde.</summary>
    public static IReadOnlyList<ReplyEntry> Checked(IEnumerable<ReplyEntry> replies) =>
        replies.Where(r => r.Checked && !r.Removed && r.State == ReplyState.Open &&
                           r.Body.Trim().Length > 0 && r.Recipient.Trim().Length > 0).ToList();

    // ------------------------------------------------------------------ .eml

    /// <summary>Dateiname ohne Endung: <c>HHMM_kurzid</c>.</summary>
    public static string DraftStem(DateTimeOffset savedAt, string mailEntryId) => $"{savedAt:HHmm}_{MailStore.ShortId(mailEntryId)}";

    public static string DraftFolder(string draftsRoot, DateTimeOffset savedAt) => Path.Combine(draftsRoot, savedAt.ToString("yyyy-MM-dd"));

    /// <summary>
    /// Ungesendete Mail als .eml: <c>X-Unsent: 1</c> (Outlook oeffnet sie als Entwurf), kein From, To nur die Adresse
    /// des Originalabsenders, Betreff nach RFC 2047, Text UTF-8 base64. Unter dem Antworttext ein Zitatblock mit
    /// Von/Gesendet/Betreff des Originals und, falls vorhanden, dem Originaltext.
    /// </summary>
    public static string BuildEml(ReplyEntry r, string? originalText)
    {
        var body = new StringBuilder();
        body.Append(Normalize(r.Body).TrimEnd()).Append("\r\n\r\n");
        body.Append("-----Ursprüngliche Nachricht-----\r\n");
        body.Append("Von: ").Append(r.RecipientName.Length > 0 ? $"{r.RecipientName} <{r.Recipient}>" : r.Recipient).Append("\r\n");
        body.Append("Gesendet: ").Append(r.OriginalReceived.ToString("dddd, d. MMMM yyyy HH:mm", DeCh)).Append("\r\n");
        body.Append("Betreff: ").Append(r.OriginalSubject).Append("\r\n");
        if (!string.IsNullOrWhiteSpace(originalText))
            body.Append("\r\n").Append(Normalize(originalText!).TrimEnd()).Append("\r\n");

        var eml = new StringBuilder();
        eml.Append("X-Unsent: 1\r\n");
        eml.Append("To: ").Append(SenderFilter.Normalize(r.Recipient)).Append("\r\n");
        eml.Append("Subject: ").Append(EncodeHeader(r.Subject)).Append("\r\n");
        eml.Append("MIME-Version: 1.0\r\n");
        eml.Append("Content-Type: text/plain; charset=\"utf-8\"\r\n");
        eml.Append("Content-Transfer-Encoding: base64\r\n");
        eml.Append("\r\n");
        var b64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(body.ToString()));
        for (var i = 0; i < b64.Length; i += 76) eml.Append(b64, i, Math.Min(76, b64.Length - i)).Append("\r\n");
        return eml.ToString();
    }

    private static string Normalize(string s) => s.Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", "\r\n");

    /// <summary>RFC 2047: reines ASCII bleibt, sonst UTF-8-B-Woerter, gefaltet.</summary>
    public static string EncodeHeader(string value)
    {
        value ??= "";
        if (value.All(c => c >= 0x20 && c < 0x7F) && !value.Contains("=?")) return value;
        var words = new List<string>();
        var chunk = new StringBuilder();
        foreach (var rune in value.EnumerateRunes())
        {
            var candidate = chunk.ToString() + rune.ToString();
            // 39 Byte → 52 Zeichen base64 + 12 Rahmen = 64; mit „Subject: “ unter 76 Zeichen je Zeile
            if (Encoding.UTF8.GetByteCount(candidate) > 39 && chunk.Length > 0)
            {
                words.Add(Word(chunk.ToString()));
                chunk.Clear();
            }
            chunk.Append(rune.ToString());
        }
        if (chunk.Length > 0) words.Add(Word(chunk.ToString()));
        return string.Join("\r\n ", words);

        static string Word(string s) => "=?UTF-8?B?" + Convert.ToBase64String(Encoding.UTF8.GetBytes(s)) + "?=";
    }

    /// <summary>Begleitdatei je Entwurf (fuer den Benutzer und den Chrome-Lauf).</summary>
    public static string BuildJson(ReplyEntry r, string draftId) => JsonSerializer.Serialize(new
    {
        id = draftId,
        entry_id = r.MailEntryId,
        absender_name = r.RecipientName,
        absender_adresse = r.Recipient,
        original_betreff = r.OriginalSubject,
        eingang = r.OriginalReceived.ToString("yyyy-MM-ddTHH:mm:sszzz"),
        eingang_utc = r.OriginalReceived.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss'Z'"),
        antwort_betreff = r.Subject,
        antworttext = r.Body,
    }, new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

    /// <summary>
    /// Speichert alle angehakten Vorschlaege als .eml und .json und traegt sie mit „eml gespeichert“ ins Register ein.
    /// Ein Fehler betrifft nur seinen Vorschlag. Sendet nichts.
    /// </summary>
    public static IReadOnlyList<DraftOutcome> SaveChecked(IEnumerable<ReplyEntry> replies, DraftRegister register, string draftsRoot,
        DateTimeOffset now, Func<ReplyEntry, string?> originalText)
    {
        var results = new List<DraftOutcome>();
        foreach (var r in Checked(replies))
        {
            try
            {
                var folder = DraftFolder(draftsRoot, now);
                Directory.CreateDirectory(folder);
                var id = register.NewId(now, r.MailEntryId);
                var stem = DraftStem(now, r.MailEntryId) + (id.EndsWith(DraftStem(now, r.MailEntryId), StringComparison.Ordinal) ? "" : id[id.LastIndexOf('_')..]);
                var eml = Path.Combine(folder, stem + ".eml");
                var json = Path.Combine(folder, stem + ".json");
                File.WriteAllText(eml, BuildEml(r, originalText(r)), new UTF8Encoding(false));
                File.WriteAllText(json, BuildJson(r, id), new UTF8Encoding(false));
                var rec = register.Add(new DraftRecord
                {
                    Id = id,
                    ReplyId = r.Id,
                    MailEntryId = r.MailEntryId,
                    Recipient = r.Recipient,
                    RecipientName = r.RecipientName,
                    Subject = r.Subject,
                    OriginalSubject = r.OriginalSubject,
                    OriginalReceived = r.OriginalReceived,
                    EmlPath = eml,
                    JsonPath = json,
                }, now);
                r.State = ReplyState.DraftSaved;
                r.DraftId = id;
                r.Checked = false;
                r.Error = null;
                results.Add(new DraftOutcome(r, rec, null));
            }
            catch (Exception ex)
            {
                r.Error = ex.Message;
                results.Add(new DraftOutcome(r, null, ex.Message));
            }
        }
        return results;
    }
}
