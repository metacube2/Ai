using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TrafagSalesExporter.Data;

namespace TrafagSalesExporter.Services.Shopfloor;

/// <summary>
/// Operations (Shopfloor), 2026-10-07: holt, was das PPA-Shopfloor-Excel bisher von Hand bekam, aus SAP.
/// ZD05 (Fehlteile Einkauf) aus ShopZd05Set je Disponent, Plan- und Fertigungsauftraege fuer den Forecast aus
/// ShopAufSet. Beides geht ueber ShopfloorStore.ApplyPush, also dieselbe Logik wie der Excel-Import
/// (Bemerkung, Liefertermin und Code werden je Material uebernommen). Verbindung wie Logistik live und Einkauf.
/// ABAP: docs/abap/ZSHOP_ADD.abap, Transport T76K912718. Doku: docs/SHOPFLOOR_2026-10-07.md.
/// </summary>
public sealed class ShopfloorSapSync : BackgroundService
{
    public const string Zd05Set = "ShopZd05Set";
    public const string OrderSet = "ShopAufSet";

    private readonly IServiceProvider _services;
    private readonly ShopfloorStoreProvider _stores;
    private readonly IOptionsMonitor<ShopfloorOptions> _options;
    private readonly ILogger<ShopfloorSapSync> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private DateTime _lastRunSlot = DateTime.MinValue;
    private DateTime _lastZd05Slot = DateTime.MinValue;

    public ShopfloorSapSync(IServiceProvider services, ShopfloorStoreProvider stores,
        IOptionsMonitor<ShopfloorOptions> options, ILogger<ShopfloorSapSync> logger)
    {
        _services = services;
        _stores = stores;
        _options = options;
        _logger = logger;
    }

