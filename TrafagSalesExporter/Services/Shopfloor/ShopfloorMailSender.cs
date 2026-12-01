using System.Globalization;
using System.Net;
using System.Net.Mail;
using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;
using TrafagSalesExporter.Services.Mail;

namespace TrafagSalesExporter.Services.Shopfloor;

/// <summary>
/// Mailversand aus dem Shopfloor (Fabio 26.11.2026 Punkt 11, Entscheid Ingo: bauen, Schalter aus). appsettings
/// <c>Shopfloor:Mail</c>. Solange <see cref="Modus"/> nicht „smtp“ ist oder Host, Absender oder <see cref="SendenAb"/> fehlen,
/// wird nichts versendet und der Postausgang bleibt wie bisher ein Protokoll.
/// Passwort nie ins Repository: nur auf dem Server, z. B. Umgebungsvariable <c>Shopfloor__Mail__Passwort</c> im App-Pool.
/// Seit 2026-12-01 Modus „graph“: Microsoft Graph mit Zertifikat statt SMTP mit Passwort (Entscheid Ingo, ICT; SMTP AUTH Basic endet
/// Ende Dezember 2026), Einstellungen im gemeinsamen Abschnitt <c>GraphMail</c> (<see cref="Graph"/>).
/// </summary>
public sealed class ShopfloorMailOptions
{
    /// <summary>
    /// „aus“ (Standard), „test“ (alles nur an <see cref="TestEmpfaenger"/>, Weg nach <see cref="Weg"/>), echt: „graph“ (Microsoft Graph
    /// mit Zertifikat) oder „smtp“. Echt nur mit eingetragener <see cref="FreigabeEcht"/> (Entscheid Ingo 01.12.2026: Fabio gibt frei).
    /// </summary>
    public string Modus { get; set; } = "aus";
    /// <summary>Versandweg im Modus test: „graph“ (Standard) oder „smtp“.</summary>
    public string Weg { get; set; } = "graph";
    /// <summary>Im Modus test gehen alle Mails nur an diese Adresse, mit Hinweis, an wen sie echt gingen.</summary>
    public string TestEmpfaenger { get; set; } = string.Empty;
    /// <summary>Im Modus test hoechstens so viele Mails je Tag (Rest bleibt wartend und verfaellt beim Einschalten ueber SendenAb).</summary>
    public int TestMaxProTag { get; set; } = 20;
    /// <summary>Freigabe des echten Versands durch Fabio, z. B. „Fabio 2026-12-03“. Leer = echter Versand gesperrt.</summary>
    public string FreigabeEcht { get; set; } = string.Empty;
    /// <summary>Aus dem gemeinsamen Abschnitt <c>GraphMail</c> uebernommen (PostConfigure in der Registrierung).</summary>
    public GraphMailOptions Graph { get; set; } = new();
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 25;
    /// <summary>STARTTLS/SSL (Exchange Online Port 587: true; interner Relay meist false).</summary>
    public bool Ssl { get; set; }
    /// <summary>Leer = ohne Anmeldung (interner Relay).</summary>
    public string Benutzer { get; set; } = string.Empty;
    public string Passwort { get; set; } = string.Empty;
    /// <summary>Absenderadresse, z. B. shopfloor@trafag.com (Vorschlag Fabio, legt ICT an).</summary>
    public string Absender { get; set; } = string.Empty;
    public string AbsenderName { get; set; } = "PPA Shop-Floor";
    /// <summary>
    /// Nur Mails, die ab diesem Zeitpunkt („JJJJ-MM-TT HH:MM“) in den Postausgang kamen, werden versendet. Aeltere „wartend“-Mails
    /// (Protokoll seit Oktober 2026) werden beim ersten Lauf als „nicht gesendet“ markiert und nie nachtraeglich verschickt.
    /// </summary>
    public string SendenAb { get; set; } = string.Empty;
    public int IntervallSekunden { get; set; } = 60;
    public int MaxVersuche { get; set; } = 3;

