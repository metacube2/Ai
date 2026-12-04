using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using TrafagSalesExporter.Services.Mail;

namespace TrafagSalesExporter.Services.Shopfloor;

/// <summary>
/// Unterhalt automatisch statt Handeingabe (Mail Fabio 02.12.2026 Punkt 7), beide Quellen Standard aus. Doku:
/// docs/SHOPFLOOR_2026-10-07.md Abschnitt 33.
/// </summary>
public sealed class ShopfloorUnterhaltOptions
{
    /// <summary>Abrufzeiten (Mo bis Fr, kommagetrennt), wenn eine Quelle eingeschaltet ist. Text statt Liste, weil der
    /// Konfigurations-Binder eine Liste an den Standard anhaengt statt ihn zu ersetzen.</summary>
    public string Zeiten { get; set; } = "06:50,12:50";

    public string[] ZeitenListe() => ShopfloorUnterhalt.Liste(Zeiten);

    public ShopfloorStoerungenOptions Stoerungen { get; set; } = new();

    public ShopfloorOperations1Options Operations1 { get; set; } = new();
}

/// <summary>
/// 7a Stoerungen aus der SharePoint-Liste „Störungen“ (Site Betriebsunterhalt, /Lists/Strungserfassung) ueber Microsoft Graph mit der
/// App-Registrierung des Mailversands (Abschnitt GraphMail). Braucht Sites.Selected und das Recht read auf der Site (ICT).
/// Spaltennamen sind die internen Namen der Liste; die Vorschau (GET unterhalt/stoerungen) zeigt sie, falls sie nicht passen.
/// </summary>
public sealed class ShopfloorStoerungenOptions
{
    /// <summary>Automatisch schreiben (Zeiten in <see cref="ShopfloorUnterhaltOptions.Zeiten"/>). Die Vorschau geht auch ohne.</summary>
    public bool Enabled { get; set; }

    /// <summary>Adresse der Site, z. B. https://trafag.sharepoint.com/sites/Betriebsunterhalt (Wert auf dem Server).</summary>
    public string SiteUrl { get; set; } = string.Empty;

    /// <summary>Name der Liste in der Adresse oder Anzeigename.</summary>
    public string Liste { get; set; } = "Strungserfassung";

    public string FeldDatum { get; set; } = "Datum";
    public string FeldDauer { get; set; } = "Dauer";
    public string FeldAnlage { get; set; } = "Anlagennummer";
    public string FeldAbteilung { get; set; } = "Abteilung";
    public string FeldKategorie { get; set; } = "Kategorie";

    /// <summary>Nur diese Abteilungen zaehlen (kommagetrennt, leer = alle). Offene Frage an Fabio.</summary>
    public string NurAbteilungen { get; set; } = string.Empty;

    /// <summary>Nur diese Kategorien zaehlen (kommagetrennt, leer = alle). Offene Frage an Fabio.</summary>
    public string NurKategorien { get; set; } = string.Empty;

    /// <summary>So viele Kalendertage zurueck neu schreiben, damit nachgetragene Stoerungen ankommen.</summary>
    public int TageZurueck { get; set; } = 14;
}

/// <summary>
/// 7b offene Instandhaltungen aus Operations1 (REST, Bearer-Token eines technischen API-Benutzers). Offen = Orders (keine Tasks) mit
/// Status not-started, in-progress, paused, problem; nicht scheduled, in-edit, done, cancelled (Fabio 02.12.). Die API-Doku ist nur mit
/// Passwort lesbar; Pfad, Statusfeld und Listenfeld sind deshalb einstellbar und mit der Vorschau zu pruefen, sobald der Token da ist.
/// Der Token steht nur in appsettings.Production.json auf dem Server und wird nie ausgegeben oder protokolliert.
/// </summary>
public sealed class ShopfloorOperations1Options
{
    public bool Enabled { get; set; }

    public string BaseUrl { get; set; } = "https://api.operations1.app/tenants/trafag";

    public string OrdersPfad { get; set; } = "orders";

    public string Token { get; set; } = string.Empty;

    /// <summary>Feld mit dem Status (Punkt fuer verschachtelte Felder). Vorschau 04.12.2026: Orders und Reports liefern <c>state</c>.</summary>
    public string StatusFeld { get; set; } = "state";

    /// <summary>Seitengroesse (API-Doku: pageSize 10 bis 200, Seite pageIndex ab 0; mit dem Token am 04.12. geprueft).</summary>
    public int PageSize { get; set; } = 200;

    /// <summary>Hoechstens so viele Seiten je Abruf; wird die Grenze erreicht, meldet die Vorschau <c>gekappt</c>.</summary>
    public int MaxSeiten { get; set; } = 50;

    /// <summary>Feld, das einen archivierten Auftrag kennzeichnet. Entscheid Fabio 04.12.: archivierte offene Auftraege zaehlen nicht zu
    /// <c>ih_offen</c>, sondern stehen separat in <c>ih_offen_arch</c>.</summary>
    public string ArchivFeld { get; set; } = "archived";

    /// <summary>Pfad der ausgefuehrten Wartungen (Reports), Regel Fabio 04.12.</summary>
    public string ReportsPfad { get; set; } = "reports";

    /// <summary>Handwerte in ih_offen, ih_offen_arch, vih_anz und vih_anz_cz ersetzen (Freigabe Ingo 04.12.2026).</summary>
    public bool HandwerteUeberschreiben { get; set; }