    /// <summary>Letztes Ergebnis fuer die Statusabfrage.</summary>
    public JsonObject LastResult { get; private set; } = new() { ["ok"] = false, ["meldung"] = "noch nicht gelaufen" };

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var options = _options.CurrentValue;
                var eigeneZd05 = options.Zd05SyncTimes.Any(t => !string.IsNullOrWhiteSpace(t));
                // ZD05 eigener Zeitpunkt (2026-12-01: 06:45, wie Marcos ZD05-Lauf)
                if (options.SapSyncEnabled && eigeneZd05 && DueSlot(options.Zd05SyncTimes, DateTime.Now, _lastZd05Slot) is { } dueZd05)
                {
                    _lastZd05Slot = dueZd05;
                    await RunAsync(stoppingToken, mitZd05: true, mitRest: false);
                }
                var slot = DueSlot(options.SapSyncTimes, DateTime.Now, _lastRunSlot);
                if (options.SapSyncEnabled && slot is { } due)
                {
                    _lastRunSlot = due;
                    await RunAsync(stoppingToken, mitZd05: !eigeneZd05);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Shopfloor: SAP-Abgleich fehlgeschlagen");
            }
            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }

    /// <summary>Faelliger Abgleichzeitpunkt an Werktagen, der noch nicht gelaufen ist; sonst null.</summary>
    internal static DateTime? DueSlot(IEnumerable<string> times, DateTime now, DateTime lastRun)
    {
        if (now.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
            return null;
        DateTime? due = null;
        foreach (var t in times)
        {
            if (!TimeOnly.TryParseExact(t.Trim(), "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
                continue;
            var slot = now.Date + time.ToTimeSpan();
            if (slot <= now && slot > lastRun && (due is null || slot > due))
                due = slot;
        }
        return due;
    }

    /// <summary>Ein Abgleich jetzt (auch fuer den Knopf/Endpunkt). Nur einer gleichzeitig.</summary>
    /// <param name="mitZd05">ZD05 lesen und den Tag ersetzen (Knopf: immer; Zeitplan: nur zum ZD05-Zeitpunkt).</param>
    /// <param name="mitRest">Auftraege, Mengen, Verkauf usw. lesen (false = nur ZD05).</param>
    public async Task<JsonObject> RunAsync(CancellationToken ct, bool mitZd05 = true, bool mitRest = true)
    {
        if (!await _gate.WaitAsync(0, ct))
            return new JsonObject { ["ok"] = false, ["meldung"] = "Abgleich laeuft bereits" };
        try
        {
            var options = _options.CurrentValue;
            var (client, baseUrl) = await CreateClientAsync(ct);
            using var clientScope = client;

            // ZD05 je Disponent (Punkt 12, 2026-11-27: Disponenten 001 bis 006). Ein Fehler bei einem Disponenten stoppt den
            // Abgleich nicht mehr; dann wird ZD05 aber gar nicht geschrieben, weil der Import den Tag ersetzt und fehlende
            // Positionen als erledigt zaehlen wuerde. Der Stand vom letzten vollstaendigen Lauf bleibt stehen.
            var (zd05, zd05Fehler) = mitZd05
                ? await ReadZd05Async(options.Zd05Dispo,
                    dispo => ReadAsync(client, baseUrl, Zd05Set, $"Werks eq '{options.SapPlant}' and Dispo eq '{dispo}'", ct, deutsch: true), ct)   // Kurztexte deutsch wie Marcos ZD05 (Entscheid Ingo 02.12.)
                : (new List<JsonElement>(), new List<(string Dispo, string Meldung)>());
            foreach (var (dispo, meldung) in zd05Fehler)
                _logger.LogWarning("Shopfloor: ZD05 Disponent {Dispo} nicht gelesen, ZD05 bleibt auf dem letzten Stand: {Meldung}", dispo, meldung);

            var from = DateOnly.FromDateTime(DateTime.Today);
            if (!mitRest)
            {
                // nur ZD05 (eigener Zeitpunkt 06:45, 2026-12-01)
                var nurZd05 = new ShopfloorPush();
                if (zd05Fehler.Count == 0)
                    nurZd05.Items.Add(new JsonObject { ["module"] = "zd05", ["day"] = from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), ["rows"] = Zd05Rows(zd05) });
                var r = nurZd05.Items.Count > 0 ? _stores.Store.ApplyPush(nurZd05, "SAP") : null;
                LastResult["zd05_lauf"] = new JsonObject
                {
                    ["zeit"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                    ["ok"] = zd05Fehler.Count == 0,
                    ["positionen"] = zd05.Count,
                    ["ergebnis"] = r
                };
                _logger.LogInformation("Shopfloor: ZD05-Abgleich {Zd05} Positionen, {Fehler} Disponenten mit Fehler", zd05.Count, zd05Fehler.Count);
                return LastResult;
            }
            var orders = await ReadAsync(client, baseUrl, OrderSet,
                $"Werks eq '{options.SapPlant}' and Datum eq '{from:yyyyMMdd}'", ct);
            // Sammelmail Fabio 02.12. B1: auch offene Auftraege mit Termin vor heute (ueberfaellig). Das Set nimmt Datum bis heute - 60 an
            // und liefert ab dort offene FA (ohne Endlieferung) und PA; hier nur die Tage vor heute, der Rest kommt aus dem Aufruf oben.
            var rueck = Math.Clamp(options.ForecastRueckTage, 0, 60);
            if (rueck > 0)
            {
                try
                {
                    var frueher = await ReadAsync(client, baseUrl, OrderSet,
                        $"Werks eq '{options.SapPlant}' and Datum eq '{from.AddDays(-rueck):yyyyMMdd}'", ct);
                    orders = VorHeute(frueher, from).Concat(orders).ToList();
                }
                catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
                {
                    _logger.LogWarning(ex, "Shopfloor: ueberfaellige Auftraege konnten nicht gelesen werden, Forecast ab heute.");
                }
            }
            var until = from.AddDays(Math.Clamp(options.ForecastDays, 1, 60));
            // Vorrat (Typ VR) mit naechstem Vorgang (Avo eq 'X') einmal lesen: liefert dem Forecast den „Naechsten Vorgang“ wie MD04
            // (Paket Fabio 19.11.2026) und wird unten fuer den Vorrat wiederverwendet. Ein Fehler hier stoppt den Forecast nicht.
            List<JsonElement>? vorratRows = null;
            if (options.SapVorratEnabled)
            {
                try
                {
                    vorratRows = await ReadAsync(client, baseUrl, OrderSet, ShopfloorSapVorrat.Filter(options.SapPlant, from, true), ct);
                }
                catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
                {
                    _logger.LogWarning(ex, "Shopfloor: Vorrat mit naechstem Vorgang konnte nicht gelesen werden.");
                }
            }
            var naechster = vorratRows is null ? null : ShopfloorSapVorrat.NaechsterVorgang(vorratRows);

            var push = new ShopfloorPush();
            if (mitZd05 && zd05Fehler.Count == 0)
                push.Items.Add(new JsonObject { ["module"] = "zd05", ["day"] = from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), ["rows"] = Zd05Rows(zd05) });
            push.Items.Add(new JsonObject { ["module"] = "planauftraege", ["rows"] = OrderRows(orders, until, naechster) });
            var results = _stores.Store.ApplyPush(push, "SAP");
            LastResult = new JsonObject
            {
                ["ok"] = true,
                ["zeit"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                ["zd05_positionen"] = zd05.Count,
                ["auftraege"] = orders.Count,
                ["ergebnis"] = results
            };
            if (zd05Fehler.Count > 0)
                LastResult["zd05_fehler"] = new JsonObject
                {
                    ["meldung"] = "ZD05 nicht geschrieben, letzter Stand bleibt",
                    ["disponenten"] = new JsonObject(zd05Fehler.Select(f => KeyValuePair.Create(f.Dispo, (JsonNode?)f.Meldung)))
                };
            _logger.LogInformation("Shopfloor: SAP-Abgleich {Zd05} ZD05-Positionen, {Orders} Auftraege", zd05.Count, orders.Count);
            // Mengen je Produktionstag (J5, J8, J11, DW), 2026-10-16; seit 2026-10-19 heute und die drei Tage davor
            // (Produktionstag statt Abfragetag). Ein Fehler hier stoppt ZD05 und Forecast nicht.
            if (options.SapMengenEnabled)
            {
                try
                {
                    var tage = new JsonArray();
                    foreach (var tag in ShopfloorSapMengen.SyncDays(DateOnly.FromDateTime(DateTime.Today)))
                        tage.Add(await MengenCoreAsync(client, baseUrl, tag, true, ct));
                    LastResult["mengen"] = tage;
                }
                catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
                {
                    LastResult["mengen"] = new JsonObject { ["ok"] = false, ["meldung"] = ex.GetBaseException().Message };
                    _logger.LogWarning(ex, "Shopfloor: Mengen aus SAP fehlgeschlagen.");
                }
            }
            // Verkauf J4 (erwarteter Umsatz, Gutschriften), 2026-11-02: Stand bis gestern, auf den Abfragetag geschrieben.
            if (options.SapVerkaufEnabled)
            {
                try
                {
                    LastResult["verkauf"] = await VerkaufCoreAsync(client, DateOnly.FromDateTime(DateTime.Today), true, ct);
                }
                catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
                {
                    LastResult["verkauf"] = new JsonObject { ["ok"] = false, ["meldung"] = ex.GetBaseException().Message };
                    _logger.LogWarning(ex, "Shopfloor: Verkauf aus SAP fehlgeschlagen.");
                }
            }
            // PPD-Verzug je Abteilung wie ZC22 (ShopAufSet Typ VZ), 2026-11-02: Abfragetag, Eckendtermin bis Vortag.
            if (options.SapVerzugEnabled)
            {
                try
                {
                    LastResult["verzug"] = await VerzugCoreAsync(client, baseUrl, DateOnly.FromDateTime(DateTime.Today), true, ct);
                }
                catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
                {
                    LastResult["verzug"] = new JsonObject { ["ok"] = false, ["meldung"] = ex.GetBaseException().Message };
                    _logger.LogWarning(ex, "Shopfloor: PPD-Verzug aus SAP fehlgeschlagen.");
                }
            }
            // Verkauf AE / Umsatz IST aus CO-PA (CoPaSumSet), 2026-11-10: Stand bis gestern, auf den Abfragetag geschrieben.
            if (options.SapCoPaEnabled)
            {
                try
                {
                    LastResult["copa"] = await CoPaCoreAsync(client, baseUrl, DateOnly.FromDateTime(DateTime.Today), true, ct);
                }
                catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
                {
                    LastResult["copa"] = new JsonObject { ["ok"] = false, ["meldung"] = ex.GetBaseException().Message };
                    _logger.LogWarning(ex, "Shopfloor: Verkauf CO-PA aus SAP fehlgeschlagen.");
                }
            }
            // Auftragsvorrat, offene KW, SEH-Tagesmenge wie ZC22 (ShopAufSet Typ VR), 2026-11-09: Abfragetag, alle offenen Auftraege.
            if (options.SapVorratEnabled)
            {
                try
                {
                    LastResult["vorrat"] = await VorratCoreAsync(client, baseUrl, from, true, ct, vorab: vorratRows);
                }
                catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
                {
                    LastResult["vorrat"] = new JsonObject { ["ok"] = false, ["meldung"] = ex.GetBaseException().Message };
                    _logger.LogWarning(ex, "Shopfloor: Auftragsvorrat aus SAP fehlgeschlagen.");
                }
            }
            // Welle 2 / Punkt 9 (2026-11-26): Kundenauftragstermine, FA/PA bei Kundeneinzelfertigung, Nenner je KW. Schalter aus bis P76.
            if (options.SapKdTerminEnabled)
            {
                try
                {
                    LastResult["kdtermin"] = await KdTerminCoreAsync(client, baseUrl, ct);
                }
                catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
                {
                    LastResult["kdtermin"] = new JsonObject { ["ok"] = false, ["meldung"] = ex.GetBaseException().Message };
                    _logger.LogWarning(ex, "Shopfloor: Kundenauftragstermine aus SAP fehlgeschlagen.");
                }
            }
            // Verkauf „Verrechnung bis morgen“ (ShopVerrSet), Fabio Punkt 8, 2026-12-02: Stand beim Abruf, auf den Abfragetag.
            if (options.SapVerrechnungEnabled)
            {
                try
                {
                    LastResult["verrechnung"] = await VerrechnungCoreAsync(client, baseUrl, from, true, ct);
                }
                catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
                {
                    LastResult["verrechnung"] = new JsonObject { ["ok"] = false, ["meldung"] = ex.GetBaseException().Message };
                    _logger.LogWarning(ex, "Shopfloor: Verrechnung bis morgen aus SAP fehlgeschlagen.");
                }
            }
            if (options.SapNennerEnabled)
            {
                try
                {
                    LastResult["nenner"] = await NennerCoreAsync(client, baseUrl, ct);
                }
                catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
                {
                    LastResult["nenner"] = new JsonObject { ["ok"] = false, ["meldung"] = ex.GetBaseException().Message };
                    _logger.LogWarning(ex, "Shopfloor: Nenner Materialverfuegbarkeit aus SAP fehlgeschlagen.");
                }
            }
            return LastResult;
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            LastResult = new JsonObject
            {
                ["ok"] = false,
                ["zeit"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                ["meldung"] = ex.GetBaseException().Message
            };
            throw;
        }
        finally
        {
            _gate.Release();
        }
    }

    /// <summary>
    /// Mengen fuer den Produktionstag D (J5 Logistik, J8 SEH/TR5, J11 FPY SEH, DW). Ohne <paramref name="write"/> nur Vorschau, sonst
    /// ueber ApplyPush als SAP geschrieben (manuelle Werte bleiben). Endpunkte GET/POST sap/mengen?tag=JJJJ-MM-TT.
    /// </summary>
    /// <param name="materialAusschlussProbe">Nur Vorschau: Materialausschluss statt Shopfloor:RmMaterialAusschluss ausprobieren.</param>
    public async Task<JsonObject> MengenAsync(DateOnly day, bool write, CancellationToken ct, string? materialAusschlussProbe = null)
    {
        var (client, baseUrl) = await CreateClientAsync(ct);
        using (client)
            return await MengenCoreAsync(client, baseUrl, day, write, ct, write ? null : materialAusschlussProbe);
    }

    private async Task<JsonObject> MengenCoreAsync(HttpClient client, string baseUrl, DateOnly day, bool write, CancellationToken ct,
        string? materialAusschlussProbe = null)
    {
        var plant = _options.CurrentValue.SapPlant;
        var result = await ShopfloorSapMengen.ComputeAsync(day, plant, (set, filter) => ReadAsync(client, baseUrl, set, filter, ct),
            materialAusschlussProbe ?? _options.CurrentValue.RmMaterialAusschluss);
        result["ok"] = true;
        result["geschrieben"] = false;
        if (!write)
            return result;
        var store = _stores.Store;
        var dayIso = (string)result["day"]!;
        var (items, skipped) = ShopfloorSapMengen.BuildItems(result,
            module => store.GetDaily(module, dayIso, dayIso)[module]?[dayIso] as JsonObject, store.Config.IsSapField);
        result["uebersprungen_manuell"] = skipped;
        result["ergebnis"] = items.Count == 0 ? new JsonArray() : store.ApplyPush(new ShopfloorPush { Items = items }, "SAP");
        result["geschrieben"] = true;
        _logger.LogInformation("Shopfloor: Mengen aus SAP fuer {Day} geschrieben, {Skipped} manuelle Werte behalten", dayIso, skipped.Count);
        return result;
    }

    /// <summary>
    /// Verkauf J4 fuer den Abfragetag D (Monat des Vortags). Ohne <paramref name="write"/> nur Vorschau, sonst ueber ApplyPush
    /// als SAP geschrieben (manuelle Werte bleiben). Endpunkte GET/POST sap/verkauf?tag=JJJJ-MM-TT.
    /// </summary>
    public async Task<JsonObject> VerkaufAsync(DateOnly day, bool write, CancellationToken ct)
    {
        var (client, _) = await CreateClientAsync(ct);
        using (client)
            return await VerkaufCoreAsync(client, day, write, ct);
    }

    private async Task<JsonObject> VerkaufCoreAsync(HttpClient client, DateOnly day, bool write, CancellationToken ct)
    {
        var options = _options.CurrentValue;
        var (serviceUrl, _, _) = await ResolveConnectionAsync(_services, ct);
        var root = KpiLiefertreueSync.GatewayRoot(options.KpiGatewayRoot, serviceUrl);
        var sapClient = string.IsNullOrWhiteSpace(options.KpiSapClient) ? "100" : options.KpiSapClient.Trim();
        using var response = await client.GetAsync(ShopfloorSapVerkauf.Url(root, sapClient, ShopfloorSapVerkauf.ReportMonth(day)), ct);
        var body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"SAP C_SALESANALYTICSQRY_1_CDS: HTTP {(int)response.StatusCode} {response.ReasonPhrase}" + response.StatusCode switch
            {
                System.Net.HttpStatusCode.Forbidden => " (dem technischen Benutzer fehlt die Berechtigung fuer diesen Service).",
                System.Net.HttpStatusCode.NotFound => " (Service im Gateway nicht aktiviert).",
                _ => "."
            } + KpiLiefertreueSync.SapMessage(body));
        using var document = JsonDocument.Parse(body);
        var rows = document.RootElement.TryGetProperty("d", out var d) && d.TryGetProperty("results", out var r) && r.ValueKind == JsonValueKind.Array
            ? r.EnumerateArray().Select(e => e.Clone()).ToList()
            : throw new InvalidOperationException("SAP C_SALESANALYTICSQRY_1_CDS: Antwort ohne d.results.");

        var result = ShopfloorSapVerkauf.Compute(day, rows);
        result["ok"] = true;
        result["geschrieben"] = false;
        if (!write)
            return result;
        var store = _stores.Store;
        var dayIso = (string)result["day"]!;
        var (items, skipped) = ShopfloorSapMengen.BuildItems(result,
            module => store.GetDaily(module, dayIso, dayIso)[module]?[dayIso] as JsonObject, store.Config.IsSapField);
        result["uebersprungen_manuell"] = skipped;
        result["ergebnis"] = items.Count == 0 ? new JsonArray() : store.ApplyPush(new ShopfloorPush { Items = items }, "SAP");
        result["geschrieben"] = true;
        _logger.LogInformation("Shopfloor: Verkauf aus SAP fuer {Day} (Monat {Month}) geschrieben, {Skipped} manuelle Werte behalten",
            dayIso, (string)result["monat"]!, skipped.Count);
        return result;
    }

    /// <summary>
    /// PPD-Verzug fuer den Abfragetag D (offene Auftraege mit Eckendtermin vor D, wie ZC22). Ohne <paramref name="write"/> nur Vorschau,
    /// sonst ueber ApplyPush als SAP geschrieben (manuelle Werte bleiben). Endpunkte GET/POST sap/verzug?tag=JJJJ-MM-TT.
    /// </summary>
    public async Task<JsonObject> VerzugAsync(DateOnly day, bool write, CancellationToken ct, bool ersetzen = false,
        ShopfloorLayoutFilter? layoutProbe = null)
    {
        var (client, baseUrl) = await CreateClientAsync(ct);
        using (client)
            return await VerzugCoreAsync(client, baseUrl, day, write, ct, ersetzen, write ? null : layoutProbe);
    }

    private async Task<JsonObject> VerzugCoreAsync(HttpClient client, string baseUrl, DateOnly day, bool write, CancellationToken ct,
        bool ersetzen = false, ShopfloorLayoutFilter? layoutProbe = null)
    {
        var options = _options.CurrentValue;
        var layout = layoutProbe ?? options.Zc22Layout();
        var rows = await ReadAsync(client, baseUrl, OrderSet, ShopfloorSapVerzug.Filter(options.SapPlant, day, layout.Vorgangsdaten), ct);
        var result = ShopfloorSapVerzug.Compute(day, rows, options.MaterialFilterListe(), options.VerzugAbDatum(), layout);
        result["ok"] = true;
        result["geschrieben"] = false;
        if (!write)
            return result;
        WriteStichtag(result, ersetzen);
        _logger.LogInformation("Shopfloor: PPD-Verzug aus SAP fuer {Day} geschrieben", (string)result["day"]!);
        return result;
    }

    /// <summary>
    /// Auftragsvorrat fuer den Abfragetag D (alle offenen Auftraege wie ZC22, Buckets im Cockpit). Ohne <paramref name="write"/>
    /// nur Vorschau, sonst ueber ApplyPush als SAP geschrieben (manuelle Werte bleiben). Endpunkte GET/POST sap/vorrat?tag=JJJJ-MM-TT.
    /// Seit 2026-11-13 Stichtagswerte: schon vorhandene SAP-Werte des Tages bleiben, ausser mit <paramref name="ersetzen"/>.
    /// </summary>
    public async Task<JsonObject> VorratAsync(DateOnly day, bool write, CancellationToken ct, bool ersetzen = false,
        ShopfloorLayoutFilter? layoutProbe = null)
    {
        var (client, baseUrl) = await CreateClientAsync(ct);
        using (client)
            return await VorratCoreAsync(client, baseUrl, day, write, ct, ersetzen, write ? null : layoutProbe);
    }

    private async Task<JsonObject> VorratCoreAsync(HttpClient client, string baseUrl, DateOnly day, bool write, CancellationToken ct,
        bool ersetzen = false, ShopfloorLayoutFilter? layoutProbe = null, IReadOnlyList<JsonElement>? vorab = null)
    {
        var options = _options.CurrentValue;
        var layout = layoutProbe ?? options.Zc22Layout();
        // vorab: im Abgleich schon mit Avo eq 'X' gelesen; die Zusatzfelder aendern die Summen nicht
        var rows = vorab ?? await ReadAsync(client, baseUrl, OrderSet, ShopfloorSapVorrat.Filter(options.SapPlant, day, layout.Vorgangsdaten), ct);
        var result = ShopfloorSapVorrat.Compute(day, rows, options.MaterialFilterListe(), layout);
        result["ok"] = true;
        result["geschrieben"] = false;
        if (!write)
            return result;
        WriteStichtag(result, ersetzen);
        result["auftragsliste"] = _stores.Store.SaveVorratAuftraege(day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ShopfloorSapVorrat.Auftraege(day, rows, options.MaterialFilterListe(), layout), ersetzen);
        _logger.LogInformation("Shopfloor: Auftragsvorrat aus SAP fuer {Day} geschrieben", (string)result["day"]!);
        return result;
    }

    /// <summary>
    /// Schreibt Stichtagswerte (Vorrat, Verzug) des Tages. Mail Fabio 2026-11-13: es gilt der erste erfolgreiche SAP-Lauf des Tages
    /// (Entscheid Ingo: faellt 04:00 aus, der naechste); spaetere Laeufe lassen vorhandene SAP-Werte stehen (<c>eingefroren</c>).
    /// <paramref name="ersetzen"/> (nur Endpunkt, <c>?ersetzen=1</c>) schreibt trotzdem.
    /// </summary>
    private void WriteStichtag(JsonObject result, bool ersetzen) => ShopfloorStichtag.Write(_stores.Store, result, ersetzen);

    /// <summary>Verkauf AE / Umsatz IST aus CO-PA fuer den Abfragetag (Monat des Vortags). Endpunkte GET/POST sap/copa?tag=.</summary>
    public async Task<JsonObject> CoPaAsync(DateOnly day, bool write, CancellationToken ct)
    {
        var (client, baseUrl) = await CreateClientAsync(ct);
        using (client)
            return await CoPaCoreAsync(client, baseUrl, day, write, ct);
    }

    private async Task<JsonObject> CoPaCoreAsync(HttpClient client, string baseUrl, DateOnly day, bool write, CancellationToken ct)
    {
        var rows = await ReadAsync(client, baseUrl, ShopfloorSapCoPa.Set, ShopfloorSapCoPa.Filter(ShopfloorSapCoPa.Bukrs, day, _options.CurrentValue.SapCoPaHzdat), ct);
        var result = ShopfloorSapCoPa.Compute(day, rows);
        result["ok"] = true;
        result["geschrieben"] = false;
        if (!write)
            return result;
        var store = _stores.Store;
        var dayIso = (string)result["day"]!;
        var (items, skipped) = ShopfloorSapMengen.BuildItems(result,
            module => store.GetDaily(module, dayIso, dayIso)[module]?[dayIso] as JsonObject, store.Config.IsSapField);
        result["uebersprungen_manuell"] = skipped;
        result["ergebnis"] = items.Count == 0 ? new JsonArray() : store.ApplyPush(new ShopfloorPush { Items = items }, "SAP");
        result["geschrieben"] = true;
        _logger.LogInformation("Shopfloor: Verkauf CO-PA aus SAP fuer {Day} geschrieben", dayIso);
        return result;
    }

    /// <summary>Verkauf „Verrechnung bis morgen“ (Fabio Punkt 8). Endpunkte GET (Vorschau) / POST (schreiben) sap/verrechnung.</summary>
    public async Task<JsonObject> VerrechnungAsync(bool write, CancellationToken ct)
    {
        var (client, baseUrl) = await CreateClientAsync(ct);
        using (client)
            return await VerrechnungCoreAsync(client, baseUrl, DateOnly.FromDateTime(DateTime.Today), write, ct);
    }

    private async Task<JsonObject> VerrechnungCoreAsync(HttpClient client, string baseUrl, DateOnly day, bool write, CancellationToken ct)
    {
        var rows = await ReadAsync(client, baseUrl, ShopfloorSapVerrechnung.Set, string.Empty, ct);
        var result = ShopfloorSapVerrechnung.Compute(day, rows, _options.CurrentValue.VerrechnungOhneKundenListe());
        result["ok"] = true;
        result["geschrieben"] = false;
        if (!write)
            return result;
        var store = _stores.Store;
        var dayIso = (string)result["day"]!;
        var (items, skipped) = ShopfloorSapMengen.BuildItems(result,
            module => store.GetDaily(module, dayIso, dayIso)[module]?[dayIso] as JsonObject, store.Config.IsSapField);
        result["uebersprungen_manuell"] = skipped;
        result["ergebnis"] = items.Count == 0 ? new JsonArray() : store.ApplyPush(new ShopfloorPush { Items = items }, "SAP");
        result["geschrieben"] = true;
        // Liste je Lieferung nur in der Vorschau, nicht im Status
        (result["detail"] as JsonObject)?.Remove("je_lieferung");
        _logger.LogInformation("Shopfloor: Verrechnung bis morgen aus SAP fuer {Day} geschrieben", dayIso);
        return result;
    }

    // ---------------------------------------------------------------- Welle 2 / Punkt 9 (2026-11-26)

    private async Task<JsonObject> KdTerminCoreAsync(HttpClient client, string baseUrl, CancellationToken ct)
    {
        var o = _options.CurrentValue;
        var rows = await ReadAsync(client, baseUrl, ShopfloorSapKdTermin.Set, ShopfloorSapKdTermin.Filter(o.SapPlant), ct, deutsch: true);
        var positionen = ShopfloorSapKdTermin.Parse(rows, o.PaBeskzAusschluss);
        var store = _stores.Store;
        List<(string, string, JsonObject)> eintraege;
        using (var con = store.Db.Open())
            eintraege = ShopfloorSapKdTermin.Module
                .SelectMany(m => ShopfloorDb.Query(con, "SELECT nr, data FROM records WHERE module=? AND deleted=0", m)
                    .Select(r => (m, r.Str("nr") ?? string.Empty, SfJson.ParseObject(r.Str("data")))))
                .ToList();
        var (items, geprueft, treffer) = ShopfloorSapKdTermin.Abgleich(eintraege, store.Config, positionen);
        var result = new JsonObject
        {
            ["ok"] = true, ["zeilen_sap"] = rows.Count, ["positionen_sap"] = positionen.Count,
            ["eintraege_mit_auftrag"] = geprueft, ["gefunden"] = treffer, ["geaendert"] = items.Count
        };
        if (items.Count > 0)
            result["ergebnis"] = store.ApplyPush(new ShopfloorPush { Items = new JsonArray(items.Select(i => (JsonNode?)i).ToArray()) }, "SAP");
        _logger.LogInformation("Shopfloor: Kundenauftragstermine {Treffer}/{Geprueft} gefunden, {Geaendert} Eintraege geaendert", treffer, geprueft, items.Count);
        // Rueckstands-Schnappschuss (Fabio 03.12.2026): nur zaehlen, eigener Fehlerzweig, damit der Abgleich oben nicht leidet
        if (o.SapRueckstandSnapEnabled)
        {
            try
            {
                result["schnappschuss"] = store.Db.Write(con => ShopfloorRueckstandSnap.Erfassen(con, positionen,
                    ShopfloorRueckstandSnap.DispoAusVorrat(con), DateOnly.FromDateTime(DateTime.Today), ShopfloorDb.Now()));
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                result["schnappschuss"] = new JsonObject { ["ok"] = false, ["meldung"] = ex.GetBaseException().Message };
                _logger.LogWarning(ex, "Shopfloor: Rueckstands-Schnappschuss fehlgeschlagen.");
            }
        }
        return result;
    }

    /// <summary>
    /// Nachschlagen im Formular (TVAV, Angebote) nach Kundenauftrag und Position. Drei Zustaende bleiben getrennt: Schalter aus
    /// (<c>aus</c>), SAP-Fehler (<c>fehler</c>, nichts wird geleert) und erfolgreiche leere Antwort (<c>nicht_gefunden</c>, Hinweis).
    /// </summary>
    public async Task<JsonObject> KdTerminNachschlagenAsync(string? modul, string? vbeln, string? posnr, string? id, CancellationToken ct)
    {
        var o = _options.CurrentValue;
        if (!o.SapKdTerminEnabled)
            return new JsonObject { ["status"] = "aus" };
        if (string.IsNullOrWhiteSpace(modul) || ShopfloorSapKdTermin.NormVbeln(vbeln).Length == 0 || ShopfloorSapKdTermin.NormPosnr(posnr).Length == 0)
            return new JsonObject { ["status"] = "unvollstaendig" };
        try
        {
            var (client, baseUrl) = await CreateClientAsync(ct);
            using (client)
            {
                var rows = await ReadAsync(client, baseUrl, ShopfloorSapKdTermin.Set, ShopfloorSapKdTermin.Filter(o.SapPlant, vbeln), ct, deutsch: true);
                JsonObject? aktuell = null;
                if (long.TryParse(id, out var recId))
                    using (var con = _stores.Store.Db.Open())
                        aktuell = SfJson.ParseObject(ShopfloorDb.QueryOne(con, "SELECT data FROM records WHERE id=?", recId)?.Str("data"));
                return ShopfloorSapKdTermin.Nachschlagen(modul.Trim(), vbeln!, posnr!, ShopfloorSapKdTermin.Parse(rows, o.PaBeskzAusschluss), aktuell);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Shopfloor: Nachschlagen Kundenauftrag fehlgeschlagen.");
            return new JsonObject { ["status"] = "fehler", ["meldung"] = ex.GetBaseException().Message };
        }
    }

    private async Task<JsonObject> NennerCoreAsync(HttpClient client, string baseUrl, CancellationToken ct)
    {
        var o = _options.CurrentValue;
        var store = _stores.Store;
        HashSet<string> vorhanden;
        using (var con = store.Db.Open())
            vorhanden = ShopfloorZd05.WeeksWithSapNenner(con);
        var wochen = ShopfloorSapKdTermin.NennerWochen(DateOnly.FromDateTime(DateTime.Today), vorhanden);
        var geschrieben = new JsonArray();
        foreach (var montag in wochen)
        {
            var rows = await ReadAsync(client, baseUrl, ShopfloorSapKdTermin.NennerSet,
                ShopfloorSapKdTermin.NennerFilter(o.SapPlant, montag, montag.AddDays(5)), ct);
            if (ShopfloorSapKdTermin.NennerAnzahl(rows) is not { } anzahl) continue;
            var kw = ShopfloorZd05.KwKey(montag.ToDateTime(TimeOnly.MinValue));
            if (store.Db.Write(con => ShopfloorZd05.SaveWeekSap(con, kw, anzahl)))
                geschrieben.Add(new JsonObject { ["kw"] = kw, ["nenner"] = anzahl });
        }
        return new JsonObject { ["ok"] = true, ["abgefragt"] = wochen.Count, ["geschrieben"] = geschrieben };
    }

    /// <summary>Vorschau Nenner der KW von <paramref name="day"/> (Mo bis Sa), schreibt nichts; funktioniert auch bei ausgeschaltetem Schalter.</summary>
    public async Task<JsonObject> NennerVorschauAsync(DateOnly day, CancellationToken ct)
    {
        var montag = day.AddDays(-(((int)day.DayOfWeek + 6) % 7));
        var (client, baseUrl) = await CreateClientAsync(ct);
        using (client)
        {
            var rows = await ReadAsync(client, baseUrl, ShopfloorSapKdTermin.NennerSet,
                ShopfloorSapKdTermin.NennerFilter(_options.CurrentValue.SapPlant, montag, montag.AddDays(5)), ct);
            return new JsonObject
            {
                ["ok"] = true, ["kw"] = ShopfloorZd05.KwKey(montag.ToDateTime(TimeOnly.MinValue)),
                ["von"] = montag.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                ["bis"] = montag.AddDays(5).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                ["nenner"] = ShopfloorSapKdTermin.NennerAnzahl(rows)
            };
        }
    }

    private async Task<(HttpClient Client, string BaseUrl)> CreateClientAsync(CancellationToken ct)
    {
        var (baseUrl, user, password) = await ResolveConnectionAsync(_services, ct);
        // ZD05 rechnet je Disponent rund 15 bis 20 s (T76, 2026-10-07); deshalb grosszuegiges Zeitlimit.
        var client = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{user}:{password}")));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return (client, baseUrl);
    }

    /// <summary>
    /// ZD05 je Disponent lesen (leer und doppelt uebersprungen). Fehler werden je Disponent gesammelt statt geworfen, damit der
    /// uebrige Abgleich weiterlaeuft; ein Abbruch ueber <paramref name="ct"/> bleibt ein Abbruch.
    /// </summary>
    internal static async Task<(List<JsonElement> Rows, List<(string Dispo, string Meldung)> Fehler)> ReadZd05Async(
        IEnumerable<string> dispos, Func<string, Task<List<JsonElement>>> read, CancellationToken ct)
    {
        var rows = new List<JsonElement>();
        var fehler = new List<(string Dispo, string Meldung)>();
        foreach (var dispo in dispos.Where(d => !string.IsNullOrWhiteSpace(d)).Select(d => d.Trim()).Distinct(StringComparer.Ordinal))
        {
            try
            {
                rows.AddRange(await read(dispo));
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
            {
                fehler.Add((dispo, ex.GetBaseException().Message));
            }
        }
        return (rows, fehler);
    }

    /// <summary>ShopZd05Set -> Zeilen wie der ZD05-Excel-Import (Feldnamen aus zd05.py AUTO).</summary>
    internal static JsonArray Zd05Rows(IEnumerable<JsonElement> rows)
    {
        var result = new JsonArray();
        foreach (var x in rows)
        {
            var material = Material(Text(x, "Matnr"));
            if (material.Length == 0) continue;
            result.Add(new JsonObject
            {
                ["material"] = material,
                ["text"] = Text(x, "Maktx"),
                ["unterdeck"] = IsoDate(Text(x, "Udek")),
                ["dmk"] = Text(x, "Dismm"),
                ["lzcode"] = Text(x, "Lzcode"),
                ["verbr_wbz"] = Int(x, "VerbrWbz"),
                ["opt_sibe"] = Int(x, "SibeOpt"),
                ["akt_sibe"] = Int(x, "SibeAkt"),
                ["ant_plan"] = Int(x, "AntPlan")
            });
        }
        return result;
    }

    /// <summary>ShopAufSet -> Planauftraege fuer den Forecast (Abteilung ueber den Disponenten, forecast.py).</summary>
    internal static JsonArray OrderRows(IEnumerable<JsonElement> rows, DateOnly until, IReadOnlyDictionary<string, string>? naechsterVorgang = null)
    {
        var result = new JsonArray();
        foreach (var x in rows)
        {
            var day = IsoDate(Text(x, "Datum"));
            if (day.Length == 0 || string.CompareOrdinal(day, until.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)) > 0)
                continue;
            var auftrag = Text(x, "Aufnr").TrimStart('0');
            var o = new JsonObject
            {
                ["day"] = day,
                ["auftrag"] = auftrag,
                ["material"] = Material(Text(x, "Matnr")),
                ["menge"] = Int(x, "Menge"),
                ["disponent"] = Text(x, "Dispo"),
                ["arbeitsplatz"] = string.Empty
            };
            // Typ PA (Planauftrag) oder FE (Fertigungsauftrag): das Board blendet abgeschlossene FE (ohne naechsten Vorgang) aus (Fabio 02.12.)
            var typ = Text(x, "Typ");
            if (typ.Length > 0)
                o["typ"] = typ;
            // nur Fertigungsauftraege (Typ FE); Planauftraege bleiben ohne Wert wie in der MD04
            if (naechsterVorgang is not null && Text(x, "Typ") != "PA" && naechsterVorgang.TryGetValue(auftrag, out var nv))
                o["naechster_vorgang"] = nv;
            result.Add(o);
        }
        return result;
    }

    private static string Material(string matnr)
    {
        var m = matnr.Trim();
        return m.All(char.IsDigit) ? m.TrimStart('0') : m;
    }

    /// <summary>Zeilen von ShopAufSet mit Termin vor <paramref name="heute"/> (Sammelmail Fabio 02.12. B1).</summary>
    internal static IEnumerable<JsonElement> VorHeute(IEnumerable<JsonElement> rows, DateOnly heute)
    {
        var h = heute.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return rows.Where(x => IsoDate(Text(x, "Datum")) is { Length: > 0 } d && string.CompareOrdinal(d, h) < 0);
    }

    internal static string IsoDate(string yyyymmdd)
        => yyyymmdd.Length == 8 && yyyymmdd != "00000000" &&
           DateOnly.TryParseExact(yyyymmdd, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)
            ? d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : string.Empty;

    private static string Text(JsonElement x, string name)
        => x.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()?.Trim() ?? string.Empty : string.Empty;

    private static int Int(JsonElement x, string name)
        => x.TryGetProperty(name, out var v)
            ? v.ValueKind switch
            {
                JsonValueKind.Number when v.TryGetInt32(out var i) => i,
                JsonValueKind.String when int.TryParse(v.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var s) => s,
                _ => 0
            }
            : 0;

    /// <param name="deutsch">sap-language=DE mitschicken (Einheiten ST statt PC, LEARNINGS 13.11.); fuer die neuen Sets ab 26.11.</param>
    private static async Task<List<JsonElement>> ReadAsync(HttpClient client, string baseUrl, string set, string filter, CancellationToken ct, bool deutsch = false)
    {
        const int pageSize = 5000;
        var rows = new List<JsonElement>();
        for (var page = 0; page < 10; page++)
        {
            var url = $"{baseUrl.TrimEnd('/')}/{set}?$format=json&$top={pageSize}&$skip={page * pageSize}"
                      + (filter.Length > 0 ? $"&$filter={Uri.EscapeDataString(filter)}" : string.Empty)
                      + (deutsch ? "&sap-language=DE" : string.Empty);
            using var response = await client.GetAsync(url, ct);
            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException($"SAP OData {set} fehlgeschlagen ({(int)response.StatusCode} {response.ReasonPhrase})" +
                    (response.StatusCode == System.Net.HttpStatusCode.NotFound ? NotFoundHint(set) : "."));
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
            var pageRows = document.RootElement.TryGetProperty("d", out var d) && d.TryGetProperty("results", out var r) && r.ValueKind == JsonValueKind.Array
                ? r.EnumerateArray().Select(e => e.Clone()).ToList()
                : [];
            rows.AddRange(pageRows);
            if (pageRows.Count < pageSize)
                return rows;
        }
        throw new InvalidOperationException($"{set} lieferte zu viele Seiten; Abbruch.");
    }

    /// <summary>
    /// Hinweis bei HTTP 404: nennt den Transportauftrag, der das abgefragte Set anlegt, und die zweite uebliche Ursache
    /// (Gateway-Cache nach dem Import nicht geleert). Bis 2026-11-10 stand hier fuer jedes Set der Hinweis auf
    /// ShopRm/ShopProd (T76K912740 + T76K912738), auch wenn z. B. CoPaSumSet (T76K912866) fehlte.
    /// Auftraege laut docs/SHOPFLOOR_2026-10-07.md, saptasks/shopfloor_sap/NOTES.md und lastchange.md. Die Auftraege fuer
    /// ShopAufSet Typ VZ/VR (T76K912797, T76K912860) aendern nur die Datenmethode und koennen keinen 404 ausloesen;
    /// ein unbekanntes Set bekommt keinen Auftrag genannt.
    /// </summary>
    internal static string NotFoundHint(string set)
    {
        var transport = set switch
        {
            ShopfloorSapMengen.RmSet or ShopfloorSapMengen.ProdSet => "T76K912740 + T76K912738",
            ShopfloorSapCoPa.Set => "T76K912866",
            Zd05Set or OrderSet => "T76K912718",
            ShopfloorSapKdTermin.Set or ShopfloorSapKdTermin.NennerSet => ShopfloorSapKdTermin.Transport,
            ShopfloorSapVerrechnung.Set => ShopfloorSapVerrechnung.Transport,
            _ => null
        };
        return transport is null
            ? ", Set im SAP-Gateway nicht gefunden: Transport fehlt im Zielsystem oder Gateway-Cache nach dem Import nicht geleert (/IWBEP, /IWFND)."
            : $", Set im SAP-Gateway nicht gefunden: Transport {transport} fehlt im Zielsystem oder Gateway-Cache nach dem Import nicht geleert (/IWBEP, /IWFND).";
    }

    /// <summary>Gleiche Verbindung wie Logistik live und Einkauf (Sets im Service ZPOWERBI_EINKAUF_SRV); auch fuer Operations KPI.</summary>
    internal static async Task<(string Url, string User, string Password)> ResolveConnectionAsync(IServiceProvider services, CancellationToken ct)
    {
        // Erst hier aufgeloest: Hosts ohne Cockpit-Datenbank (Tests) brauchen den Abgleich nicht.
        var factory = services.GetService<IDbContextFactory<AppDbContext>>()
            ?? throw new InvalidOperationException("Cockpit-Datenbank nicht verfuegbar.");
        await using var db = await factory.CreateDbContextAsync(ct);
        var sap = await db.SourceSystemDefinitions.AsNoTracking().FirstOrDefaultAsync(x => x.Code == "SAP", ct)
            ?? throw new InvalidOperationException("SAP Quelle fehlt.");
        var site = await db.Sites.AsNoTracking().FirstOrDefaultAsync(x => x.TSC == PurchasingDataSourcePageService.PurchasingTsc, ct)
            ?? throw new InvalidOperationException("Einkauf SAP Site fehlt.");
        var url = string.IsNullOrWhiteSpace(site.SapServiceUrl) ? sap.CentralServiceUrl : site.SapServiceUrl;
        var user = string.IsNullOrWhiteSpace(site.UsernameOverride) ? sap.CentralUsername : site.UsernameOverride;
        var password = string.IsNullOrWhiteSpace(site.PasswordOverride) ? sap.CentralPassword : site.PasswordOverride;
        if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("SAP URL oder Zugangsdaten fehlen.");
        return (url, user, password);
    }
}
