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

    /// <summary>Feld mit dem Status (Punkt fuer verschachtelte Felder, z. B. state.name).</summary>
    public string StatusFeld { get; set; } = "status";

    /// <summary>Feld mit der Liste in der Antwort; leer = Antwort ist eine Liste oder das erste Feld data/items/results/orders.</summary>
    public string ListenFeld { get; set; } = string.Empty;

    public string OffenStatus { get; set; } = "not-started,in-progress,paused,problem";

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

    /// <summary>Anzahl offene Instandhaltungen und Zaehlung je Status (Gross/Klein, - und _ gleich).</summary>
    public static (int Offen, JsonObject JeStatus) OffeneInstandhaltungen(IEnumerable<JsonObject> eintraege, ShopfloorOperations1Options o)
    {
        var offen = Liste(o.OffenStatus).Select(Norm).ToHashSet(StringComparer.Ordinal);
        var je = new SortedDictionary<string, int>(StringComparer.Ordinal);
        var n = 0;
        foreach (var e in eintraege)
        {
            var s = Status(e, o.StatusFeld);
            je[s.Length == 0 ? "(leer)" : s] = je.GetValueOrDefault(s.Length == 0 ? "(leer)" : s) + 1;
            if (offen.Contains(Norm(s)))
                n++;
        }
        var obj = new JsonObject();
        foreach (var (k, v) in je)
            obj[k] = v;
        return (n, obj);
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
                if ((u.Stoerungen.Enabled || u.Operations1.Enabled)
                    && ShopfloorSapSync.DueSlot(u.ZeitenListe(), DateTime.Now, _letzterSlot) is { } slot)
                {
                    _letzterSlot = slot;
                    if (u.Stoerungen.Enabled)
                        await Lauf("stoerungen", () => StoerungenAsync(true, stoppingToken));
                    if (u.Operations1.Enabled)
                        await Lauf("operations1", () => Operations1Async(true, stoppingToken));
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
                result["ergebnis"] = Schreibe(tage, ShopfloorUnterhalt.QuelleSharePoint, out var _);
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
            var handler = new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.FromMinutes(10) };
            if (!string.IsNullOrWhiteSpace(o.Proxy))
            {
                handler.Proxy = new WebProxy(o.Proxy.Trim()) { UseDefaultCredentials = true };
                handler.UseProxy = true;
            }
            using var http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(60) };
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", o.Token.Trim());
            http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            if (!string.IsNullOrWhiteSpace(o.AcceptVersion))
                http.DefaultRequestHeaders.TryAddWithoutValidation("accept-version", o.AcceptVersion.Trim());
            var basis = o.BaseUrl.TrimEnd('/');
            string? url = $"{basis}/{o.OrdersPfad.TrimStart('/')}";
            var eintraege = new List<JsonObject>();
            var seiten = 0;
            for (; url is not null && seiten < 50; seiten++)
            {
                if (seiten > 0 && o.PauseMs > 0)
                    await Task.Delay(o.PauseMs, ct);   // Ratenlimit 100 Anfragen pro Minute
                using var resp = await http.GetAsync(url, ct);
                var text = await resp.Content.ReadAsStringAsync(ct);
                if (!resp.IsSuccessStatusCode)
                    throw new HttpRequestException($"Operations1 HTTP {(int)resp.StatusCode} {resp.ReasonPhrase} bei {Ohne(url)}"
                        + (resp.StatusCode == HttpStatusCode.Unauthorized ? " (Token ungueltig oder abgelaufen)" : string.Empty));
                var antwort = JsonNode.Parse(text);
                var neu = ShopfloorUnterhalt.Eintraege(antwort, o.ListenFeld);
                eintraege.AddRange(neu);
                var weiter = ShopfloorUnterhalt.NaechsteSeite(antwort, basis);
                url = neu.Count == 0 || weiter == url ? null : weiter;
            }
            var (offen, jeStatus) = ShopfloorUnterhalt.OffeneInstandhaltungen(eintraege, o);
            var tag = DateOnly.FromDateTime(DateTime.Today).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var result = new JsonObject
            {
                ["ok"] = true,
                ["zeit"] = Jetzt(),
                ["adresse"] = $"{basis}/{o.OrdersPfad.TrimStart('/')}",
                ["seiten"] = seiten,
                ["eintraege"] = eintraege.Count,
                ["offen"] = offen,
                ["je_status"] = jeStatus,
                // nur Feldnamen des ersten Eintrags (keine Werte), um Status- und Listenfeld einzustellen
                ["felder_erster_eintrag"] = new JsonArray(eintraege.FirstOrDefault()?.Select(kv => (JsonNode)kv.Key).ToArray() ?? []),
                ["geschrieben"] = false
            };
            if (write && eintraege.Count > 0)
            {
                var tage = new List<JsonObject>
                {
                    new() { ["day"] = tag, ["werte"] = new JsonObject { [ShopfloorUnterhalt.Modul] = new JsonObject { ["ih_offen"] = offen } } }
                };
                result["ergebnis"] = Schreibe(tage, ShopfloorUnterhalt.QuelleOperations1, out var _);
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

    private JsonArray Schreibe(List<JsonObject> tage, string quelle, out JsonArray uebersprungen)
    {
        var store = _stores.Store;
        var alle = new JsonArray();
        uebersprungen = [];
        foreach (var t in tage)
        {
            var day = t["day"]!.GetValue<string>();
            var (items, skipped) = ShopfloorSapMengen.BuildItems(t,
                module => store.GetDaily(module, day, day)[module]?[day] as JsonObject, quelle: quelle);
            foreach (var s in skipped)
                uebersprungen.Add($"{day} {s}");
            if (items.Count > 0)
                foreach (var r in store.ApplyPush(new ShopfloorPush { Items = items }, quelle))
                    alle.Add(r?.DeepClone());
        }
        return new JsonArray(new JsonObject { ["geschrieben"] = alle, ["uebersprungen_manuell"] = uebersprungen.DeepClone() });
    }
}