    /// <summary>Wartungen (vih_anz, vih_anz_cz) automatisch schreiben, Zeiten wie <see cref="ShopfloorUnterhaltOptions.Zeiten"/>.
    /// Eigener Schalter, damit die offenen Instandhaltungen die Handwerte der Wartungen nie beruehren.</summary>
    public bool WartungenEnabled { get; set; }

    /// <summary>Abschlusstag eines Reports. Die API hat kein Abschlussfeld; bei done ist die letzte Aenderung der Abschluss
    /// (November 2026: updatedAt und createdAt ergeben beide Fabios Kontrollwert 63).</summary>
    public string ReportsDatumFeld { get; set; } = "updatedAt";

    /// <summary>Sprache der tschechischen Reports; diese zaehlen separat als CZ (Regel Fabio: CZ nicht mit CH zusammenzaehlen).</summary>
    public string CzLocale { get; set; } = "cs";

    /// <summary>Testbenutzer, dessen Reports nicht zaehlen (Ersteller oder letzter Bearbeiter, Teiltext, Gross/Klein egal).</summary>
    public string DummyName { get; set; } = "dummy";

    /// <summary>So viele Kalendertage zurueck neu schreiben (nachtraeglich abgeschlossene Reports).</summary>
    public int WartungenTageZurueck { get; set; } = 14;

    /// <summary>Feld mit der Liste in der Antwort; leer = Antwort ist eine Liste oder das erste Feld data/items/results/orders.</summary>
    public string ListenFeld { get; set; } = string.Empty;

    public string OffenStatus { get; set; } = "not-started,in-progress,paused,problem";

    /// <summary>Datumsfeld fuer „faellig“ (z. B. startDate oder dueDate). Gesetzt zaehlt <c>ih_offen</c> nur offene Auftraege, deren
    /// Datum (Schweizer Tag) heute oder frueher ist; Auftraege ohne Datum zaehlen dann nicht. Leer = alle offenen (Stand bis 04.12.:
    /// 1'016, davon 1'011 not-started, Fabios Excel 2 bis 7). Der Abruf meldet die Aufteilung je Feld unter <c>faellig</c>.</summary>
    public string FaelligFeld { get; set; } = string.Empty;

    /// <summary>Mit <see cref="FaelligFeld"/>: <c>bis_heute</c> (Datum heute oder frueher) oder <c>heute</c> (nur Datum heute).
    /// Entscheid Ingo 04.12.2026: offene Instandhaltungen = heute faellige (dueDate heute, Stand 04.12.: 2).</summary>
    public string FaelligModus { get; set; } = "bis_heute";

    /// <summary>Header <c>accept-version</c>, den die API verlangt (Mail zum API-Benutzer API_User_Shopfloor, 04.12.2026). Leer = ohne Header.</summary>
    public string AcceptVersion { get; set; } = "2026-10-19";

    /// <summary>Pause zwischen zwei Seiten in Millisekunden; die API erlaubt hoechstens 100 Anfragen pro Minute.</summary>
    public int PauseMs { get; set; } = 700;

    public string? Proxy { get; set; }
}

/// <summary>Reine Rechenfunktionen fuer Punkt 7 (ohne Netz, getestet in ShopfloorFabio0212Tests).</summary>
public static class ShopfloorUnterhalt
{
    public const string Modul = "unterhalt";
    public const string QuelleSharePoint = "SharePoint";
    public const string QuelleOperations1 = "Operations1";

    private static readonly TimeZoneInfo Schweiz = LadeZone();

