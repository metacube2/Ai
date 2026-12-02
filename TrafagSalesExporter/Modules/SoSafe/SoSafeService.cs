using System.Net.Mail;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace TrafagSalesExporter.Modules.SoSafe;

/// <summary>Alle Daten fuer die Seite in einem Zug (13'500 Zustellungen passen bequem in den Speicher).</summary>
public sealed record SoSafeDaten(List<SsZustellung> Zustellungen, Dictionary<string, SsPerson> Personen, Dictionary<string, SsGruppenregel> Regeln,
    List<SsImport> Importe, List<SsMailProtokoll> Protokoll, List<SsOutbox>? Outbox = null);

public sealed class SoSafeService(
    IDbContextFactory<SoSafeDbContext> dbFactory,
    ISoSafeAd ad,
    IOptionsMonitor<SoSafeOptions> options,
    TimeProvider zeit,
    ILogger<SoSafeService> logger)
{
    private static readonly SemaphoreSlim Sperre = new(1, 1);

    public SoSafeOptions Optionen => options.CurrentValue;
    public DateTime Jetzt => zeit.GetLocalNow().DateTime;
    public DateOnly Heute => DateOnly.FromDateTime(Jetzt);

    public async Task<SoSafeDaten> LadeAsync(CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var zustellungen = await db.Zustellungen.AsNoTracking().ToListAsync(ct);
        var personen = await db.Personen.AsNoTracking().ToDictionaryAsync(p => p.Mail, StringComparer.OrdinalIgnoreCase, ct);
        var regeln = SoSafeAuswertung.RegelnNachGruppe(await db.Gruppenregeln.AsNoTracking().ToListAsync(ct));
        var importe = await db.Importe.AsNoTracking().OrderByDescending(i => i.Id).Take(50).ToListAsync(ct);
        var protokoll = await db.MailProtokoll.AsNoTracking().OrderByDescending(p => p.Id).ToListAsync(ct);
        var outbox = await db.Outbox.AsNoTracking().Where(o => o.Status != SoSafeOutbox.Verworfen).OrderByDescending(o => o.Id).ToListAsync(ct);
        return new SoSafeDaten(zustellungen, personen, regeln, importe, protokoll, outbox);
    }

    /// <summary>Liest den SoSafe-Export ein. Dieselbe Zustellung (Kampagne, Template, Mail, Versandzeit) wird aktualisiert, nicht verdoppelt.</summary>
    public async Task<SsImport> ImportiereAsync(Stream stream, string datei, string benutzer, CancellationToken ct = default)
    {
        var gelesen = SoSafeCsv.Lies(stream);
        await Sperre.WaitAsync(ct);
        try
        {
            await using var db = await dbFactory.CreateDbContextAsync(ct);
            var jetzt = Jetzt;
            var eintrag = new SsImport { Zeit = jetzt, Benutzer = benutzer, Datei = datei, Zeilen = gelesen.Zeilen.Count,
                Fehler = gelesen.Zeilen.Count == 0 ? Math.Max(1, gelesen.Uebersprungen) : gelesen.Uebersprungen };
            if (gelesen.Zeilen.Count == 0)
            {
                eintrag.Hinweis = gelesen.Fehler.FirstOrDefault() ?? "keine Zeilen";
                db.Importe.Add(eintrag);
                await db.SaveChangesAsync(ct);
                return eintrag;
            }

            var vorhanden = (await db.Zustellungen.ToListAsync(ct))
                .GroupBy(Schluessel, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
            foreach (var z in gelesen.Zeilen)
            {
                var key = Schluessel(z.KampagnenId, z.TemplateId, z.Mail, z.Gesendet);
                if (!vorhanden.TryGetValue(key, out var ziel))
                {
                    ziel = new SsZustellung { ImportiertAm = jetzt };
                    db.Zustellungen.Add(ziel);
                    vorhanden[key] = ziel;
                    eintrag.Neu++;
                }
                else
                {
                    eintrag.Aktualisiert++;
                }
                Uebernimm(ziel, z, jetzt);
            }
            eintrag.Hinweis = gelesen.Fehler.Count > 0 ? string.Join(" | ", gelesen.Fehler.Take(5)) : null;
            db.Importe.Add(eintrag);
            await db.SaveChangesAsync(ct);
            logger.LogInformation("SoSafe: Import {Datei} von {Benutzer}: {Neu} neu, {Akt} aktualisiert, {Fehler} Fehler",
                datei, benutzer, eintrag.Neu, eintrag.Aktualisiert, eintrag.Fehler);
            return eintrag;
        }
        finally
        {
            Sperre.Release();
        }
    }

    public static string Schluessel(SsZustellung z) => Schluessel(z.KampagnenId, z.TemplateId, z.Mail, z.Gesendet);

    public static string Schluessel(string kampagne, string template, string mail, DateTime gesendet)
        => $"{kampagne}|{template}|{mail.ToLowerInvariant()}|{gesendet:yyyy-MM-ddTHH:mm:ss}";

    private static void Uebernimm(SsZustellung ziel, SoSafeCsvZeile z, DateTime jetzt)
    {
        ziel.KampagnenId = z.KampagnenId;
        ziel.KampagnenName = z.KampagnenName;
        ziel.TemplateId = z.TemplateId;
        ziel.TemplateName = z.TemplateName;
        ziel.Betreff = z.Betreff;
        ziel.Mail = z.Mail.ToLowerInvariant();
        ziel.Vorname = z.Vorname;
        ziel.Nachname = z.Nachname;
        ziel.Sprache = z.Sprache;
        ziel.Nutzergruppe = z.Nutzergruppe;
        ziel.MailStatus = z.MailStatus;
        ziel.Gesendet = z.Gesendet;
        ziel.Geoeffnet = z.Geoeffnet;
        ziel.Geklickt = z.Geklickt;
        ziel.Interagiert = z.Interagiert;
        ziel.Gelernt = z.Gelernt;
        ziel.Geantwortet = z.Geantwortet;
        ziel.Gemeldet = z.Gemeldet;
        ziel.Mobile = z.Mobile;
        ziel.Landingpage = z.Landingpage;
        ziel.AktualisiertAm = jetzt;
    }

    /// <summary>Fraglichen Klick bestaetigen (zaehlt dann als Fehlklick) oder die Bestaetigung zuruecknehmen.</summary>
    public async Task BestaetigeAsync(long id, bool bestaetigt, string benutzer, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var z = await db.Zustellungen.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new InvalidOperationException("Zustellung nicht gefunden.");
        z.BestaetigtAm = bestaetigt ? Jetzt : null;
        z.BestaetigtVon = bestaetigt ? benutzer : null;
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Vorgesetzten je Person von Hand setzen (leere Mail = entfernen). Hat Vorrang vor Gruppenregel und AD.</summary>
    public async Task SetzeOverrideAsync(string mail, string? name, string? vorgesetzterMail, string benutzer, CancellationToken ct = default)
    {
        mail = mail.Trim().ToLowerInvariant();
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var p = await db.Personen.FirstOrDefaultAsync(x => x.Mail == mail, ct);
        if (p is null)
        {
            p = new SsPerson { Mail = mail };
            db.Personen.Add(p);
        }
        var leer = string.IsNullOrWhiteSpace(vorgesetzterMail);
        if (!leer && !Mailadresse(vorgesetzterMail!))
            throw new InvalidOperationException("Keine gültige Mailadresse.");
        p.OverrideMail = leer ? null : vorgesetzterMail!.Trim().ToLowerInvariant();
        p.OverrideName = leer ? null : (string.IsNullOrWhiteSpace(name) ? null : name.Trim());
        p.OverrideVon = leer ? null : benutzer;
        p.OverrideAm = leer ? null : Jetzt;
        await db.SaveChangesAsync(ct);
    }

    public async Task SpeichereRegelAsync(string nutzergruppe, string name, string vorgesetzterMail, string benutzer, CancellationToken ct = default)
    {
        nutzergruppe = (nutzergruppe ?? string.Empty).Trim();
        if (nutzergruppe.Length == 0)
            throw new InvalidOperationException("Nutzergruppe fehlt.");
        if (!Mailadresse(vorgesetzterMail))
            throw new InvalidOperationException("Keine gültige Mailadresse.");
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var r = await db.Gruppenregeln.FirstOrDefaultAsync(x => x.Nutzergruppe == nutzergruppe, ct);
        if (r is null)
        {
            r = new SsGruppenregel { Nutzergruppe = nutzergruppe };
            db.Gruppenregeln.Add(r);
        }
        r.VorgesetzterName = (name ?? string.Empty).Trim();
        r.VorgesetzterMail = vorgesetzterMail.Trim().ToLowerInvariant();
        r.GeaendertVon = benutzer;
        r.GeaendertAm = Jetzt;
        await db.SaveChangesAsync(ct);
    }

    public async Task LoescheRegelAsync(string nutzergruppe, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var r = await db.Gruppenregeln.FirstOrDefaultAsync(x => x.Nutzergruppe == nutzergruppe, ct);
        if (r is not null)
        {
            db.Gruppenregeln.Remove(r);
            await db.SaveChangesAsync(ct);
        }
    }

    /// <summary>
    /// AD fuer alle Personen mit mindestens einem Klick neu lesen (nur <paramref name="nurFehlende"/>: die noch nie gelesenen).
    /// Liefert (gelesen, gefunden, mit Vorgesetztem, Fehler).
    /// </summary>
    public async Task<(int Gelesen, int Gefunden, int MitManager, int Fehler)> AktualisiereAdAsync(bool nurFehlende, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var mails = await db.Zustellungen.Where(z => z.Geklickt != null).Select(z => z.Mail).Distinct().ToListAsync(ct);
        var personen = await db.Personen.ToDictionaryAsync(p => p.Mail, StringComparer.OrdinalIgnoreCase, ct);
        int gelesen = 0, gefunden = 0, mitManager = 0, fehler = 0;
        var timeout = TimeSpan.FromSeconds(Math.Max(1, options.CurrentValue.AdTimeoutSekunden) + 2);
        foreach (var mail in mails)
        {
            ct.ThrowIfCancellationRequested();
            if (!personen.TryGetValue(mail, out var p))
            {
                p = new SsPerson { Mail = mail };
                db.Personen.Add(p);
                personen[mail] = p;
            }
            else if (nurFehlende && p.AdGeladenAm is not null)
            {
                continue;
            }
            gelesen++;
            try
            {
                var t = await Task.Run(() => ad.Suche(mail), ct).WaitAsync(timeout, ct);
                p.AdGefunden = t is not null;
                p.AdKonto = t?.Konto;
                p.AdDeaktiviert = t?.Deaktiviert ?? false;
                p.ManagerName = t?.ManagerName;
                p.ManagerMail = t?.ManagerMail;
                p.AdFehler = null;
                if (t is not null) gefunden++;
                if (!string.IsNullOrWhiteSpace(t?.ManagerMail)) mitManager++;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                fehler++;
                p.AdFehler = ex.Message.Length > 300 ? ex.Message[..300] : ex.Message;
            }
            p.AdGeladenAm = Jetzt;
        }
        await db.SaveChangesAsync(ct);
        logger.LogInformation("SoSafe: AD gelesen {Gelesen}, gefunden {Gefunden}, mit Vorgesetztem {Mgr}, Fehler {Fehler}", gelesen, gefunden, mitManager, fehler);
        return (gelesen, gefunden, mitManager, fehler);
    }

    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, (SoSafeVorgesetzter? Chef, DateTime Am)> _bereichsleiter =
        new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Bereichsleiter = Vorgesetzter des Teamleiters im AD (Entscheid Ingo 01.12.2026), eine Stunde zwischengespeichert. Null, wenn der
    /// Teamleiter keinen manager hat oder das AD nicht antwortet.
    /// </summary>
    public SoSafeVorgesetzter? Bereichsleiter(string teamleiterMail)
    {
        if (string.IsNullOrWhiteSpace(teamleiterMail))
            return null;
        var jetzt = DateTime.Now;
        if (_bereichsleiter.TryGetValue(teamleiterMail.Trim(), out var c) && jetzt - c.Am < TimeSpan.FromHours(1))
            return c.Chef;
        SoSafeVorgesetzter? chef = null;
        try
        {
            var t = ad.Suche(teamleiterMail.Trim());
            if (t is { ManagerMail: { } mm } && !string.IsNullOrWhiteSpace(mm))
                chef = new SoSafeVorgesetzter(string.IsNullOrWhiteSpace(t.ManagerName) ? mm : t.ManagerName!, mm.ToLowerInvariant(), SoSafeQuelle.AD);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "SoSafe: Bereichsleiter fuer {Mail} nicht aus dem AD gelesen", teamleiterMail);
        }
        _bereichsleiter[teamleiterMail.Trim()] = (chef, jetzt);
        return chef;
    }

    /// <summary>Legt die Mails eines Berichts in die Outbox (Wunsch Ingo 02.12.2026); versendet wird erst dort.</summary>
    public async Task<(int Neu, int Ersetzt, int Verworfen)> InOutboxAsync(SoSafeBericht bericht, string benutzer, bool erneut, CancellationToken ct = default)
    {
        var o = options.CurrentValue.Mail;
        await Sperre.WaitAsync(ct);
        try
        {
            await using var db = await dbFactory.CreateDbContextAsync(ct);
            var protokoll = await db.MailProtokoll.Where(p => p.Zeitraum == bericht.Schluessel).ToListAsync(ct);
            var bestehend = await db.Outbox.Where(e => e.Zeitraum == bericht.Schluessel).ToListAsync(ct);
            var angeschrieben = SoSafeOutbox.SchonAngeschrieben(await db.MailProtokoll.Where(p => p.Status == SoSafeVersand.Gesendet).ToListAsync(ct));
            var (neu, ersetzt, verworfen) = await Task.Run(() => SoSafeOutbox.Ablegen(bericht, o, benutzer, Jetzt, protokoll, bestehend, erneut, Bereichsleiter, angeschrieben), ct);
            db.Outbox.AddRange(neu);
            await db.SaveChangesAsync(ct);
            logger.LogInformation("SoSafe: {Neu} Mails in die Outbox gelegt, {Ersetzt} ersetzt, {Verworfen} verworfen ({Zeitraum}, {Benutzer})", neu.Count, ersetzt.Count, verworfen.Count, bericht.Schluessel, benutzer);
            return (neu.Count, ersetzt.Count, verworfen.Count);
        }
        finally
        {
            Sperre.Release();
        }
    }

    /// <summary>Versendet die markierten Outbox-Eintraege (nur per Knopf) und schreibt das Protokoll.</summary>
    public async Task<(int Ok, int Fehler)> OutboxSendenAsync(IReadOnlyCollection<long> ids, string benutzer, Action<MailMessage>? send = null,
        CancellationToken ct = default)
    {
        var o = options.CurrentValue.Mail;
        await Sperre.WaitAsync(ct);
        try
        {
            await using var db = await dbFactory.CreateDbContextAsync(ct);
            var markiert = await db.Outbox.Where(e => ids.Contains(e.Id)).OrderBy(e => e.Id).ToListAsync(ct);
            var zeitraeume = markiert.Select(e => e.Zeitraum).Distinct().ToList();
            var protokoll = await db.MailProtokoll.Where(p => zeitraeume.Contains(p.Zeitraum)).ToListAsync(ct);
            var zeilen = await Task.Run(() => SoSafeOutbox.Senden(markiert, o, benutzer, Jetzt, protokoll, send ?? SoSafeVersand.Transport(o)), ct);
            db.MailProtokoll.AddRange(zeilen);
            await db.SaveChangesAsync(ct);
            var ok = zeilen.Count(z => z.Status != SoSafeVersand.Fehler);
            logger.LogInformation("SoSafe: Outbox {Ok} versendet ({Modus}), {Fehler} Fehler, durch {Benutzer}", ok, o.IstTest ? "Test" : "echt", zeilen.Count - ok, benutzer);
            return (ok, zeilen.Count - ok);
        }
        finally
        {
            Sperre.Release();
        }
    }

    /// <summary>Markierte offene Outbox-Eintraege verwerfen (nicht senden).</summary>
    /// <summary>Musterfaelle (erfundene Personen, alle Stufen und Rollen) in die Outbox legen; ersetzt offene Musterfaelle (Wunsch Ingo 02.12.).</summary>
    public async Task<(int Neu, int Ersetzt, int Verworfen)> MusterInOutboxAsync(string benutzer, CancellationToken ct = default)
    {
        var o = options.CurrentValue.Mail;
        var bericht = SoSafeMuster.Bericht(o.RegelnAbDatum ?? DateOnly.FromDateTime(Jetzt));
        await Sperre.WaitAsync(ct);
        try
        {
            await using var db = await dbFactory.CreateDbContextAsync(ct);
            var bestehend = await db.Outbox.Where(e => e.Zeitraum == SoSafeMuster.Schluessel).ToListAsync(ct);
            var (neu, ersetzt, verworfen) = SoSafeOutbox.Ablegen(bericht, o, benutzer, Jetzt, [], bestehend, true, SoSafeMuster.Bereichsleiter);
            db.Outbox.AddRange(neu);
            await db.SaveChangesAsync(ct);
            logger.LogInformation("SoSafe: {Neu} Musterfaelle in die Outbox gelegt, {Ersetzt} ersetzt ({Benutzer})", neu.Count, ersetzt.Count, benutzer);
            return (neu.Count, ersetzt.Count, verworfen.Count);
        }
        finally
        {
            Sperre.Release();
        }
    }

    /// <summary>Einen offenen Outbox-Eintrag von Hand anpassen (Empfaenger, Cc, Bcc, Betreff, Text).</summary>
    public async Task OutboxAnpassenAsync(long id, string name, string an, string? cc, string? bcc, string betreff, string text, string benutzer,
        CancellationToken ct = default)
    {
        var o = options.CurrentValue.Mail;
        await Sperre.WaitAsync(ct);
        try
        {
            await using var db = await dbFactory.CreateDbContextAsync(ct);
            var e = await db.Outbox.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new InvalidOperationException("Eintrag nicht gefunden");
            SoSafeOutbox.Anpassen(e, o, name, an, cc, bcc, betreff, text, benutzer, Jetzt);
            await db.SaveChangesAsync(ct);
            logger.LogInformation("SoSafe: Outbox-Eintrag {Id} angepasst ({Benutzer})", id, benutzer);
        }
        finally
        {
            Sperre.Release();
        }
    }

    /// <summary>Testversand der markierten Outbox-Eintraege an eine Adresse der eigenen Domaene, unabhaengig vom Modus.</summary>
    public async Task<(int Ok, int Fehler)> OutboxTestAsync(IReadOnlyCollection<long> ids, string an, string benutzer, Action<MailMessage>? send = null,
        CancellationToken ct = default)
    {
        var o = options.CurrentValue.Mail;
        await Sperre.WaitAsync(ct);
        try
        {
            await using var db = await dbFactory.CreateDbContextAsync(ct);
            var markiert = await db.Outbox.Where(e => ids.Contains(e.Id)).OrderBy(e => e.Id).ToListAsync(ct);
            var zeilen = await Task.Run(() => SoSafeOutbox.TestSenden(markiert, o, an, benutzer, Jetzt, send ?? SoSafeVersand.Transport(o)), ct);
            db.MailProtokoll.AddRange(zeilen);
            await db.SaveChangesAsync(ct);
            var ok = zeilen.Count(z => z.Status == SoSafeVersand.Test);
            logger.LogInformation("SoSafe: Outbox-Testversand {Ok} an {An}, {Fehler} Fehler, durch {Benutzer}", ok, an, zeilen.Count - ok, benutzer);
            return (ok, zeilen.Count - ok);
        }
        finally
        {
            Sperre.Release();
        }
    }

    public async Task<int> OutboxVerwerfenAsync(IReadOnlyCollection<long> ids, CancellationToken ct = default)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var markiert = await db.Outbox.Where(e => ids.Contains(e.Id)).ToListAsync(ct);
        foreach (var e in markiert.Where(SoSafeOutbox.Offen))
            e.Status = SoSafeOutbox.Verworfen;
        await db.SaveChangesAsync(ct);
        return markiert.Count;
    }

    /// <summary>Versendet die Mails eines Berichts (nur per Knopf) und schreibt das Protokoll.</summary>
    public async Task<List<SsMailProtokoll>> VersendeAsync(SoSafeBericht bericht, string benutzer, bool erneut, IReadOnlySet<string>? nurVorgesetzte,
        Action<MailMessage>? send = null, CancellationToken ct = default)
    {
        var o = options.CurrentValue.Mail;
        await Sperre.WaitAsync(ct);
        try
        {
            await using var db = await dbFactory.CreateDbContextAsync(ct);
            var bisher = await db.MailProtokoll.Where(p => p.Zeitraum == bericht.Schluessel).ToListAsync(ct);
            var neu = await Task.Run(() => SoSafeVersand.Versende(bericht, bisher, o, benutzer, Jetzt, send ?? SoSafeVersand.Transport(o), erneut, nurVorgesetzte, Bereichsleiter), ct);
            db.MailProtokoll.AddRange(neu);
            await db.SaveChangesAsync(ct);
            logger.LogInformation("SoSafe: Versand {Zeitraum} durch {Benutzer}: {Anzahl} Mails ({Status})", bericht.Schluessel, benutzer, neu.Count,
                string.Join(", ", neu.GroupBy(n => n.Status).Select(g => $"{g.Key} {g.Count()}")));
            return neu;
        }
        finally
        {
            Sperre.Release();
        }
    }

    private static bool Mailadresse(string wert)
    {
        try
        {
            return !string.IsNullOrWhiteSpace(wert) && new MailAddress(wert.Trim()).Address.Equals(wert.Trim(), StringComparison.OrdinalIgnoreCase);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
