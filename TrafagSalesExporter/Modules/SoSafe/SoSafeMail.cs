using System.Net;
using System.Net.Mail;
using TrafagSalesExporter.Services.Mail;

namespace TrafagSalesExporter.Modules.SoSafe;

/// <summary>
/// Mailversand an die Vorgesetzten (Entscheid Ingo 2026-12-01: automatisch per SMTP, Absender ict@trafag.com), appsettings
/// <c>SoSafe:Mail</c>. Versendet wird nur per Knopf auf der Seite, nie im Hintergrund.
/// Passwort nie ins Repository: nur auf dem Server, Umgebungsvariable <c>SoSafe__Mail__Passwort</c> im App-Pool.
/// Seit 2026-12-01 (Entscheid Ingo, ICT: kein Passwort im Klartext; SMTP AUTH Basic endet Ende Dezember 2026) Weg „graph“:
/// Microsoft Graph mit Zertifikat, Einstellungen im gemeinsamen Abschnitt <c>GraphMail</c> (<see cref="Graph"/>).
/// </summary>
public sealed class SoSafeMailOptions
{
    /// <summary>„aus“ (Standard), „test“ (alles nur an <see cref="TestEmpfaenger"/>) oder „smtp“ (an die Vorgesetzten).</summary>
    public string Modus { get; set; } = "aus";
    /// <summary>Versandweg: „smtp“ (Standard) oder „graph“ (Microsoft Graph mit Zertifikat). Gilt fuer test und echt.</summary>
    public string Weg { get; set; } = "smtp";
    /// <summary>Aus dem gemeinsamen Abschnitt <c>GraphMail</c> uebernommen (PostConfigure in der Registrierung).</summary>
    public GraphMailOptions Graph { get; set; } = new();
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public bool Ssl { get; set; } = true;
    public string Benutzer { get; set; } = string.Empty;
    public string Passwort { get; set; } = string.Empty;
    public string Absender { get; set; } = string.Empty;
    public string AbsenderName { get; set; } = "Trafag ICT";
    /// <summary>Im Modus „test“ gehen alle Mails nur an diese Adresse.</summary>
    public string TestEmpfaenger { get; set; } = string.Empty;
    /// <summary>
    /// Stichtag der Klick-Stufen („JJJJ-MM-TT“, Tag der Ankuendigung der IT-Sicherheit). Leer = Regeln noch nicht in Kraft: alle Klicks
    /// fuehren nur zum SoSafe E-Learning (Refresher), keine Stufen, keine HR-Kopie (Entscheid Ingo 01.12.2026).
    /// </summary>
    public string RegelnAb { get; set; } = string.Empty;
    /// <summary>
    /// Kopie an HR ab Stufe 2 (eine oder mehrere Adressen, mit ; getrennt). Im Modus test nie verwendet. Leer = keine Mail an HR
    /// (Entscheid Ingo 01.12.2026: vorerst ohne, spaeter einbauen; offen: Sammelpostfach, HR-Personen, die selbst geklickt haben).
    /// </summary>
    public string HrKopie { get; set; } = string.Empty;

    /// <summary>Blindkopie jeder Mail (z. B. Ablage der ICT), mit ; getrennt; leer = keine. Steht in der Outbox sichtbar.</summary>
    public string BccKopie { get; set; } = string.Empty;
    public List<string> BccAdressen => SoSafeOutbox.Adressen(BccKopie);

    /// <summary>Empfaenger des woechentlichen Logs fuer P&amp;C (Kaderinformation 02.12.2026), mit ; getrennt; leer = kein Log.</summary>
    public string PncLog { get; set; } = string.Empty;
    public List<string> PncAdressen => SoSafeOutbox.Adressen(PncLog);

    /// <summary>Was fehlt fuer einen Testversand aus der Outbox (unabhaengig vom Modus).</summary>
    public List<string> FehltFuerTestversand() => Fehlt().Where(f => !f.StartsWith("Modus ist", StringComparison.Ordinal) && !f.StartsWith("Testempf", StringComparison.Ordinal)).ToList();