    private static TimeZoneInfo LadeZone()
    {
        foreach (var id in new[] { "Europe/Zurich", "W. Europe Standard Time" })
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (TimeZoneNotFoundException) { }
            catch (InvalidTimeZoneException) { }
        }
        return TimeZoneInfo.Local;
    }

    /// <summary>Schweizer Kalendertag eines in UTC gespeicherten SharePoint-Datums (23:00Z im Winter, 22:00Z im Sommer = Folgetag).</summary>
    public static DateOnly? TagSchweiz(string? wert)
    {
        if (string.IsNullOrWhiteSpace(wert)
            || !DateTimeOffset.TryParse(wert, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var t))
            return null;
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(t, Schweiz).DateTime);
    }

    public static string[] Liste(string? s)
        => (s ?? string.Empty).Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>
    /// Anzahl Stoerungen und Stoerungsdauer [h] je Schweizer Tag fuer die Arbeitstage von <paramref name="von"/> bis
    /// <paramref name="bis"/> (Tage ohne Stoerung = 0). <paramref name="felder"/> sind die fields-Objekte der Listeneintraege.
    /// </summary>
    public static List<JsonObject> Stoerungen(IEnumerable<JsonObject> felder, ShopfloorStoerungenOptions o, DateOnly von, DateOnly bis,
        out JsonObject detail)
    {
        var abteilungen = Liste(o.NurAbteilungen).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var kategorien = Liste(o.NurKategorien).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var je = new SortedDictionary<DateOnly, (int Anzahl, decimal Stunden)>();
        int gelesen = 0, ohneDatum = 0, ausserhalb = 0, gefiltert = 0;
        foreach (var f in felder)
        {
            gelesen++;
            var tag = TagSchweiz(Text(f, o.FeldDatum));
            if (tag is null) { ohneDatum++; continue; }
            if (tag < von || tag > bis) { ausserhalb++; continue; }
            if ((abteilungen.Count > 0 && !abteilungen.Contains(Text(f, o.FeldAbteilung)))
                || (kategorien.Count > 0 && !kategorien.Contains(Text(f, o.FeldKategorie))))
            {
                gefiltert++;
                continue;
            }
            var alt = je.GetValueOrDefault(tag.Value);
            je[tag.Value] = (alt.Anzahl + 1, alt.Stunden + Zahl(f, o.FeldDauer));
        }
        var tage = new List<JsonObject>();
        for (var d = von; d <= bis; d = d.AddDays(1))
        {
            var (anzahl, stunden) = je.GetValueOrDefault(d);
            // Wochenende/Feiertag nur, wenn dort tatsaechlich eine Stoerung erfasst ist
            if (!ShopfloorKalender.IstArbeitstag(d) && anzahl == 0)
                continue;
            tage.Add(new JsonObject
            {
                ["day"] = d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                ["werte"] = new JsonObject
                {
                    [Modul] = new JsonObject { ["stoerungen"] = anzahl, ["stoer_dauer"] = Math.Round(stunden, 2) }
                }
            });
        }
        detail = new JsonObject
        {
            ["gelesen"] = gelesen,
            ["ohne_datum"] = ohneDatum,
            ["ausserhalb_zeitraum"] = ausserhalb,
            ["gefiltert"] = gefiltert,
            ["von"] = von.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["bis"] = bis.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        };
        return tage;
    }

    /// <summary>Eintraege einer Operations1-Antwort (Liste direkt oder unter <paramref name="listenFeld"/> bzw. data/items/results/orders).</summary>
    public static List<JsonObject> Eintraege(JsonNode? antwort, string listenFeld)
    {
        var liste = antwort switch
        {
            JsonArray a => a,
            JsonObject o when listenFeld.Length > 0 => Pfad(o, listenFeld) as JsonArray,
            JsonObject o => new[] { "data", "items", "results", "orders" }.Select(k => o[k]).OfType<JsonArray>().FirstOrDefault(),
            _ => null
        };
        return liste?.OfType<JsonObject>().ToList() ?? [];
    }

    /// <summary>Adresse der naechsten Seite, falls die Antwort eine nennt (next, links.next, nextPageUrl, @odata.nextLink).</summary>
    public static string? NaechsteSeite(JsonNode? antwort, string basis)
    {
        if (antwort is not JsonObject o)
            return null;
        foreach (var pfad in new[] { "next", "links.next", "nextPageUrl", "@odata.nextLink", "meta.next" })
        {
            if (Pfad(o, pfad) is JsonValue v && v.TryGetValue<string>(out var s) && !string.IsNullOrWhiteSpace(s))
                return Uri.TryCreate(s, UriKind.Absolute, out var abs) ? abs.ToString() : new Uri(new Uri(basis.TrimEnd('/') + "/"), s).ToString();
        }
        return null;
    }

    /// <summary>Statuswert eines Eintrags; ein Objekt als Status liefert dessen key/name/value.</summary>
    public static string Status(JsonObject eintrag, string statusFeld)
        => Pfad(eintrag, statusFeld) switch
        {
            JsonValue v when v.TryGetValue<string>(out var s) => s.Trim(),
            JsonObject so => new[] { "key", "name", "value" }.Select(k => so[k]).OfType<JsonValue>()
                .Select(v => v.TryGetValue<string>(out var s) ? s.Trim() : null).FirstOrDefault(s => s is not null) ?? string.Empty,
            _ => string.Empty
        };

    /// <summary>
    /// Anzahl offene Instandhaltungen (nicht archiviert), davon getrennt die archivierten mit offenem Status (Entscheid Fabio 04.12.),
    /// und Zaehlung je Status (Gross/Klein, - und _ gleich).
    /// </summary>
    public static (int Offen, int Archiviert, JsonObject JeStatus) OffeneInstandhaltungen(IEnumerable<JsonObject> eintraege, ShopfloorOperations1Options o, DateOnly? heute = null)
    {
        var offen = Liste(o.OffenStatus).Select(Norm).ToHashSet(StringComparer.Ordinal);
        var je = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var stichtag = heute ?? DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, Schweiz).DateTime);
        int n = 0, arch = 0;
        foreach (var e in eintraege)
        {
            var s = Status(e, o.StatusFeld);
            je[s.Length == 0 ? "(leer)" : s] = je.GetValueOrDefault(s.Length == 0 ? "(leer)" : s) + 1;
            if (!offen.Contains(Norm(s)))
                continue;
            if (o.FaelligFeld.Length > 0
                && !(TagSchweiz(Text(e, o.FaelligFeld)) is { } d
                     && (string.Equals(o.FaelligModus, "heute", StringComparison.OrdinalIgnoreCase) ? d == stichtag : d <= stichtag)))
                continue;
            if (Wahr(e, o.ArchivFeld)) arch++;
            else n++;
        }
        var obj = new JsonObject();
        foreach (var (k, v) in je)
            obj[k] = v;
        return (n, arch, obj);
    }

    /// <summary>Offene, nicht archivierte Auftraege je Datumsfeld aufgeteilt nach Schweizer Tag: vor heute, heute, spaeter, ohne Datum.
    /// Grundlage fuer die Wahl von <see cref="ShopfloorOperations1Options.FaelligFeld"/> (nur Zaehlungen, keine Namen).</summary>
    public static JsonObject FaelligAufteilung(IEnumerable<JsonObject> eintraege, ShopfloorOperations1Options o, DateOnly heute, params string[] felder)
    {
        var offen = Liste(o.OffenStatus).Select(Norm).ToHashSet(StringComparer.Ordinal);
        var liste = eintraege.Where(e => offen.Contains(Norm(Status(e, o.StatusFeld))) && !Wahr(e, o.ArchivFeld)).ToList();
        var obj = new JsonObject();
        foreach (var feld in felder)
        {
            int vor = 0, amTag = 0, spaeter = 0, leer = 0;
            foreach (var e in liste)
            {
                if (TagSchweiz(Text(e, feld)) is not { } d) leer++;
                else if (d < heute) vor++;
                else if (d == heute) amTag++;
                else spaeter++;
            }
            obj[feld] = new JsonObject { ["vor_heute"] = vor, ["heute"] = amTag, ["spaeter"] = spaeter, ["ohne"] = leer };
        }
        return obj;
    }

    /// <summary>Wahrheitswert eines Felds (true, "true", 1); leerer Feldname oder fehlendes Feld = falsch.</summary>
    public static bool Wahr(JsonObject e, string feld)
        => feld.Length > 0 && Pfad(e, feld) is JsonValue v
           && ((v.TryGetValue<bool>(out var b) && b)
               || (v.TryGetValue<string>(out var s) && (s.Equals("true", StringComparison.OrdinalIgnoreCase) || s == "1"))
               || (v.TryGetValue<int>(out var i) && i != 0));

    /// <summary>
    /// Adresse einer Seite: <paramref name="pfad"/> unter <paramref name="basis"/>, dazu pageSize, pageIndex (ab 0) und je Status ein
    /// Parameter <c>states</c> (am 04.12. geprueft: wiederholter Parameter filtert serverseitig).
    /// </summary>
    public static string SeitenUrl(string basis, string pfad, int pageSize, int pageIndex, IEnumerable<string> states)
    {
        var url = $"{basis.TrimEnd('/')}/{pfad.TrimStart('/')}";
        var teile = new List<string> { $"pageSize={pageSize}", $"pageIndex={pageIndex}" };
        teile.AddRange(states.Select(s => "states=" + Uri.EscapeDataString(s)));
        return url + (url.Contains('?') ? "&" : "?") + string.Join("&", teile);
    }

    /// <summary>
    /// Wartungen je Schweizer Tag nach Regel Fabio 04.12.2026: Reports im Zustand done, die an einem Order haengen, ohne Testbenutzer
    /// „Dummy“, am Tag des Abschlusses (<see cref="ShopfloorOperations1Options.ReportsDatumFeld"/>); tschechische Reports separat.
    /// Arbeitstage von <paramref name="von"/> bis <paramref name="bis"/> mit 0, andere Tage nur mit Wartung.
    /// </summary>
    public static List<JsonObject> Wartungen(IEnumerable<JsonObject> reports, ShopfloorOperations1Options o, DateOnly von, DateOnly bis)
    {
        var je = new SortedDictionary<DateOnly, (int Ch, int Cz)>();
        foreach (var r in reports)
        {
            if (Norm(Status(r, o.StatusFeld)) != "done" || Text(r, "orderId").Length == 0)
                continue;
            if (o.DummyName.Length > 0 && new[] { "createdByUserName", "updatedByUserName" }
                    .Any(f => Text(r, f).Contains(o.DummyName, StringComparison.OrdinalIgnoreCase)))
                continue;
            if (TagSchweiz(Text(r, o.ReportsDatumFeld)) is not { } tag || tag < von || tag > bis)
                continue;
            var alt = je.GetValueOrDefault(tag);
            je[tag] = string.Equals(Text(r, "localeCode"), o.CzLocale, StringComparison.OrdinalIgnoreCase)
                ? (alt.Ch, alt.Cz + 1) : (alt.Ch + 1, alt.Cz);
        }
        var tage = new List<JsonObject>();
        for (var d = von; d <= bis; d = d.AddDays(1))
        {
            var (ch, cz) = je.GetValueOrDefault(d);
            if (!ShopfloorKalender.IstArbeitstag(d) && ch + cz == 0)
                continue;
            tage.Add(new JsonObject
            {
                ["day"] = d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                ["werte"] = new JsonObject { [Modul] = new JsonObject { ["vih_anz"] = ch, ["vih_anz_cz"] = cz } }
            });
        }
        return tage;
    }

    /// <summary>
    /// Auswertung der Reports ohne Personendaten (Wartungen, Regel Fabio 04.12.): je Zustand, Sprache, mit/ohne Order, archiviert,
    /// Treffer „Dummy“ je Namensfeld, cycleTime (Kennzahlen), Schluessel von assignment/classCharacteristics, dazu je Datumsfeld die
    /// Reports im Monat <paramref name="monat"/> (Schweizer Tag) ueber alle Zustaende und nur done mit Order (Kontrollwert Fabio: 63).
    /// </summary>
    public static JsonObject ReportsAuswertung(IReadOnlyList<JsonObject> reports, ShopfloorOperations1Options o, DateOnly monat)
    {
        static void Plus(SortedDictionary<string, int> d, string k) => d[k] = d.GetValueOrDefault(k) + 1;
        static JsonObject Obj(SortedDictionary<string, int> d) { var x = new JsonObject(); foreach (var (k, v) in d) x[k] = v; return x; }
        var jeState = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var jeLocale = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var jeLocaleDone = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var dummy = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var schluessel = new SortedDictionary<string, int>(StringComparer.Ordinal);
        int mitOrder = 0, ohneOrder = 0, archiviert = 0;
        var zyklus = new List<double>();
        string[] datumsFelder = ["createdAt", "updatedAt", "firstOpenedAt"];
        var monatAlle = datumsFelder.ToDictionary(f => f, _ => 0);
        var monatDone = datumsFelder.ToDictionary(f => f, _ => 0);
        var formate = new JsonObject();
        foreach (var r in reports)
        {
            var state = Status(r, o.StatusFeld);
            Plus(jeState, state.Length == 0 ? "(leer)" : state);
            var loc = Text(r, "localeCode");
            Plus(jeLocale, loc.Length == 0 ? "(leer)" : loc);
            var done = Norm(state) == "done";
            var hatOrder = Text(r, "orderId").Length > 0;
            if (done && hatOrder) Plus(jeLocaleDone, loc.Length == 0 ? "(leer)" : loc);
            if (hatOrder) mitOrder++; else ohneOrder++;
            if (Wahr(r, o.ArchivFeld)) archiviert++;
            foreach (var f in new[] { "createdByUserName", "updatedByUserName" })
                if (Text(r, f).Contains("dummy", StringComparison.OrdinalIgnoreCase)) Plus(dummy, f);
            foreach (var f in new[] { "assignment", "classCharacteristics" })
                switch (r[f])
                {
                    case JsonObject jo: foreach (var kv in jo) Plus(schluessel, $"{f}.{kv.Key}"); break;
                    case JsonArray ja: foreach (var el in ja.OfType<JsonObject>()) foreach (var kv in el) Plus(schluessel, $"{f}[].{kv.Key}"); break;
                }
            if (r["cycleTime"] is JsonValue cv && (cv.TryGetValue<double>(out var c) || double.TryParse(cv.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out c)))
                zyklus.Add(c);
            foreach (var f in datumsFelder)
            {
                var tag = TagSchweiz(Text(r, f));
                if (tag is { } t && t.Year == monat.Year && t.Month == monat.Month)
                {
                    monatAlle[f]++;
                    if (done && hatOrder) monatDone[f]++;
                }
                if (done && !formate.ContainsKey(f) && Text(r, f).Length > 0)
                    formate[f] = Text(r, f);   // Zeitstempel als Formatbeispiel, keine Personendaten
            }
            if (done && !formate.ContainsKey("cycleTime") && r["cycleTime"] is JsonValue cz)
                formate["cycleTime"] = cz.ToJsonString();
        }
        zyklus.Sort();
        JsonObject Monat(Dictionary<string, int> d) { var x = new JsonObject(); foreach (var (k, v) in d) x[k] = v; return x; }
        return new JsonObject
        {
            ["gesamt"] = reports.Count,
            ["je_state"] = Obj(jeState),
            ["je_localeCode"] = Obj(jeLocale),
            ["je_localeCode_done_mit_order"] = Obj(jeLocaleDone),
            ["mit_order"] = mitOrder,
            ["ohne_order"] = ohneOrder,
            ["archiviert"] = archiviert,
            ["dummy_treffer"] = Obj(dummy),
            ["schluessel_assignment_merkmale"] = Obj(schluessel),
            ["cycleTime"] = zyklus.Count == 0 ? null : new JsonObject
            {
                ["anzahl"] = zyklus.Count, ["min"] = zyklus[0], ["median"] = zyklus[zyklus.Count / 2], ["max"] = zyklus[^1]
            },
            ["monat"] = monat.ToString("yyyy-MM", CultureInfo.InvariantCulture),
            ["monat_alle_zustaende"] = Monat(monatAlle),
            ["monat_done_mit_order"] = Monat(monatDone),
            ["formatbeispiel_done"] = formate
        };
    }

    private static string Norm(string s) => s.Trim().Replace('_', '-').Replace(' ', '-').ToLowerInvariant();

    private static JsonNode? Pfad(JsonObject o, string pfad)
    {
        JsonNode? n = o;
        foreach (var teil in pfad.Split('.', StringSplitOptions.RemoveEmptyEntries))
            n = n is JsonObject x ? x[teil] : null;
        return n;
    }

    private static string Text(JsonObject f, string feld)
        => f[feld] switch
        {
            JsonValue v when v.TryGetValue<string>(out var s) => s.Trim(),
            JsonValue v => v.ToJsonString().Trim('"'),
            JsonObject o when o["LookupValue"] is JsonValue lv && lv.TryGetValue<string>(out var l) => l.Trim(),
            _ => string.Empty
        };

    private static decimal Zahl(JsonObject f, string feld)
        => f[feld] switch
        {
            JsonValue v when v.TryGetValue<decimal>(out var d) => d,
            JsonValue v when v.TryGetValue<double>(out var dd) => (decimal)dd,
            JsonValue v when v.TryGetValue<string>(out var s)
                && decimal.TryParse(s.Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var p) => p,
            _ => 0m
        };
}

