using System.Net.Mail;

namespace TrafagSalesExporter.Modules.SoSafe;

/// <summary>
/// Eine Mail in der Outbox (Wunsch Ingo 02.12.2026): erst ablegen, dann ansehen (An, Cc, Bcc, Text) und markierte Mails von Hand
/// versenden. Die Empfaenger sind immer die echten; im Modus test geht der Versand trotzdem nur an den Testempfaenger.
/// </summary>
public sealed class SsOutbox
{
    public long Id { get; set; }
    /// <summary>z. B. "KW:2026-11-23" oder "6M:…".</summary>
    public string Zeitraum { get; set; } = string.Empty;
    public string Rolle { get; set; } = string.Empty;
    public string EmpfaengerName { get; set; } = string.Empty;
    /// <summary>Echter Empfaenger (kleingeschrieben).</summary>
    public string An { get; set; } = string.Empty;
    /// <summary>Echte Kopie-Empfaenger, mit ; getrennt (HR ab 2 Klicks, sobald eingetragen).</summary>
    public string Cc { get; set; } = string.Empty;
    /// <summary>Blindkopie, mit ; getrennt (SoSafe:Mail:BccKopie).</summary>
    public string Bcc { get; set; } = string.Empty;
    public string Betreff { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public int Personen { get; set; }
    public int Klicks { get; set; }
    /// <summary>entwurf, test (im Testmodus an den Testempfaenger versendet), gesendet, fehler, verworfen.</summary>
    public string Status { get; set; } = SoSafeOutbox.Entwurf;
    public DateTime ErstelltAm { get; set; }
    public string ErstelltVon { get; set; } = string.Empty;
    public DateTime? GesendetAm { get; set; }
    public string? GesendetVon { get; set; }
    public string? Fehler { get; set; }
    /// <summary>Von Hand angepasst (Wunsch Ingo 02.12.2026): wer und wann; null = wie vom Versandplan erzeugt.</summary>
    public string? Angepasst { get; set; }
}

public static class SoSafeOutbox
{
    public const string Entwurf = "entwurf";
    public const string Test = "test";
    public const string Gesendet = "gesendet";
    public const string Fehler = "fehler";
    public const string Verworfen = "verworfen";

    /// <summary>Darf (noch) versendet werden: Entwurf, nur getestet oder fehlgeschlagen.</summary>
    public static bool Offen(SsOutbox e) => e.Status is Entwurf or Test or Fehler;

    /// <summary>Tabelle fuer bestehende Datenbanken (EnsureCreated legt neue Tabellen in einer vorhandenen DB nicht an).</summary>
    public const string CreateSql = """
        CREATE TABLE IF NOT EXISTS "Outbox" (
            "Id" INTEGER NOT NULL CONSTRAINT "PK_Outbox" PRIMARY KEY AUTOINCREMENT,
            "Zeitraum" TEXT NOT NULL, "Rolle" TEXT NOT NULL, "EmpfaengerName" TEXT NOT NULL, "An" TEXT NOT NULL,
            "Cc" TEXT NOT NULL, "Bcc" TEXT NOT NULL, "Betreff" TEXT NOT NULL, "Text" TEXT NOT NULL,
            "Personen" INTEGER NOT NULL, "Klicks" INTEGER NOT NULL, "Status" TEXT NOT NULL,
            "ErstelltAm" TEXT NOT NULL, "ErstelltVon" TEXT NOT NULL, "GesendetAm" TEXT NULL, "GesendetVon" TEXT NULL, "Fehler" TEXT NULL,
            "Angepasst" TEXT NULL);
        CREATE INDEX IF NOT EXISTS "IX_Outbox_Zeitraum_An" ON "Outbox" ("Zeitraum", "An");
        """;