    /// <summary>Domaene des Absenders (z. B. trafag.com): Testmails nur an Adressen dieser Domaene.</summary>
    public string AbsenderDomaene => Absender.Contains('@') ? Absender.Trim()[(Absender.Trim().IndexOf('@') + 1)..].ToLowerInvariant() : string.Empty;

    public DateOnly? RegelnAbDatum => DateOnly.TryParseExact(RegelnAb?.Trim(), "yyyy-MM-dd", out var d) ? d : null;
    public List<string> HrAdressen => (HrKopie ?? string.Empty).Split([";", ","], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Where(a => a.Contains('@')).ToList();

    public bool IstTest => string.Equals(Modus?.Trim(), "test", StringComparison.OrdinalIgnoreCase);
    /// <summary>Echter Versand: Modus „echt“ (seit 02.12.2026) oder der alte Wert „smtp“; der Weg (SMTP oder Graph) steht in <see cref="Weg"/>.</summary>
    public bool IstSmtp => Modus?.Trim().ToLowerInvariant() is "echt" or "smtp";
    /// <summary>Anzeige des Modus: aus, test oder echt (auch wenn „smtp“ eingetragen ist).</summary>
    public string ModusText => IstTest ? "test" : IstSmtp ? "echt" : "aus";
    public bool PerGraph => string.Equals(Weg?.Trim(), "graph", StringComparison.OrdinalIgnoreCase);
    /// <summary>Anzeige des Versandwegs ohne IDs.</summary>
    public string WegText => PerGraph ? $"Microsoft Graph ({Graph.Kurz})" : $"SMTP {Host}:{Port}";

    /// <summary>Was fehlt, damit versendet werden kann (leer = bereit).</summary>
    public List<string> Fehlt()
    {
        var f = new List<string>();
        if (!IstTest && !IstSmtp) f.Add("Modus ist „aus“ (SoSafe:Mail:Modus auf „test“ oder „echt“ setzen)");
        if (PerGraph)
            f.AddRange(Graph.Fehlt());
        else
        {
            if (string.IsNullOrWhiteSpace(Host)) f.Add("Mailserver (SoSafe:Mail:Host)");
            if (!string.IsNullOrWhiteSpace(Benutzer) && string.IsNullOrEmpty(Passwort)) f.Add("Passwort (Umgebungsvariable SoSafe__Mail__Passwort im App-Pool)");
        }
        if (string.IsNullOrWhiteSpace(Absender)) f.Add("Absender (SoSafe:Mail:Absender)");
        if (IstTest && string.IsNullOrWhiteSpace(TestEmpfaenger)) f.Add("Testempfänger (SoSafe:Mail:TestEmpfaenger)");
        if (!string.IsNullOrWhiteSpace(RegelnAb) && RegelnAbDatum is null) f.Add("Stichtag der Regeln als JJJJ-MM-TT (SoSafe:Mail:RegelnAb)");
        return f;
    }

    public bool Bereit => Fehlt().Count == 0;
}

public static class SoSafeVersand
{
    public const string Gesendet = "gesendet";
    public const string Test = "test";
    public const string Fehler = "fehler";