    public DateTime? SendenAbZeit()
        => DateTime.TryParseExact(SendenAb?.Trim(), ["yyyy-MM-dd HH:mm", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-dd"], CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var d) ? d : null;

    private bool ModusIst(string m) => string.Equals(Modus?.Trim(), m, StringComparison.OrdinalIgnoreCase);
    public bool IstTest => ModusIst("test");
    public bool IstEcht => ModusIst("graph") || ModusIst("smtp");
    public bool PerGraph => ModusIst("graph") || (IstTest && !string.Equals(Weg?.Trim(), "smtp", StringComparison.OrdinalIgnoreCase));
    public bool Ein => IstEcht || IstTest;

    /// <summary>Was fehlt, damit versendet wird (leer = bereit).</summary>
    public List<string> Fehlt()
    {
        var f = new List<string>();
        if (!Ein) f.Add("Modus nicht „test“, „graph“ oder „smtp“");
        if (IstTest && !TestEmpfaenger.Contains('@')) f.Add("Testempfaenger (Shopfloor:Mail:TestEmpfaenger)");
        if (IstEcht && string.IsNullOrWhiteSpace(FreigabeEcht)) f.Add("Freigabe Fabio fuer den echten Versand (Shopfloor:Mail:FreigabeEcht)");
        if (PerGraph) f.AddRange(Graph.Fehlt());
        else if (string.IsNullOrWhiteSpace(Host)) f.Add("Mailserver");
        if (string.IsNullOrWhiteSpace(Absender)) f.Add("Absender");
        if (SendenAbZeit() is null) f.Add("SendenAb");
        return f;
    }

    public bool Bereit => Fehlt().Count == 0;
}

public static class ShopfloorMailVersand
{
    public const string NichtGesendet = "nicht gesendet";

    /// <summary>
    /// Ein Durchlauf: alte Protokollmails markieren, dann die wartenden Mails ab <c>SendenAb</c> versenden. <paramref name="send"/>
    /// verschickt eine Mail (im Betrieb SMTP, im Test eine Liste). Liefert (gesendet, fehlgeschlagen, alt markiert).
    /// </summary>
    /// <remarks>Der Versand selbst laeuft ausserhalb der Schreibsperre der Datenbank (ein langsamer Mailserver blockiert das Board nicht).</remarks>
    public static (int Gesendet, int Fehler, int Alt) Lauf(ShopfloorDb db, ShopfloorMailOptions o, Action<MailMessage> send)
    {
        if (!o.Bereit) return (0, 0, 0);
        var ab = o.SendenAbZeit()!.Value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        var (alt, offen) = db.Write(con =>
        {
            var n = ShopfloorDb.Exec(con,
                "UPDATE mail_outbox SET status=?, error='vor dem Einschalten des Versands protokolliert' WHERE status='wartend' AND ts<?",
                NichtGesendet, ab);
            var rows = ShopfloorDb.Query(con,
                "SELECT id, rcpt, subject, html, text, tries FROM mail_outbox WHERE status='wartend' AND ts>=? ORDER BY id LIMIT 50", ab);
            return (n, rows);
        });
        int ok = 0, err = 0;
        // Modus test: Tageslimit, Rest bleibt wartend (verfaellt beim Einschalten ueber SendenAb)
        var testRest = int.MaxValue;
        if (o.IstTest)
        {
            var heute = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var schon = db.Write(con => ShopfloorDb.QueryOne(con,
                "SELECT count(*) n FROM mail_outbox WHERE status='test' AND sent_at>=?", heute)?.Long("n") ?? 0);
            testRest = Math.Max(0, o.TestMaxProTag - (int)schon);
        }
        foreach (var r in offen)
        {
            if (o.IstTest && testRest <= 0) break;
            var id = r.Long("id");
            var to = SfJson.ParseArray(r.Str("rcpt")).OfType<JsonObject>()
                .Select(x => (Name: SfJson.Str(x["name"]), Email: SfJson.Str(x["email"]).Trim()))
                .Where(x => x.Email.Contains('@')).ToList();
            if (to.Count == 0)
            {
                db.Write(con => ShopfloorDb.Exec(con, "UPDATE mail_outbox SET status='keine Adresse' WHERE id=?", id));
                continue;
            }
            try
            {
                using var m = new MailMessage { From = new MailAddress(o.Absender.Trim(), o.AbsenderName), Subject = r.Str("subject") ?? "[Shop-Floor]" };
                m.Body = r.Str("html") ?? r.Str("text") ?? string.Empty;
                m.IsBodyHtml = r.Str("html") is not null;
                var text = r.Str("text");
                if (o.IstTest)
                {
                    // Test (Entscheid Ingo 01.12.): nur an den Testempfaenger, Hinweis an wen die Mail echt ginge
                    var echt = string.Join(", ", to.Select(x => string.IsNullOrWhiteSpace(x.Name) ? x.Email : $"{x.Name} <{x.Email}>"));
                    m.Subject = "[TEST] " + m.Subject;
                    m.To.Add(new MailAddress(o.TestEmpfaenger.Trim()));
                    m.Body = m.IsBodyHtml
                        ? $"<p style=\"background:#fff4e5;border:1px solid #f0c48a;padding:6px 10px;font-family:Segoe UI,Arial,sans-serif\">[TEST] Diese Mail ginge an: {System.Net.WebUtility.HtmlEncode(echt)}</p>" + m.Body
                        : $"[TEST] Diese Mail ginge an: {echt}\n\n" + m.Body;
                    if (text is not null) text = $"[TEST] Diese Mail ginge an: {echt}\n\n" + text;
                }
                else
                    foreach (var (name, email) in to) m.To.Add(new MailAddress(email, name));
                if (m.IsBodyHtml && text is not null)
                    m.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(text, null, "text/plain"));
                send(m);
                db.Write(con => ShopfloorDb.Exec(con,
                    "UPDATE mail_outbox SET status=?, sent_at=?, error=NULL, tries=tries+1 WHERE id=?", o.IstTest ? "test" : "gesendet", ShopfloorDb.Now(), id));
                ok++;
                testRest--;
            }
            catch (Exception ex)
            {
                var tries = r.Long("tries") + 1;
                var msg = ex.Message.Length > 500 ? ex.Message[..500] : ex.Message;
                db.Write(con => ShopfloorDb.Exec(con, "UPDATE mail_outbox SET status=?, error=?, tries=? WHERE id=?",
                    tries >= o.MaxVersuche ? "Fehler" : "wartend", msg, tries, id));
                err++;
            }
        }
        return (ok, err, alt);
    }

    /// <summary>Versandweg nach Modus: Graph mit Zertifikat oder SMTP.</summary>
    public static Action<MailMessage> Transport(ShopfloorMailOptions o) => o.PerGraph ? GraphMailClient.Sender(o.Graph) : Smtp(o);

    public static Action<MailMessage> Smtp(ShopfloorMailOptions o) => m =>
    {
        using var c = new SmtpClient(o.Host.Trim(), o.Port) { EnableSsl = o.Ssl, DeliveryMethod = SmtpDeliveryMethod.Network, Timeout = 30000 };
        if (!string.IsNullOrWhiteSpace(o.Benutzer))
            c.Credentials = new NetworkCredential(o.Benutzer.Trim(), o.Passwort);
        else
            c.UseDefaultCredentials = false;
        c.Send(m);
    };

    /// <summary>Versandstatus fuer die Seite „Personen &amp; Mail“ (ohne Passwort).</summary>
    public static JsonObject Status(ShopfloorMailOptions o, string baseUrl, SqliteConnection con)
    {
        var fehlt = new JsonArray();
        foreach (var f in o.Fehlt()) fehlt.Add(f);
        return new JsonObject
        {
            ["modus"] = o.IstTest ? "test" : o.PerGraph ? "graph" : o.Ein ? "smtp" : "aus",
            ["test_empfaenger"] = o.IstTest ? o.TestEmpfaenger : string.Empty,
            ["freigabe"] = o.FreigabeEcht ?? string.Empty,
            ["absender"] = o.Absender ?? string.Empty,
            ["server"] = o.PerGraph ? $"Microsoft Graph ({o.Graph.Kurz})" : string.IsNullOrWhiteSpace(o.Host) ? string.Empty : $"{o.Host.Trim()}:{o.Port}",
            ["senden_ab"] = o.SendenAb ?? string.Empty,
            ["base_url"] = baseUrl,
            ["bereit"] = o.Bereit,
            ["fehlt"] = fehlt,
            ["wartend"] = ShopfloorDb.QueryOne(con, "SELECT count(*) n FROM mail_outbox WHERE status='wartend'")?.Long("n") ?? 0
        };
    }
}

/// <summary>Versendet den Postausgang im Hintergrund, sobald <c>Shopfloor:Mail</c> bereit ist (Standard: aus).</summary>
public sealed class ShopfloorMailSender : BackgroundService
{
    private readonly ShopfloorStoreProvider _provider;
    private readonly IOptionsMonitor<ShopfloorOptions> _options;
    private readonly ILogger<ShopfloorMailSender> _logger;