    /// <summary>
    /// Legt die Mails des Versandplans als Entwuerfe an. Uebersprungen wird, was fuer Zeitraum und Empfaenger schon echt gesendet ist
    /// (ausser <paramref name="erneut"/>); ein noch offener Eintrag fuer Zeitraum und Empfaenger wird mit dem neuen Text ersetzt; offene
    /// Eintraege des Zeitraums, deren Empfaenger nicht mehr im Plan steht, werden verworfen. <paramref name="schonAngeschrieben"/>: Adressen,
    /// die schon einmal echt eine SoSafe-Mail bekommen haben; nur die anderen sehen fruehere Klicks (Kaderinformation 02.12.2026).
    /// Liefert (neu, ersetzt, verworfen).
    /// </summary>
    public static (List<SsOutbox> Neu, List<SsOutbox> Ersetzt, List<SsOutbox> Verworfen) Ablegen(SoSafeBericht bericht, SoSafeMailOptions o, string benutzer,
        DateTime jetzt, IReadOnlyCollection<SsMailProtokoll> protokoll, IReadOnlyCollection<SsOutbox> bestehend, bool erneut,
        Func<string, SoSafeVorgesetzter?> bereichsleiter, IReadOnlySet<string>? schonAngeschrieben = null)
    {
        // Musterfaelle: P&C-Log an eine erfundene Adresse, nie an die echte (Wunsch Ingo 02.12.)
        var plan = SoSafeVersandPlan.Erstelle(bericht, o.RegelnAbDatum, bereichsleiter,
            SoSafeMuster.IstMuster(bericht.Schluessel) ? [SoSafeMuster.PncAdresse] : o.PncAdressen);
        var neu = new List<SsOutbox>();
        var ersetzt = new List<SsOutbox>();
        var verworfen = new List<SsOutbox>();
        var imPlan = plan.Mails.Select(m => m.Mail).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var alt in bestehend.Where(e => Offen(e) && e.Zeitraum == bericht.Schluessel && !imPlan.Contains(e.An)))
        {
            alt.Status = Verworfen;
            alt.Fehler = "nicht mehr im Versandplan (" + jetzt.ToString("dd.MM.yyyy HH:mm", System.Globalization.CultureInfo.InvariantCulture) + ")";
            verworfen.Add(alt);
        }
        foreach (var gm in plan.Mails)
        {
            if (!erneut && SoSafeVersand.SchonGesendet(protokoll, bericht.Schluessel, gm.Mail))
                continue;
            var erstes = schonAngeschrieben is null || !schonAngeschrieben.Contains(gm.Mail);
            var text = SoSafeMailText.FuerPlan(gm, bericht.Von, bericht.Bis, o.RegelnAbDatum, null, o.HrKopie, erstes);
            var offen = bestehend.FirstOrDefault(e => Offen(e) && e.Zeitraum == bericht.Schluessel
                                                      && string.Equals(e.An, gm.Mail, StringComparison.OrdinalIgnoreCase));
            var e = offen ?? new SsOutbox();
            e.Zeitraum = bericht.Schluessel;
            e.Rolle = gm.RolleText;
            e.EmpfaengerName = gm.Name;
            e.An = gm.Mail.ToLowerInvariant();
            e.Cc = string.Join("; ", gm.Kopie.Select(k => k.Mail).Concat(text.HrKopie ? o.HrAdressen : [])
                .Where(a => !string.Equals(a, gm.Mail, StringComparison.OrdinalIgnoreCase)).Distinct(StringComparer.OrdinalIgnoreCase));
            e.Bcc = string.Join("; ", o.BccAdressen);
            e.Betreff = text.Betreff;
            e.Text = text.Text;
            e.Personen = text.Personen;
            e.Klicks = text.Klicks;
            e.Status = Entwurf;
            e.Fehler = null;
            e.Angepasst = null;
            e.ErstelltAm = jetzt;
            e.ErstelltVon = benutzer;
            (offen is null ? neu : ersetzt).Add(e);
        }
        return (neu, ersetzt, verworfen);
    }

    /// <summary>Echte Empfaenger, die schon einmal eine SoSafe-Mail bekommen haben (nur Status gesendet, Tests zaehlen nicht).</summary>
    public static HashSet<string> SchonAngeschrieben(IEnumerable<SsMailProtokoll> protokoll)
        => protokoll.Where(p => p.Status == SoSafeVersand.Gesendet).Select(p => p.VorgesetzterMail).ToHashSet(StringComparer.OrdinalIgnoreCase);

    /// <summary>Spalte Angepasst fuer Datenbanken, deren Outbox vor dem 02.12.2026 11:30 angelegt wurde (Fehler „duplicate column“ ignorieren).</summary>
    public const string AngepasstSql = "ALTER TABLE \"Outbox\" ADD COLUMN \"Angepasst\" TEXT NULL";

