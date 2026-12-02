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
            "ErstelltAm" TEXT NOT NULL, "ErstelltVon" TEXT NOT NULL, "GesendetAm" TEXT NULL, "GesendetVon" TEXT NULL, "Fehler" TEXT NULL);
        CREATE INDEX IF NOT EXISTS "IX_Outbox_Zeitraum_An" ON "Outbox" ("Zeitraum", "An");
        """;

    /// <summary>
    /// Legt die Mails des Versandplans als Entwuerfe an. Uebersprungen wird, was fuer Zeitraum und Empfaenger schon echt gesendet ist
    /// (ausser <paramref name="erneut"/>); ein noch offener Eintrag fuer Zeitraum und Empfaenger wird mit dem neuen Text ersetzt.
    /// Liefert (neu, ersetzt).
    /// </summary>
    public static (List<SsOutbox> Neu, List<SsOutbox> Ersetzt) Ablegen(SoSafeBericht bericht, SoSafeMailOptions o, string benutzer, DateTime jetzt,
        IReadOnlyCollection<SsMailProtokoll> protokoll, IReadOnlyCollection<SsOutbox> bestehend, bool erneut,
        Func<string, SoSafeVorgesetzter?> bereichsleiter)
    {
        var plan = SoSafeVersandPlan.Erstelle(bericht, o.RegelnAbDatum, bereichsleiter);
        var neu = new List<SsOutbox>();
        var ersetzt = new List<SsOutbox>();
        foreach (var gm in plan.Mails)
        {
            if (!erneut && SoSafeVersand.SchonGesendet(protokoll, bericht.Schluessel, gm.Mail))
                continue;
            var text = SoSafeMailText.FuerPlan(gm, bericht.Von, bericht.Bis, o.RegelnAbDatum, null, o.HrKopie);
            var offen = bestehend.FirstOrDefault(e => Offen(e) && e.Zeitraum == bericht.Schluessel
                                                      && string.Equals(e.An, gm.Mail, StringComparison.OrdinalIgnoreCase));
            var e = offen ?? new SsOutbox();
            e.Zeitraum = bericht.Schluessel;
            e.Rolle = gm.RolleText;
            e.EmpfaengerName = gm.Name;
            e.An = gm.Mail.ToLowerInvariant();
            e.Cc = text.HrKopie ? string.Join("; ", o.HrAdressen) : string.Empty;
            e.Bcc = string.Join("; ", o.BccAdressen);
            e.Betreff = text.Betreff;
            e.Text = text.Text;
            e.Personen = text.Personen;
            e.Klicks = text.Klicks;
            e.Status = Entwurf;
            e.Fehler = null;
            e.ErstelltAm = jetzt;
            e.ErstelltVon = benutzer;
            (offen is null ? neu : ersetzt).Add(e);
        }
        return (neu, ersetzt);
    }

    public static List<string> Adressen(string? liste)
        => (liste ?? string.Empty).Split([";", ","], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(a => a.Contains('@')).ToList();

    /// <summary>Mail fuer einen Outbox-Eintrag. Im Modus test nur an den Testempfaenger, mit Hinweis auf die echten Empfaenger.</summary>
    public static MailMessage Nachricht(SsOutbox e, SoSafeMailOptions o)
    {
        var m = new MailMessage
        {
            From = new MailAddress(o.Absender.Trim(), o.AbsenderName),
            IsBodyHtml = false,
            BodyEncoding = System.Text.Encoding.UTF8,
            SubjectEncoding = System.Text.Encoding.UTF8
        };
        if (o.IstTest)
        {
            m.To.Add(new MailAddress(o.TestEmpfaenger.Trim()));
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
                if (!o.IstTest && SoSafeVersand.SchonGesendet(protokoll.Concat(zeilen).ToList(), e.Zeitraum, e.An))
                    throw new InvalidOperationException("fuer diesen Zeitraum schon echt gesendet");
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
