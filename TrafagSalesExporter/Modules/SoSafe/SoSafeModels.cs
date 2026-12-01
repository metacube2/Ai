namespace TrafagSalesExporter.Modules.SoSafe;

/// <summary>
/// SoSafe Analytics (Auftrag Ingo 2026-12-01): Auswertung der Phishing-Simulation (SoSafe-Export), wer falsch geklickt hat,
/// je Vorgesetztem, mit Mail an die Vorgesetzten (Ermahnung, danach Schulung). appsettings <c>SoSafe</c>.
/// Doku docs/SOSAFE_ANALYTICS_2026-12-01.md. Personendaten liegen nur in der eigenen DB auf dem Server, nie im Repository.
/// </summary>
public sealed class SoSafeOptions
{
    public const string SectionName = "SoSafe";

    /// <summary>Aus: Seite meldet "nicht aktiviert", keine Datenbank.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Leer = &lt;ContentRoot&gt;\sosafe\sosafe.db. Relative Pfade gelten ab ContentRoot.</summary>
    public string DatabasePath { get; set; } = string.Empty;

    /// <summary>Klick weniger als so viele Sekunden nach dem Versand gilt als fraglich (vermutlich Link-Scanner).</summary>
    public int FraglichSekunden { get; set; } = 60;

    /// <summary>Erstbericht: so viele Monate bis gestern.</summary>
    public int ErstberichtMonate { get; set; } = 6;

    /// <summary>Tagesbackups so viele Tage behalten.</summary>
    public int BackupKeepDays { get; set; } = 60;

    /// <summary>AD-Abfrage je Person hoechstens so lange.</summary>
    public int AdTimeoutSekunden { get; set; } = 5;

    /// <summary>Benutzername des Seiten-Logins (Nachtrag 3 Ingo 2026-12-01: „Sosafe“, Gross/Klein egal).</summary>
    public string LoginUsername { get; set; } = "Sosafe";

    /// <summary>
    /// SHA-256-Hash des Passworts. Nie in appsettings: setzt Ingo unter Admin Bereich &gt; Passwoerter (Cockpit-DB, Tabelle
    /// AccessPasswords, Bereich „sosafe“), <c>AccessPasswordPostConfigure</c> legt ihn hier ab. Leer = Seite gesperrt.
    /// </summary>
    public string LoginPasswordHash { get; set; } = string.Empty;

    public SoSafeMailOptions Mail { get; set; } = new();
}


/// <summary>Eine Zustellung der Simulation (eine Zeile im SoSafe-Export).</summary>
public sealed class SsZustellung
{
    public long Id { get; set; }
    public string KampagnenId { get; set; } = string.Empty;
    public string KampagnenName { get; set; } = string.Empty;
    public string TemplateId { get; set; } = string.Empty;
    public string TemplateName { get; set; } = string.Empty;
    public string Betreff { get; set; } = string.Empty;
    /// <summary>Kleingeschrieben.</summary>
    public string Mail { get; set; } = string.Empty;
    public string Vorname { get; set; } = string.Empty;
    public string Nachname { get; set; } = string.Empty;
    public string Sprache { get; set; } = string.Empty;
    public string Nutzergruppe { get; set; } = string.Empty;
    public string MailStatus { get; set; } = string.Empty;
    public DateTime Gesendet { get; set; }
    public DateTime? Geoeffnet { get; set; }
    public DateTime? Geklickt { get; set; }
    public DateTime? Interagiert { get; set; }
    public DateTime? Gelernt { get; set; }
    public DateTime? Geantwortet { get; set; }
    public DateTime? Gemeldet { get; set; }
    public bool Mobile { get; set; }
    public bool Landingpage { get; set; }
    public DateTime ImportiertAm { get; set; }
    public DateTime AktualisiertAm { get; set; }
    /// <summary>Ein fraglicher Klick zaehlt erst, wenn ihn jemand bestaetigt hat.</summary>
    public string? BestaetigtVon { get; set; }
    public DateTime? BestaetigtAm { get; set; }

    public string Name => $"{Vorname} {Nachname}".Trim();
}

public sealed class SsImport
{
    public long Id { get; set; }
    public DateTime Zeit { get; set; }
    public string Benutzer { get; set; } = string.Empty;
    public string Datei { get; set; } = string.Empty;
    public int Zeilen { get; set; }
    public int Neu { get; set; }
    public int Aktualisiert { get; set; }
    public int Fehler { get; set; }
    public string? Hinweis { get; set; }
}

/// <summary>Person (je Mailadresse): Ergebnis der AD-Suche und ein von Hand gesetzter Vorgesetzter.</summary>
public sealed class SsPerson
{
    /// <summary>Kleingeschrieben.</summary>
    public string Mail { get; set; } = string.Empty;
    public bool AdGefunden { get; set; }
    public string? AdKonto { get; set; }
    public bool AdDeaktiviert { get; set; }
    public string? ManagerName { get; set; }
    public string? ManagerMail { get; set; }
    public DateTime? AdGeladenAm { get; set; }
    public string? AdFehler { get; set; }
    public string? OverrideName { get; set; }
    public string? OverrideMail { get; set; }
    public string? OverrideVon { get; set; }
    public DateTime? OverrideAm { get; set; }
}

/// <summary>Vorgesetzter fuer alle Personen einer Nutzergruppe (Nachtrag Ingo 2026-12-01). Werte nur in der DB, nie im Code.</summary>
public sealed class SsGruppenregel
{
    /// <summary>Exakt wie im Export, z. B. ACL-SoSafe-US-Mitarbeiter.</summary>
    public string Nutzergruppe { get; set; } = string.Empty;
    public string VorgesetzterName { get; set; } = string.Empty;
    public string VorgesetzterMail { get; set; } = string.Empty;
    public string GeaendertVon { get; set; } = string.Empty;
    public DateTime GeaendertAm { get; set; }
}

public sealed class SsMailProtokoll
{
    public long Id { get; set; }
    /// <summary>z. B. "6M:2026-06-01:2026-11-30" oder "KW:2026-11-23".</summary>
    public string Zeitraum { get; set; } = string.Empty;
    public string VorgesetzterName { get; set; } = string.Empty;
    /// <summary>Kleingeschrieben.</summary>
    public string VorgesetzterMail { get; set; } = string.Empty;
    /// <summary>Tatsaechlicher Empfaenger (im Testmodus die Testadresse).</summary>
    public string Empfaenger { get; set; } = string.Empty;
    public int Personen { get; set; }
    public int Klicks { get; set; }
    /// <summary>"gesendet", "test" oder "fehler".</summary>
    public string Status { get; set; } = string.Empty;
    public DateTime Zeit { get; set; }
    public string Benutzer { get; set; } = string.Empty;
    public string? Fehler { get; set; }
}