    public ShopfloorMailSender(ShopfloorStoreProvider provider, IOptionsMonitor<ShopfloorOptions> options, ILogger<ShopfloorMailSender> logger)
    {
        _provider = provider;
        _options = options;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(45), stoppingToken).ConfigureAwait(false);
        var letztePruefung = DateTime.MinValue;
        var letzterRadar = DateTime.MinValue;
        while (!stoppingToken.IsCancellationRequested)
        {
            var o = _options.CurrentValue.Mail;
            try
            {
                // Zieltermin ueberschritten (Fabio 27.11.2026 Punkt 18): stuendlich pruefen, auch bei ausgeschaltetem Versand
                // (die Mails liegen dann nur im Protokoll und werden wegen SendenAb nie nachtraeglich verschickt)
                if (DateTime.Now - letztePruefung >= TimeSpan.FromHours(1))
                {
                    letztePruefung = DateTime.Now;
                    var store = _provider.Store;
                    var n = store.Db.Write(con => ShopfloorMail.Ueberfaellig(con, store.Config, store.BaseUrl, DateTime.Today));
                    if (n > 0)
                        _logger.LogInformation("Shopfloor-Mail: {N} Mails wegen ueberschrittenem Zieltermin in den Postausgang gelegt.", n);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Shopfloor: Pruefung ueberschrittener Zieltermine fehlgeschlagen.");
            }
            try
            {
                // Radar je Stichtag (Fabio/Marco 27.11.2026 Punkt 13): Monatsletzter ab 18 Uhr festhalten, fehlenden Vormonat nachholen
                if (DateTime.Now - letzterRadar >= TimeSpan.FromMinutes(15))
                {
                    letzterRadar = DateTime.Now;
                    foreach (var t in _provider.Store.RadarMonatsende(DateTime.Now))
                        _logger.LogInformation("Shopfloor-Radar: Stand {Stichtag} festgehalten.", t);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Shopfloor: Radar-Monatsabschluss fehlgeschlagen.");
            }
            try
            {
                if (o.Bereit)
                {
                    var (ok, err, alt) = ShopfloorMailVersand.Lauf(_provider.Store.Db, o, ShopfloorMailVersand.Transport(o));
                    if (ok + err + alt > 0)
                        _logger.LogInformation("Shopfloor-Mail: {Ok} gesendet, {Err} Fehler, {Alt} alte Protokollmails nicht versendet.", ok, err, alt);
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Shopfloor-Mailversand fehlgeschlagen.");
            }
            await Task.Delay(TimeSpan.FromSeconds(Math.Max(15, o.IntervallSekunden)), stoppingToken).ConfigureAwait(false);
        }
    }
}
