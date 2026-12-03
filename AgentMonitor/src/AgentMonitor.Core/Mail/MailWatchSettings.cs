namespace AgentMonitor.Core.Mail;

/// <summary>Ein beobachteter Absender (Einstellungsseite „Mail-Wächter“).</summary>
public sealed class MailSenderEntry
{
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public bool Enabled { get; set; } = true;

    /// <summary>Vorname fuer Anrede und Antwortentwurf („Erika Muster“ → „Erika“).</summary>
    public string FirstName
    {
        get
        {
            var n = Name.Trim();
            if (n.Length == 0)
            {
                // Ohne Namen: Teil vor dem Punkt bzw. @ der Adresse („erika.muster@…“ → „Erika“).
                var local = Address.Split('@')[0].Split('.')[0].Trim();
                return local.Length == 0 ? "" : char.ToUpperInvariant(local[0]) + local[1..];
            }
            // „Muster, Erika“ (Outlook-Schreibweise) und „Erika Muster“ beide verstehen.
            if (n.Contains(',')) return n.Split(',', 2)[1].Trim().Split(' ')[0];
            return n.Split(' ')[0];
        }
    }

    public MailSenderEntry Clone() => new() { Name = Name, Address = Address, Enabled = Enabled };
}

/// <summary>
/// Einstellungen des Mail-Wächters. Gespeichert in %APPDATA%\AgentMonitor\settings.json unter „Mail“.
/// Die drei Rechte-Schalter sind standardmaessig aus (Entscheid des Auftraggebers 26.11.2026). Nicht einstellbar und
/// immer gesperrt: SAP schreiben, Transporte, Deploy, Mail senden, Dateien im Repo aendern, Commits.
/// Seit 03.12.2026 ohne Vorgaben im Code (das Repo ist oeffentlich): Absenderliste und Arbeitsordner stehen nur in
/// der lokalen settings.json. Eine bestehende Einrichtung hat beide dort schon gespeichert und arbeitet unveraendert weiter;
/// eine neue beginnt mit leerer Liste und ohne Arbeitsordner, der Wächter bleibt dann untaetig.
/// </summary>
public sealed class MailWatchSettings
{
    /// <summary>Kein Arbeitsordner vorgegeben: ohne eingetragenen, vorhandenen Ordner ruft der Wächter nicht ab.</summary>
    public const string DefaultRepo = "";

    /// <summary>Wächter an oder aus (ohne Einfluss auf den uebrigen Monitor).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Abrufintervall in Minuten, Standard 30.</summary>
    public int IntervalMinutes { get; set; } = 30;

    /// <summary>Beobachtete Absender; im Code leer, gefuellt nur ueber die Einstellungsseite bzw. die settings.json.</summary>
    public List<MailSenderEntry> Senders { get; set; } = [];

    /// <summary>Analyse darf T76 lesen (RunSapProbe table-read / abap-read), ohne zu fragen.</summary>
    public bool AllowT76Read { get; set; }

    /// <summary>Analyse darf P76 lesen (nur P76Lesen/P76Se16Export/P76SitzungSchliessen), ohne zu fragen.</summary>
    public bool AllowP76Read { get; set; }

    /// <summary>Analyse erstellt sofort einen Antwortentwurf (dann auch Eintrag in der Antwort-Warteschlange).</summary>
    public bool DraftReply { get; set; }

    /// <summary>Zeitlimit je Analyse in Minuten.</summary>
    public int AnalysisTimeoutMinutes { get; set; } = 15;

    /// <summary>Arbeitsordner der Analyse und der Claude-Sitzung.</summary>
    public string RepoPath { get; set; } = DefaultRepo;

    /// <summary>
    /// Name des Benutzers fuer den Analyse-Prompt („fuer wen“, Gruss im Antwortentwurf), seit 03.12.2026. Nur lokal in der
    /// settings.json; leer = neutral („den Benutzer“, Gruss ohne Namen).
    /// </summary>
    public string UserName { get; set; } = "";

    /// <summary>Rolle und Firma des Benutzers als Freitext fuer den Prompt, z. B. „Einkauf bei Beispiel AG“; leer = weggelassen.</summary>
    public string UserRole { get; set; } = "";

    [System.Text.Json.Serialization.JsonIgnore]
    public MailUser User => new(UserName, UserRole);

    /// <summary>Felder, die diese Version nicht kennt (aus einer neueren), bleiben beim Speichern erhalten.</summary>
    [System.Text.Json.Serialization.JsonExtensionData]
    public Dictionary<string, System.Text.Json.JsonElement>? Extra { get; set; }

    public TimeSpan Interval => TimeSpan.FromMinutes(Math.Clamp(IntervalMinutes, 1, 24 * 60));

    public TimeSpan AnalysisTimeout => TimeSpan.FromMinutes(Math.Clamp(AnalysisTimeoutMinutes, 1, 120));

    public AnalysisPermissions Permissions => new(AllowT76Read, AllowP76Read, DraftReply);

    public MailWatchSettings Clone() => new()
    {
        Enabled = Enabled,
        IntervalMinutes = IntervalMinutes,
        Senders = Senders.Select(s => s.Clone()).ToList(),
        AllowT76Read = AllowT76Read,
        AllowP76Read = AllowP76Read,
        DraftReply = DraftReply,
        AnalysisTimeoutMinutes = AnalysisTimeoutMinutes,
        RepoPath = RepoPath,
        UserName = UserName,
        UserRole = UserRole,
        Extra = Extra is null ? null : new Dictionary<string, System.Text.Json.JsonElement>(Extra),
    };
}

/// <summary>Rechte einer Analyse. Alles, was hier nicht steht, ist gesperrt.</summary>
public sealed record AnalysisPermissions(bool T76Read, bool P76Read, bool DraftReply)
{
    public static readonly AnalysisPermissions None = new(false, false, false);
}

/// <summary>Vergleicht Absenderadressen mit der Liste (nur aktive Eintraege, ohne Gross-/Kleinschreibung).</summary>
public static class SenderFilter
{
    /// <summary>
    /// Liefert den ersten aktiven Eintrag, dessen Adresse einer der uebergebenen Adressen entspricht.
    /// Mehrere Adressen, weil Outlook bei internen Absendern eine X500-Adresse und daneben die SMTP-Adresse kennt.
    /// </summary>
    public static MailSenderEntry? Match(IEnumerable<MailSenderEntry> senders, params string?[] addresses)
    {
        var wanted = addresses
            .Where(a => !string.IsNullOrWhiteSpace(a))
            .Select(a => Normalize(a!))
            .ToList();
        if (wanted.Count == 0) return null;
        foreach (var s in senders)
        {
            if (!s.Enabled || string.IsNullOrWhiteSpace(s.Address)) continue;
            var mine = Normalize(s.Address);
            if (wanted.Any(w => string.Equals(w, mine, StringComparison.OrdinalIgnoreCase))) return s;
        }
        return null;
    }

    /// <summary>Entfernt Leerraum, spitze Klammern und ein vorangestelltes „SMTP:“.</summary>
    public static string Normalize(string address)
    {
        var a = address.Trim().Trim('<', '>').Trim();
        if (a.StartsWith("SMTP:", StringComparison.OrdinalIgnoreCase)) a = a[5..];
        return a.Trim();
    }

    public static bool LooksLikeSmtp(string? address) =>
        !string.IsNullOrWhiteSpace(address) && address.Contains('@') && !address.TrimStart().StartsWith('/');
}