    /// <summary>
    /// Offenen Eintrag von Hand anpassen (Wunsch Ingo 02.12.2026: Empfaenger, Cc, Bcc, Betreff, Text ueberschreiben, fuer Tests und wenn
    /// etwas falsch laeuft). Adressen nur der Absender-Domaene (bei Musterfaellen auch @muster.invalid); der Absender bleibt fest.
    /// Erneutes „In Outbox legen“ setzt den Eintrag wieder auf den Versandplan zurueck.
    /// </summary>
    public static void Anpassen(SsOutbox e, SoSafeMailOptions o, string name, string an, string? cc, string? bcc, string betreff, string text,
        string benutzer, DateTime jetzt)
    {
        if (!Offen(e))
            throw new InvalidOperationException("Nur offene Eintraege (Entwurf, im Test gesendet, Fehler) lassen sich anpassen");
        var domaenen = new List<string> { o.AbsenderDomaene };
        if (SoSafeMuster.IstMuster(e.Zeitraum))
            domaenen.Add(SoSafeMuster.Domaene);
        string Pruefe(string adresse)
        {
            var a = adresse.Trim().ToLowerInvariant();
            try { _ = new MailAddress(a); }
            catch (FormatException) { throw new InvalidOperationException($"Keine gueltige Adresse: {adresse}"); }
            if (!domaenen.Where(d => d.Length > 0).Any(d => a.EndsWith("@" + d, StringComparison.Ordinal)))
                throw new InvalidOperationException($"Nur Adressen @{string.Join(" oder @", domaenen.Where(d => d.Length > 0))}: {adresse}");
            return a;
        }
        if (string.IsNullOrWhiteSpace(an) || Adressen(an).Count != 1 || an.Contains(';') || an.Contains(','))
            throw new InvalidOperationException("An: genau eine Adresse");
        if (string.IsNullOrWhiteSpace(betreff) || string.IsNullOrWhiteSpace(text))
            throw new InvalidOperationException("Betreff und Text duerfen nicht leer sein");
        var neuAn = Pruefe(an);
        // jedes Element pruefen, auch ohne @ (sonst wuerde ein Tippfehler still verworfen)
        static IEnumerable<string> Teile(string? liste) => (liste ?? string.Empty).Split([";", ","], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var neuCc = Teile(cc).Select(Pruefe).Where(a => a != neuAn).Distinct().ToList();
        var neuBcc = Teile(bcc).Select(Pruefe).Distinct().ToList();
        e.EmpfaengerName = string.IsNullOrWhiteSpace(name) ? neuAn : name.Trim();
        e.An = neuAn;
        e.Cc = string.Join("; ", neuCc);
        e.Bcc = string.Join("; ", neuBcc);
        e.Betreff = betreff.Trim();
        e.Text = text.Replace("\r\n", "\n");
        e.Angepasst = $"{benutzer} {jetzt:dd.MM.yyyy HH:mm}";
    }

    public static List<string> Adressen(string? liste)
        => (liste ?? string.Empty).Split([";", ","], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(a => a.Contains('@')).ToList();

    /// <summary>
    /// Mail fuer einen Outbox-Eintrag. Im Modus test (oder mit <paramref name="testAn"/>, Testversand aus der Outbox) nur an die Testadresse,
    /// mit Hinweis auf die echten Empfaenger.
    /// </summary>
    public static MailMessage Nachricht(SsOutbox e, SoSafeMailOptions o, string? testAn = null)
    {
        var m = new MailMessage
        {
            From = new MailAddress(o.Absender.Trim(), o.AbsenderName),
            IsBodyHtml = false,
            BodyEncoding = System.Text.Encoding.UTF8,
            SubjectEncoding = System.Text.Encoding.UTF8
        };
        if (testAn is not null || o.IstTest)
        {
            m.To.Add(new MailAddress((testAn ?? o.TestEmpfaenger).Trim()));
            m.Subject = "[TEST] " + e.Betreff;
            var kopf = $"[TEST] Diese Mail ginge an: {e.EmpfaengerName} <{e.An}> ({e.Rolle})"
                       + (e.Cc.Length > 0 ? $"\n[TEST] Cc: {e.Cc}" : "")
                       + (e.Bcc.Length > 0 ? $"\n[TEST] Bcc: {e.Bcc}" : "");
            m.Body = kopf + "\n\n" + e.Text;
        }
        else
        {
            m.To.Add(new MailAddress(e.An, e.EmpfaengerName));
            foreach (var a in Adressen(e.Cc)) m.CC.Add(new MailAddress(a));
            foreach (var a in Adressen(e.Bcc)) m.Bcc.Add(new MailAddress(a));
            m.Subject = e.Betreff;
            m.Body = e.Text;
        }
        return m;
    }

    /// <summary>
    /// Testversand aus der Outbox (fuer Alex/ICT, unabhaengig vom Modus): die markierten Eintraege gehen mit „[TEST]“ und den echten
    /// Empfaengern im Kopf nur an <paramref name="an"/> (nur Adressen der Absender-Domaene). Status bleibt, Protokoll mit Status test
    /// (zaehlt nicht als gesendet).
    /// </summary>
    public static List<SsMailProtokoll> TestSenden(IEnumerable<SsOutbox> markiert, SoSafeMailOptions o, string an, string benutzer, DateTime jetzt,
        Action<MailMessage> send)
    {
        var fehlt = o.FehltFuerTestversand();
        if (fehlt.Count > 0)
            throw new InvalidOperationException("Testversand nicht bereit: " + string.Join("; ", fehlt));
        an = (an ?? string.Empty).Trim().ToLowerInvariant();
        if (!System.Text.RegularExpressions.Regex.IsMatch(an, @"^[^@\s;,]+@[^@\s;,]+$") || o.AbsenderDomaene.Length == 0 || !an.EndsWith("@" + o.AbsenderDomaene, StringComparison.Ordinal))
            throw new InvalidOperationException($"Testadresse muss eine einzelne Adresse @{o.AbsenderDomaene} sein");
        var zeilen = new List<SsMailProtokoll>();
        foreach (var e in markiert)
        {
            var z = new SsMailProtokoll
            {
                Zeitraum = e.Zeitraum, VorgesetzterName = $"{e.EmpfaengerName} ({e.Rolle}), Test", VorgesetzterMail = e.An, Empfaenger = an,
                Personen = e.Personen, Klicks = e.Klicks, Zeit = jetzt, Benutzer = benutzer
            };
            try
            {
                using var m = Nachricht(e, o, an);
                send(m);
                z.Status = SoSafeVersand.Test;
            }
            catch (Exception ex)
            {
                z.Status = SoSafeVersand.Fehler;
                z.Fehler = ex.Message.Length > 500 ? ex.Message[..500] : ex.Message;
            }
            zeilen.Add(z);
        }
        return zeilen;
    }

    /// <summary>
    /// Versendet die markierten offenen Eintraege. Echt hoechstens einmal je Empfaenger und Zeitraum (sonst Fehler „schon gesendet“).
    /// Liefert die Protokollzeilen fuer echte und Testsendungen.
    /// </summary>
    public static List<SsMailProtokoll> Senden(IEnumerable<SsOutbox> markiert, SoSafeMailOptions o, string benutzer, DateTime jetzt,
        IReadOnlyCollection<SsMailProtokoll> protokoll, Action<MailMessage> send)
    {
        if (!o.Bereit)
            throw new InvalidOperationException("Versand nicht bereit: " + string.Join("; ", o.Fehlt()));
        var zeilen = new List<SsMailProtokoll>();
        foreach (var e in markiert.Where(Offen))
        {
            var z = new SsMailProtokoll
            {
                Zeitraum = e.Zeitraum,
                VorgesetzterName = $"{e.EmpfaengerName} ({e.Rolle})",
                VorgesetzterMail = e.An,
                Empfaenger = o.IstTest ? o.TestEmpfaenger.Trim() : e.An + (e.Cc.Length > 0 ? " (Cc " + e.Cc + ")" : ""),
                Personen = e.Personen,
                Klicks = e.Klicks,
                Zeit = jetzt,
                Benutzer = benutzer
            };
            try
            {
                if (SoSafeMuster.IstMuster(e.Zeitraum) && !o.IstTest)
                    throw new InvalidOperationException("Musterfall (erfunden): nur mit „Markierte als Test senden“");
                if (!o.IstTest && SoSafeVersand.SchonGesendet(protokoll.Concat(zeilen).ToList(), e.Zeitraum, e.An))
                    throw new InvalidOperationException("für diesen Zeitraum schon echt gesendet");
                using var m = Nachricht(e, o);
                send(m);
                e.Status = o.IstTest ? Test : Gesendet;
                e.GesendetAm = jetzt;
                e.GesendetVon = benutzer;
                e.Fehler = null;
                z.Status = o.IstTest ? SoSafeVersand.Test : SoSafeVersand.Gesendet;
            }
            catch (Exception ex)
            {
                e.Status = Fehler;
                e.Fehler = ex.Message.Length > 500 ? ex.Message[..500] : ex.Message;
                z.Status = SoSafeVersand.Fehler;
                z.Fehler = e.Fehler;
            }
            zeilen.Add(z);
        }
        return zeilen;
    }
}