    /// <summary>Wurde diesem Vorgesetzten fuer diesen Zeitraum schon echt (nicht im Test) versendet?</summary>
    public static bool SchonGesendet(IEnumerable<SsMailProtokoll> protokoll, string zeitraum, string vorgesetzterMail)
        => protokoll.Any(p => p.Status == Gesendet && p.Zeitraum == zeitraum
                              && string.Equals(p.VorgesetzterMail, vorgesetzterMail, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Versendet die Mails des Versandplans (<see cref="SoSafeVersandPlan"/>) und liefert die Protokollzeilen. Echt (Modus smtp) hoechstens
    /// einmal je Empfaenger und Zeitraum, ausser <paramref name="erneut"/>. Im Modus test geht alles an den Testempfaenger.
    /// <paramref name="nurVorgesetzte"/> (Mailadressen) beschraenkt den Versand, null = alle.
    /// </summary>
    public static List<SsMailProtokoll> Versende(SoSafeBericht bericht, IReadOnlyCollection<SsMailProtokoll> bisher, SoSafeMailOptions o,
        string benutzer, DateTime jetzt, Action<MailMessage> send, bool erneut = false, IReadOnlySet<string>? nurVorgesetzte = null,
        Func<string, SoSafeVorgesetzter?>? bereichsleiter = null)
    {
        if (!o.Bereit)
            throw new InvalidOperationException("Versand nicht bereit: " + string.Join("; ", o.Fehlt()));
        var neu = new List<SsMailProtokoll>();
        // Versandplan (Entscheid Ingo 01.12.2026): 1 Klick an die Person, ab 2 Klicks an Teamleiter/Bereichsleiter/Laenderverantwortlichen
        var plan = SoSafeVersandPlan.Erstelle(bericht, o.RegelnAbDatum, bereichsleiter ?? (_ => null), o.PncAdressen);
        foreach (var gm in plan.Mails)
        {
            var vMail = gm.Mail;
            if (nurVorgesetzte is not null && !nurVorgesetzte.Contains(vMail))
                continue;
            if (o.IstSmtp && !erneut && SchonGesendet(bisher, bericht.Schluessel, vMail))
                continue;
            var text = SoSafeMailText.FuerPlan(gm, bericht.Von, bericht.Bis, o.RegelnAbDatum, o.IstTest ? o.TestEmpfaenger : null, o.HrKopie);
            var empfaenger = o.IstTest ? o.TestEmpfaenger.Trim() : vMail;
            var eintrag = new SsMailProtokoll
            {
                Zeitraum = bericht.Schluessel,
                VorgesetzterName = $"{gm.Name} ({gm.RolleText})",
                VorgesetzterMail = vMail,
                Empfaenger = empfaenger,
                Personen = text.Personen,
                Klicks = text.Klicks,
                Zeit = jetzt,
                Benutzer = benutzer
            };
            try
            {
                using var m = new MailMessage
                {
                    From = new MailAddress(o.Absender.Trim(), o.AbsenderName),
                    Subject = text.Betreff,
                    Body = text.Text,
                    IsBodyHtml = false,
                    BodyEncoding = System.Text.Encoding.UTF8,
                    SubjectEncoding = System.Text.Encoding.UTF8
                };
                m.To.Add(new MailAddress(empfaenger));
                // Bereichsleiter bzw. weitere P&C-Adressen in Kopie (Kaderinformation 02.12.), nie im Test
                if (!o.IstTest)
                    foreach (var k in gm.Kopie) m.CC.Add(new MailAddress(k.Mail, k.Name));
                // HR in Kopie ab Stufe 2 (Entscheid Ingo 01.12.), nie im Test
                if (text.HrKopie && !o.IstTest)
                {
                    foreach (var hr in o.HrAdressen) m.CC.Add(new MailAddress(hr));
                    if (o.HrAdressen.Count > 0) eintrag.Empfaenger += " (Cc P&C)";
                }
                send(m);
                eintrag.Status = o.IstTest ? Test : Gesendet;
            }
            catch (Exception ex)
            {
                eintrag.Status = Fehler;
                eintrag.Fehler = ex.Message.Length > 500 ? ex.Message[..500] : ex.Message;
            }
            neu.Add(eintrag);
        }
        return neu;
    }

    /// <summary>Versandweg nach <see cref="SoSafeMailOptions.Weg"/>: Graph mit Zertifikat oder SMTP.</summary>
    public static Action<MailMessage> Transport(SoSafeMailOptions o) => o.PerGraph ? GraphMailClient.Sender(o.Graph) : Smtp(o);

    public static Action<MailMessage> Smtp(SoSafeMailOptions o) => m =>
    {
        using var c = new SmtpClient(o.Host.Trim(), o.Port) { EnableSsl = o.Ssl, DeliveryMethod = SmtpDeliveryMethod.Network, Timeout = 30000 };
        if (!string.IsNullOrWhiteSpace(o.Benutzer))
        {
            c.UseDefaultCredentials = false;
            c.Credentials = new NetworkCredential(o.Benutzer.Trim(), o.Passwort);
        }
        c.Send(m);
    };
}
