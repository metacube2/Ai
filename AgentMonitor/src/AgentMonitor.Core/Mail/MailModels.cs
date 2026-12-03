namespace AgentMonitor.Core.Mail;

/// <summary>Eine gelesene Mail, so wie die Quelle (Outlook) sie liefert. Nur Daten.</summary>
public sealed record MailMessageData
{
    public required string EntryId { get; init; }
    public string SenderName { get; init; } = "";
    /// <summary>Aufgeloeste SMTP-Adresse (bei Exchange-Absendern nicht die X500-Adresse).</summary>
    public string SenderAddress { get; init; } = "";
    public string To { get; init; } = "";
    public string Cc { get; init; } = "";
    public DateTimeOffset Received { get; init; }
    public string Subject { get; init; } = "";
    public string Body { get; init; } = "";
    public IReadOnlyList<string> AttachmentNames { get; init; } = [];

    /// <summary>
    /// Text (und An/Cc) per COM nicht lesbar: Outlook stuft externe Programme auf dem Entwicklungsrechner als nicht
    /// vertrauenswuerdig ein (Object Model Guard, Richtlinie der IT) und liefert geschuetzte Felder leer.
    /// Die Analyse liest den Text dann nur lesend ueber die Microsoft-365-Mailsuche.
    /// </summary>
    public bool TextBlocked => Body.Trim().Length == 0;
}

/// <summary>Ergebnis eines Abrufs bei der Quelle.</summary>
public sealed record MailFetchResult(bool Available, string Message, IReadOnlyList<MailMessageData> Mails)
{
    public static MailFetchResult NotAvailable(string message) => new(false, message, []);
}

/// <summary>
/// Nur lesende Mailquelle (Outlook über COM). Verschiebt nichts, markiert nichts als gelesen, sendet nichts.
/// Der Monitor sendet seit 26.11.2026 ueberhaupt nicht mehr (Antworten nur als Entwurf, siehe <see cref="ReplyQueue"/>).
/// </summary>
public interface IMailSource
{
    /// <summary>
    /// Liefert die Mails seit <paramref name="since"/> von den uebergebenen (aktiven) Absenderadressen.
    /// <see cref="MailMessageData.SenderAddress"/> ist die Adresse aus der Liste, die getroffen hat.
    /// Outlook filtert selbst (Restrict auf PR_SENDER_SMTP_ADDRESS, ohne Gross-/Kleinschreibung); das geht auch,
    /// wenn die Absenderfelder fuer externe Programme gesperrt sind, und loest X500-Absender auf.
    /// </summary>
    MailFetchResult FetchSince(DateTimeOffset since, IReadOnlyList<string> senderAddresses);

    /// <summary>Speichert die Anhaenge einer Mail (nur speichern, nie entpacken, nie ausfuehren) und liefert die Dateinamen.</summary>
    IReadOnlyList<string> SaveAttachments(string entryId, string folder);
}

public enum MailCardStatus
{
    /// <summary>Abgelegt, Analyse steht in der Warteschlange.</summary>
    Queued,
    /// <summary>Analyse laeuft.</summary>
    Analyzing,
    /// <summary>Analyse fertig.</summary>
    Analyzed,
    /// <summary>Analyse fehlgeschlagen (Knopf „erneut“).</summary>
    Failed,
    /// <summary>Abgelegt, aber bewusst nicht analysiert (z. B. aeltere Mails beim ersten Abruf; Knopf „analysieren“).</summary>
    NotAnalyzed,
}

/// <summary>Eine Karte im Mail-Wächter.</summary>
public sealed class MailCard
{
    public string Id { get; set; } = "";
    public string EntryId { get; set; } = "";
    public string Folder { get; set; } = "";
    public string SenderName { get; set; } = "";
    public string SenderAddress { get; set; } = "";
    /// <summary>Name aus der Absenderliste (fuer Anrede), nicht aus der Mail.</summary>
    public string WatchedName { get; set; } = "";
    public string Subject { get; set; } = "";
    public DateTimeOffset Received { get; set; }
    public int AttachmentCount { get; set; }
    /// <summary>Text per COM gesperrt; die Analyse liest ihn ueber die Microsoft-365-Mailsuche.</summary>
    public bool TextBlocked { get; set; }
    public MailCardStatus Status { get; set; } = MailCardStatus.Queued;
    public AnalysisResult? Analysis { get; set; }
    public string? Error { get; set; }
    public DateTimeOffset? AnalyzedAt { get; set; }
    /// <summary>„Erledigt/Ignorieren“: Karte ausgeblendet, Mail bleibt als verarbeitet gemerkt.</summary>
    public bool Dismissed { get; set; }
}