/// <summary>Abruf und Schreiben fuer Punkt 7 (Hintergrunddienst und Endpunkte GET/POST unterhalt/stoerungen, unterhalt/operations1).</summary>
public sealed class ShopfloorUnterhaltSync : BackgroundService
{
    private readonly ShopfloorStoreProvider _stores;
    private readonly IOptionsMonitor<ShopfloorOptions> _options;
    private readonly ILogger<ShopfloorUnterhaltSync> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private DateTime _letzterSlot = DateTime.MinValue;

    public ShopfloorUnterhaltSync(ShopfloorStoreProvider stores, IOptionsMonitor<ShopfloorOptions> options, ILogger<ShopfloorUnterhaltSync> logger)
    {
        _stores = stores;
        _options = options;
        _logger = logger;
    }

    public JsonObject LastResult { get; } = new() { ["ok"] = false, ["meldung"] = "noch nicht gelaufen (Schalter Shopfloor:Unterhalt:*:Enabled)" };

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var u = _options.CurrentValue.Unterhalt;
                if ((u.Stoerungen.Enabled || u.Operations1.Enabled || u.Operations1.WartungenEnabled)
                    && ShopfloorSapSync.DueSlot(u.ZeitenListe(), DateTime.Now, _letzterSlot) is { } slot)
                {
                    _letzterSlot = slot;
                    if (u.Stoerungen.Enabled)
                        await Lauf("stoerungen", () => StoerungenAsync(true, stoppingToken));
                    if (u.Operations1.Enabled)
                        await Lauf("operations1", () => Operations1Async(true, stoppingToken));
                    if (u.Operations1.WartungenEnabled)
                        await Lauf("wartungen", () => WartungenAsync(true, stoppingToken));
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Shopfloor: Unterhalt-Abruf fehlgeschlagen.");
            }
            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }

    private async Task Lauf(string name, Func<Task<JsonObject>> f)
    {
        try
        {
            LastResult[name] = await f();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LastResult[name] = new JsonObject { ["ok"] = false, ["zeit"] = Jetzt(), ["meldung"] = ex.GetBaseException().Message };
            _logger.LogWarning("Shopfloor: Unterhalt {Quelle} fehlgeschlagen: {Meldung}", name, ex.GetBaseException().Message);
        }
    }

    private static string Jetzt() => DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    /// <summary>7a: Liste lesen, je Tag zaehlen; mit <paramref name="write"/> als Quelle SharePoint schreiben (Handwerte bleiben).</summary>
    public async Task<JsonObject> StoerungenAsync(bool write, CancellationToken ct)
    {
        var o = _options.CurrentValue;
        var s = o.Unterhalt.Stoerungen;
        if (string.IsNullOrWhiteSpace(s.SiteUrl))
            throw new InvalidOperationException("Shopfloor:Unterhalt:Stoerungen:SiteUrl fehlt (Adresse der Site Betriebsunterhalt).");
        var fehlt = o.Mail.Graph.Fehlt();
        if (fehlt.Count > 0)
            throw new InvalidOperationException("Graph-Anmeldung unvollstaendig: " + string.Join(", ", fehlt));
        await _gate.WaitAsync(ct);
        try
        {
            var graph = GraphMailClient.Fuer(o.Mail.Graph);
            var (felder, spalten) = await Task.Run(() => LiesListe(graph, s), ct);
            var bis = DateOnly.FromDateTime(DateTime.Today);
            var von = bis.AddDays(-Math.Clamp(s.TageZurueck, 0, 90));
            var tage = ShopfloorUnterhalt.Stoerungen(felder, s, von, bis, out var detail);
            var result = new JsonObject
            {
                ["ok"] = true,
                ["zeit"] = Jetzt(),
                ["detail"] = detail,
                ["spalten"] = spalten,
                ["tage"] = new JsonArray(tage.Select(t => (JsonNode)new JsonObject
                {
                    ["day"] = t["day"]!.GetValue<string>(),
                    ["stoerungen"] = t["werte"]![ShopfloorUnterhalt.Modul]!["stoerungen"]!.DeepClone(),
                    ["stoer_dauer"] = t["werte"]![ShopfloorUnterhalt.Modul]!["stoer_dauer"]!.DeepClone()
                }).ToArray()),
                ["geschrieben"] = false
            };
            if (write)
                result["ergebnis"] = Schreibe(tage, ShopfloorUnterhalt.QuelleSharePoint, false, out var _);
            result["geschrieben"] = write;
            return result;
        }
        finally
        {
            _gate.Release();
        }
    }

    private static (List<JsonObject> Felder, JsonArray Spalten) LiesListe(GraphMailClient graph, ShopfloorStoerungenOptions s)
    {
        var uri = new Uri(s.SiteUrl.Trim());
        var site = JsonNode.Parse(graph.Lesen($"sites/{uri.Host}:{uri.AbsolutePath.TrimEnd('/')}?$select=id"));
        var siteId = site?["id"]?.GetValue<string>() ?? throw new InvalidOperationException("Site nicht gefunden.");
        var listen = JsonNode.Parse(graph.Lesen($"sites/{siteId}/lists?$select=id,name,displayName"))?["value"] as JsonArray ?? [];
        var liste = listen.OfType<JsonObject>().FirstOrDefault(l =>
                        string.Equals((string?)l["name"], s.Liste.Trim(), StringComparison.OrdinalIgnoreCase)
                        || string.Equals((string?)l["displayName"], s.Liste.Trim(), StringComparison.OrdinalIgnoreCase))
                    ?? throw new InvalidOperationException($"Liste {s.Liste} auf der Site nicht gefunden (vorhanden: "
                        + string.Join(", ", listen.OfType<JsonObject>().Select(l => (string?)l["name"])) + ").");
        var listId = (string)liste["id"]!;
        var spalten = new JsonArray();
        foreach (var c in (JsonNode.Parse(graph.Lesen($"sites/{siteId}/lists/{listId}/columns?$select=name,displayName"))?["value"] as JsonArray ?? [])
                 .OfType<JsonObject>())
            spalten.Add(new JsonObject { ["name"] = c["name"]?.DeepClone(), ["anzeige"] = c["displayName"]?.DeepClone() });
        var felder = new List<JsonObject>();
        string? url = $"sites/{siteId}/lists/{listId}/items?$expand=fields&$top=500";
        for (var seite = 0; url is not null && seite < 100; seite++)
        {
            var antwort = JsonNode.Parse(graph.Lesen(url));
            foreach (var item in (antwort?["value"] as JsonArray ?? []).OfType<JsonObject>())
                if (item["fields"] is JsonObject f)
                    felder.Add(f);
            url = antwort?["@odata.nextLink"]?.GetValue<string>();
        }
        return (felder, spalten);
    }

    /// <summary>7b: Orders lesen, offene zaehlen; mit <paramref name="write"/> als ih_offen des Tages (Quelle Operations1).</summary>
    public async Task<JsonObject> Operations1Async(bool write, CancellationToken ct)
    {
        var o = _options.CurrentValue.Unterhalt.Operations1;
        if (string.IsNullOrWhiteSpace(o.Token))
            throw new InvalidOperationException("Shopfloor:Unterhalt:Operations1:Token fehlt (Token des technischen API-Benutzers, nur auf dem Server).");
        await _gate.WaitAsync(ct);
        try
        {
            using var http = Client(o);
            var basis = o.BaseUrl.TrimEnd('/');
            var (eintraege, seiten, gekappt) = await AlleSeitenAsync(http, o, o.OrdersPfad, ShopfloorUnterhalt.Liste(o.OffenStatus), ct);
            var (offen, archiviert, jeStatus) = ShopfloorUnterhalt.OffeneInstandhaltungen(eintraege, o);
            var tag = DateOnly.FromDateTime(DateTime.Today).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var result = new JsonObject
            {
                ["ok"] = true,
                ["zeit"] = Jetzt(),
                ["adresse"] = $"{basis}/{o.OrdersPfad.TrimStart('/')}",
                ["seiten"] = seiten,
                ["gekappt"] = gekappt,
                ["eintraege"] = eintraege.Count,
                ["offen"] = offen,
                ["offen_archiviert"] = archiviert,
                ["je_status"] = jeStatus,
                ["faellig_feld"] = o.FaelligFeld,
                ["faellig_modus"] = o.FaelligModus,
                ["faellig"] = ShopfloorUnterhalt.FaelligAufteilung(eintraege, o, DateOnly.FromDateTime(DateTime.Today), "startDate", "dueDate"),
                // nur Feldnamen des ersten Eintrags (keine Werte), um Status- und Listenfeld einzustellen
                ["felder_erster_eintrag"] = new JsonArray(eintraege.FirstOrDefault()?.Select(kv => (JsonNode)kv.Key).ToArray() ?? []),
                ["geschrieben"] = false
            };
            // Nie einen gekappten Stand schreiben: die Zahl waere zu klein.
            if (write && eintraege.Count > 0 && !gekappt)
            {
                var tage = new List<JsonObject>
                {
                    new()
                    {
                        ["day"] = tag,
                        ["werte"] = new JsonObject
                        {
                            [ShopfloorUnterhalt.Modul] = new JsonObject { ["ih_offen"] = offen, ["ih_offen_arch"] = archiviert }
                        }
                    }
                };
                result["ergebnis"] = Schreibe(tage, ShopfloorUnterhalt.QuelleOperations1, o.HandwerteUeberschreiben, out var _);
                result["geschrieben"] = true;
            }
            return result;
        }
        finally
        {
            _gate.Release();
        }
    }

    private static string Ohne(string url) => url.Split('?')[0];

    private static HttpClient Client(ShopfloorOperations1Options o)
    {
        var handler = new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(10) };
        if (!string.IsNullOrWhiteSpace(o.Proxy))
        {
            handler.Proxy = new WebProxy(o.Proxy.Trim()) { UseDefaultCredentials = true };
            handler.UseProxy = true;
        }
        var http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(60) };
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", o.Token.Trim());
        http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        if (!string.IsNullOrWhiteSpace(o.AcceptVersion))
            http.DefaultRequestHeaders.TryAddWithoutValidation("accept-version", o.AcceptVersion.Trim());
        return http;
    }

    /// <summary>
    /// Alle Seiten eines Pfads (pageIndex ab 0, pageSize aus den Optionen), bis eine Seite weniger als pageSize liefert. Gekappt, wenn
    /// MaxSeiten erreicht ist oder die API pageIndex nicht beachtet (zweite Seite beginnt mit derselben id).
    /// </summary>
    private static async Task<(List<JsonObject> Eintraege, int Seiten, bool Gekappt)> AlleSeitenAsync(HttpClient http,
        ShopfloorOperations1Options o, string pfad, IReadOnlyCollection<string> states, CancellationToken ct)
    {
        var groesse = Math.Clamp(o.PageSize, 10, 200);
        var eintraege = new List<JsonObject>();
        string? ersteId = null;
        for (var seite = 0; seite < Math.Max(1, o.MaxSeiten); seite++)
        {
            if (seite > 0 && o.PauseMs > 0)
                await Task.Delay(o.PauseMs, ct);   // Ratenlimit 100 Anfragen pro Minute
            var url = ShopfloorUnterhalt.SeitenUrl(o.BaseUrl, pfad, groesse, seite, states);
            using var resp = await http.GetAsync(url, ct);
            var text = await resp.Content.ReadAsStringAsync(ct);
            if (!resp.IsSuccessStatusCode)
                throw new HttpRequestException($"Operations1 HTTP {(int)resp.StatusCode} {resp.ReasonPhrase} bei {Ohne(url)}"
                    + (resp.StatusCode == HttpStatusCode.Unauthorized ? " (Token ungueltig oder abgelaufen)" : string.Empty));
            var neu = ShopfloorUnterhalt.Eintraege(JsonNode.Parse(text), o.ListenFeld);
            var id = neu.FirstOrDefault()?["id"]?.ToJsonString();
            if (seite > 0 && id is not null && id == ersteId)
                return (eintraege, seite, true);
            ersteId ??= id;
            eintraege.AddRange(neu);
            if (neu.Count < groesse)
                return (eintraege, seite + 1, false);
        }
        return (eintraege, Math.Max(1, o.MaxSeiten), true);
    }

    /// <summary>
    /// Wartungen (Regel Fabio 04.12.): Reports lesen, je Tag zaehlen (CH in vih_anz, CZ in vih_anz_cz), mit <paramref name="write"/> die
    /// letzten <see cref="ShopfloorOperations1Options.WartungenTageZurueck"/> Tage schreiben (Handwerte bleiben). Dazu die Summe des
    /// Vormonats und des laufenden Monats fuer den Abgleich mit Samuels Power BI.
    /// </summary>
    public async Task<JsonObject> WartungenAsync(bool write, CancellationToken ct)
    {
        var o = _options.CurrentValue.Unterhalt.Operations1;
        if (string.IsNullOrWhiteSpace(o.Token))
            throw new InvalidOperationException("Shopfloor:Unterhalt:Operations1:Token fehlt (Token des technischen API-Benutzers, nur auf dem Server).");
        await _gate.WaitAsync(ct);
        try
        {
            using var http = Client(o);
            var (reports, seiten, gekappt) = await AlleSeitenAsync(http, o, o.ReportsPfad, [], ct);
            var heute = DateOnly.FromDateTime(DateTime.Today);
            var ersterDiesMonat = new DateOnly(heute.Year, heute.Month, 1);
            JsonObject Summe(DateOnly von, DateOnly bis)
            {
                var t = ShopfloorUnterhalt.Wartungen(reports, o, von, bis);
                return new JsonObject
                {
                    ["von"] = von.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    ["bis"] = bis.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    ["ch"] = t.Sum(x => x["werte"]![ShopfloorUnterhalt.Modul]!["vih_anz"]!.GetValue<int>()),
                    ["cz"] = t.Sum(x => x["werte"]![ShopfloorUnterhalt.Modul]!["vih_anz_cz"]!.GetValue<int>())
                };
            }
            var tage = ShopfloorUnterhalt.Wartungen(reports, o, heute.AddDays(-Math.Clamp(o.WartungenTageZurueck, 0, 90)), heute);
            var result = new JsonObject
            {
                ["ok"] = true,
                ["zeit"] = Jetzt(),
                ["seiten"] = seiten,
                ["gekappt"] = gekappt,
                ["reports"] = reports.Count,
                ["vormonat"] = Summe(ersterDiesMonat.AddMonths(-1), ersterDiesMonat.AddDays(-1)),
                ["laufender_monat"] = Summe(ersterDiesMonat, heute),
                ["tage"] = new JsonArray(tage.Select(t => (JsonNode)new JsonObject
                {
                    ["day"] = t["day"]!.GetValue<string>(),
                    ["vih_anz"] = t["werte"]![ShopfloorUnterhalt.Modul]!["vih_anz"]!.DeepClone(),
                    ["vih_anz_cz"] = t["werte"]![ShopfloorUnterhalt.Modul]!["vih_anz_cz"]!.DeepClone()
                }).ToArray()),
                ["geschrieben"] = false
            };
            if (write && !gekappt && reports.Count > 0)
            {
                result["ergebnis"] = Schreibe(tage, ShopfloorUnterhalt.QuelleOperations1, o.HandwerteUeberschreiben, out var _);
                result["geschrieben"] = true;
            }
            return result;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>Wartungen (Reports) nur lesen und ohne Personendaten auswerten; schreibt nichts. Monat: ?monat=JJJJ-MM, Vorgabe Vormonat.</summary>
    public async Task<JsonObject> ReportsVorschauAsync(DateOnly monat, CancellationToken ct)
    {
        var o = _options.CurrentValue.Unterhalt.Operations1;
        if (string.IsNullOrWhiteSpace(o.Token))
            throw new InvalidOperationException("Shopfloor:Unterhalt:Operations1:Token fehlt (Token des technischen API-Benutzers, nur auf dem Server).");
        await _gate.WaitAsync(ct);
        try
        {
            using var http = Client(o);
            var (reports, seiten, gekappt) = await AlleSeitenAsync(http, o, o.ReportsPfad, [], ct);
            var a = ShopfloorUnterhalt.ReportsAuswertung(reports, o, monat);
            a["ok"] = true;
            a["zeit"] = Jetzt();
            a["seiten"] = seiten;
            a["gekappt"] = gekappt;
            a["geschrieben"] = false;
            return a;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <param name="ueberschreiben">Handwerte dieser Felder ersetzen (Freigabe Ingo 04.12.2026 fuer Operations1: „das was manuell drin
    /// ist kann ueberschrieben werden“); sonst bleiben Handwerte stehen.</param>
    private JsonArray Schreibe(List<JsonObject> tage, string quelle, bool ueberschreiben, out JsonArray uebersprungen)
    {
        var store = _stores.Store;
        var alle = new JsonArray();
        uebersprungen = [];
        foreach (var t in tage)
        {
            var day = t["day"]!.GetValue<string>();
            var (items, skipped) = ShopfloorSapMengen.BuildItems(t,
                module => store.GetDaily(module, day, day)[module]?[day] as JsonObject, ueberschreiben ? (_, _) => true : null, quelle: quelle);
            foreach (var s in skipped)
                uebersprungen.Add($"{day} {s}");
            if (items.Count > 0)
                foreach (var r in store.ApplyPush(new ShopfloorPush { Items = items }, quelle))
                    alle.Add(r?.DeepClone());
        }
        return new JsonArray(new JsonObject { ["geschrieben"] = alle, ["uebersprungen_manuell"] = uebersprungen.DeepClone() });
    }
}
