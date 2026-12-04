using System.Globalization;
using System.Text.Json.Nodes;
using ClosedXML.Excel;
using Microsoft.Extensions.Options;

namespace TrafagSalesExporter.Services.Shopfloor;

/// <summary>
/// Abwesenheiten automatisch (Regeln Fabio, von Ingo weitergegeben am 04.12.2026, Mails Abwesenheiten und Forecast): MA Schicht 1 und 2, frei / Ferien und krank der
/// Abteilungen SEH, TR5, TX und DW aus den Abwesenheitslisten PPA (je Abteilung eine Excel). Standard aus. Personendaten: gelesen
/// wird je Person ein Code pro Tag, gespeichert und ausgegeben werden nur Tagessummen je Abteilung, nie Namen oder Personalnummern.
/// Doku: docs/SHOPFLOOR_2026-10-07.md Abschnitt 36.
/// </summary>
public sealed class ShopfloorAbwesenheitOptions
{
    /// <summary>Automatisch schreiben (Zeiten in <see cref="Zeiten"/>). Die Vorschau geht auch ohne.</summary>
    public bool Enabled { get; set; }

    /// <summary>Ordner der Listen; <c>{jahr}</c> wird ersetzt (fuer 2027 kommt ein neuer Ordner).</summary>
    public string Ordner { get; set; } = @"\\trafagch.local\public\Abwesenheitslisten\PPA\{jahr}";

    /// <summary>Datei je Board-Modul; <c>{jahr}</c> wird ersetzt. Nur genau diese Namen, damit „TX-Linie Kopie“ und <c>~$</c>-Dateien nie
    /// gelesen werden.</summary>
    public Dictionary<string, string> Dateien { get; set; } = new(StringComparer.OrdinalIgnoreCase)
    {
        ["tx"] = "Abwesenheitsliste_{jahr} TX-Linie.xlsx",
        ["dw"] = "Abwesenheitsliste_{jahr}_DW_Dichtewächter.xlsx",
        ["seh"] = "Abwesenheitsliste_{jahr}_SEH.xlsx",
        ["tr5"] = "Abwesenheitsliste_{jahr}_TR5.xlsx"
    };

    /// <summary>Blatt; <c>{jj}</c> = zweistellige Jahreszahl.</summary>
    public string Blatt { get; set; } = "Januar - Dezember {jj}";

    /// <summary>Taegliche Laeufe (HH:mm, kommagetrennt).</summary>
    public string Zeiten { get; set; } = "06:40,12:40";

    /// <summary>So viele Kalendertage rueckwaerts neu schreiben; aeltere Tage bleiben nach dem Vorbefuellen, wie sie sind.</summary>
    public int TageZurueck { get; set; } = 7;

    /// <summary>Module, in die geschrieben wird (kommagetrennt); leer = alle aus <see cref="Dateien"/>. So laesst sich eine Abteilung
    /// zurueckhalten, bis ihre Zahlen geprueft sind.</summary>
    public string Module { get; set; } = string.Empty;

    public string[] ZeitenListe() => ShopfloorUnterhalt.Liste(Zeiten);
}

/// <summary>Reine Auswertung einer Liste (ohne Netz und Datei, getestet in ShopfloorAbwesenheitTests).</summary>
public static class ShopfloorAbwesenheit
{
    public const string Quelle = "Abwesenheitsliste";

    /// <summary>Tagessumme einer Abteilung. <c>Ausgeliehen</c> zaehlt je Zielabteilung, <c>Unbekannt</c> je nicht geregeltem Code.</summary>
    public sealed class Tag
    {
        public double Ma1 { get; set; }
        public double Ma2 { get; set; }
        public double Ma3 { get; set; }
        public double Frei { get; set; }
        public double Krank { get; set; }
        public SortedDictionary<string, int> Ausgeliehen { get; } = new(StringComparer.Ordinal);
        public SortedDictionary<string, int> Unbekannt { get; } = new(StringComparer.Ordinal);
    }

    /// <summary>Ergebnis einer Datei: Tagessummen je Datum, Zahl der Personenzeilen und uebersprungene Zeilen (nur Zahlen).</summary>
    public sealed record Liste(SortedDictionary<DateOnly, Tag> Tage, int Personen, int ZeilenMitRef, string Blatt);

    private static readonly HashSet<string> Ausleihe = new(StringComparer.Ordinal) { "seh", "tr5", "dw", "tx", "log", "lg1", "lg2", "unt" };

    /// <summary>
    /// Ordnet einen Code nach der Regel vom 04.12.2026 zu (Gross/Klein egal). Leer, s1, HG/HV/HN = Schicht 1; s2 = Schicht 2;
    /// 1, 1p, Ko, M, A, S = frei; 0.5 und Kv/Kn = halb frei, halb Schicht 1; Kr = krank; NA und ts zaehlen nicht; SEH/TR5/DW (auch
    /// Log, lg1/lg2, Unt) = ausgeliehen, nur Kommentar; alles andere = unbekannt (nicht gezaehlt, in der Vorschau gemeldet).
    /// </summary>
    public static void Buche(Tag t, string? code)
    {
        var c = (code ?? string.Empty).Trim().ToLowerInvariant().Replace(',', '.');
        switch (c)
        {
            case "" or "s1" or "hg" or "hv" or "hn":
                t.Ma1 += 1;
                break;
            case "s2":
                t.Ma2 += 1;
                break;
            case "s3":   // Schicht 3 Nacht (TX, Feld ma3 im Board)
                t.Ma3 += 1;
                break;
            case "1" or "1p" or "ko" or "m" or "a" or "s":
                t.Frei += 1;
                break;
            case "0.5" or "kv" or "kn":
                t.Frei += 0.5;
                t.Ma1 += 0.5;
                break;
            case "kr":
                t.Krank += 1;
                break;
            case "na" or "ts":
                break;
            default:
                if (Ausleihe.Contains(c))
                    t.Ausgeliehen[c.ToUpperInvariant()] = t.Ausgeliehen.GetValueOrDefault(c.ToUpperInvariant()) + 1;
                else
                    t.Unbekannt[c] = t.Unbekannt.GetValueOrDefault(c) + 1;
                break;
        }
    }

    /// <summary>Kommentar fuer ausgeliehene Mitarbeitende, z. B. „1 MA in SEH, 1 MA in TR5“; leer, wenn niemand ausgeliehen ist.</summary>
    public static string Kommentar(Tag t)
        => string.Join(", ", t.Ausgeliehen.Select(kv => $"{kv.Value} MA in {kv.Key}"));

    /// <summary>
    /// Liest das Jahresblatt: Zeile 1 Monatsdatum, Zeile 4 Tag, ab Zeile 10 je Person eine Zeile (Name in Spalte A) bis zur Legende
    /// („Abwesenheitsbezeichnung“). Zeilen ohne Namen (Summenzeilen) und Zeilen mit #REF! werden uebersprungen. Gezaehlt werden nur
    /// Arbeitstage laut <see cref="ShopfloorKalender"/>, nur Tage des Listenjahrs.
    /// </summary>
    public static Liste Lies(XLWorkbook wb, string blatt, int jahr)
    {
        var ws = wb.Worksheets.FirstOrDefault(w => string.Equals(w.Name.Trim(), blatt.Trim(), StringComparison.OrdinalIgnoreCase))
                 ?? throw new InvalidOperationException($"Blatt „{blatt}“ fehlt.");
        var letzteSpalte = ws.LastColumnUsed()?.ColumnNumber() ?? 0;
        var letzteZeile = ws.LastRowUsed()?.RowNumber() ?? 0;

        // Datum je Spalte aus Monat (Zeile 1) und Tag (Zeile 4)
        var datum = new Dictionary<int, DateOnly>();
        DateTime? monat = null;
        for (var s = 1; s <= letzteSpalte; s++)
        {
            var m = Wert(ws.Cell(1, s));
            if (m.IsDateTime)
                monat = m.GetDateTime();
            else if (m.IsNumber && m.GetNumber() is >= 36526 and < 73051)   // Formel mit Zahl im Datumsformat (2000 bis 2099)
                monat = DateTime.FromOADate(m.GetNumber());
            if (monat is null || Wert(ws.Cell(4, s)) is not { IsNumber: true } tz)
                continue;
            var tag = (int)tz.GetNumber();
            if (monat.Value.Year == jahr && tag >= 1 && tag <= DateTime.DaysInMonth(monat.Value.Year, monat.Value.Month))
            {
                var d = new DateOnly(monat.Value.Year, monat.Value.Month, tag);
                if (ShopfloorKalender.IstArbeitstag(d))
                    datum[s] = d;
            }
        }

        var tage = new SortedDictionary<DateOnly, Tag>();
        foreach (var d in datum.Values.Distinct())
            tage[d] = new Tag();
        int personen = 0, mitRef = 0;
        for (var z = 10; z <= letzteZeile; z++)
        {
            var name = Text(ws.Cell(z, 1));
            if (name.StartsWith("Abwesenheitsbezeichnung", StringComparison.OrdinalIgnoreCase))
                break;
            if (name.Length == 0 || name == "0")
                continue;
            if (name.Contains("#REF", StringComparison.OrdinalIgnoreCase) || datum.Keys.Any(s => IstFehler(ws.Cell(z, s))))
            {
                mitRef++;
                continue;
            }
            personen++;
            foreach (var (s, d) in datum)
                Buche(tage[d], Text(ws.Cell(z, s)));
        }
        return new Liste(tage, personen, mitRef, ws.Name);
    }

    private static XLCellValue Wert(IXLCell c) => c.HasFormula ? c.CachedValue : c.Value;

    private static bool IstFehler(IXLCell c)
        => Wert(c) is { IsError: true } || (Wert(c) is { IsText: true } t && t.GetText().Contains("#REF", StringComparison.OrdinalIgnoreCase));

    private static string Text(IXLCell c)
    {
        var v = Wert(c);
        if (v.IsBlank) return string.Empty;
        if (v.IsNumber) return v.GetNumber().ToString(CultureInfo.InvariantCulture);
        if (v.IsText) return v.GetText().Trim();
        if (v.IsError) return "#REF!";
        return v.ToString(CultureInfo.InvariantCulture).Trim();
    }

    /// <summary>Module mit Feld ma3 (Schicht 3 Nacht) im Board.</summary>
    public static readonly HashSet<string> MitMa3 = new(StringComparer.OrdinalIgnoreCase) { "tx", "dw" };

    /// <summary>Feld fuer Mitarbeitende, die aus einer anderen Linie ausgeliehen hier arbeiten (Forecast-Regel 04.12.: zaehlen als FTE
    /// in der Linie, in der die Person arbeitet).</summary>
    public const string FeldEin = "ma_ein";

    /// <summary>
    /// Werte je Modul und Tag fuer <see cref="ShopfloorSapMengen.BuildItems"/>: ma1, ma2 (ma3 bei TX und DW), frei, krank, bei
    /// Ausleihe der Kommentar in bemerkungen, und in der Ziellinie <see cref="FeldEin"/> aus <paramref name="ein"/>. Nur Tage von
    /// <paramref name="von"/> bis <paramref name="bis"/>.
    /// </summary>
    public static List<JsonObject> Werte(string modul, Liste liste, DateOnly von, DateOnly bis, IReadOnlyDictionary<DateOnly, double>? ein = null)
    {
        var aus = new List<JsonObject>();
        foreach (var (d, t) in liste.Tage)
        {
            if (d < von || d > bis)
                continue;
            var w = new JsonObject { ["ma1"] = t.Ma1, ["ma2"] = t.Ma2, ["frei"] = t.Frei, ["krank"] = t.Krank };
            if (MitMa3.Contains(modul) || t.Ma3 > 0)
                w["ma3"] = t.Ma3;
            if (t.Ausgeliehen.Count > 0)
                w["bemerkungen"] = Kommentar(t);
            if (ein is not null)
                w[FeldEin] = ein.GetValueOrDefault(d);
            aus.Add(new JsonObject
            {
                ["day"] = d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                ["werte"] = new JsonObject { [modul] = w }
            });
        }
        return aus;
    }

    /// <summary>Ausgeliehene je Ziellinie und Tag ueber alle Listen (z. B. TX-Liste „DW“ = 1 FTE in dw). Codes ohne eigene Linie im
    /// Board (Log, Unt) fallen weg.</summary>
    public static Dictionary<string, Dictionary<DateOnly, double>> Ausleihen(IEnumerable<Liste> listen, ICollection<string> module)
    {
        var aus = new Dictionary<string, Dictionary<DateOnly, double>>(StringComparer.OrdinalIgnoreCase);
        foreach (var l in listen)
            foreach (var (d, t) in l.Tage)
                foreach (var (ziel, n) in t.Ausgeliehen)
                {
                    var m = ziel.ToLowerInvariant();
                    if (!module.Contains(m))
                        continue;
                    var tag = aus.TryGetValue(m, out var x) ? x : aus[m] = [];
                    tag[d] = tag.GetValueOrDefault(d) + n;
                }
        return aus;
    }

    /// <summary>Unbekannte Codes einer Liste ueber alle Tage (nur Codes und Anzahl).</summary>
    public static JsonObject UnbekannteCodes(Liste liste)
    {
        var sum = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var t in liste.Tage.Values)
            foreach (var (k, v) in t.Unbekannt)
                sum[k] = sum.GetValueOrDefault(k) + v;
        var o = new JsonObject();
        foreach (var (k, v) in sum)
            o[k] = v;
        return o;
    }
}

/// <summary>Liest die Listen vom Share und schreibt die Tagessummen ins Board (Quelle „Abwesenheitsliste“, Handeingabe gewinnt).</summary>
public sealed class ShopfloorAbwesenheitSync : BackgroundService
{
    private readonly ShopfloorStoreProvider _stores;
    private readonly IOptionsMonitor<ShopfloorOptions> _options;
    private readonly ILogger<ShopfloorAbwesenheitSync> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private DateTime _letzterSlot = DateTime.MinValue;

    public ShopfloorAbwesenheitSync(ShopfloorStoreProvider stores, IOptionsMonitor<ShopfloorOptions> options, ILogger<ShopfloorAbwesenheitSync> logger)
    {
        _stores = stores;
        _options = options;
        _logger = logger;
    }

    public JsonObject LastResult { get; private set; } = new() { ["ok"] = false, ["meldung"] = "noch nicht gelaufen (Schalter Shopfloor:Abwesenheit:Enabled)" };

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var o = _options.CurrentValue.Abwesenheit;
                if (o.Enabled && ShopfloorSapSync.DueSlot(o.ZeitenListe(), DateTime.Now, _letzterSlot) is { } slot)
                {
                    _letzterSlot = slot;
                    LastResult = await LaufAsync(true, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                LastResult = new JsonObject { ["ok"] = false, ["zeit"] = Jetzt(), ["meldung"] = ex.GetBaseException().Message };
                _logger.LogWarning("Shopfloor: Abwesenheiten fehlgeschlagen: {Meldung}", ex.GetBaseException().Message);
            }
            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }

    /// <summary>
    /// Liest alle konfigurierten Listen. Mit <paramref name="write"/>: einmal im Jahr das ganze Jahr vorbefuellen (solange am letzten
    /// Arbeitstag des Jahres in keinem Modul ein Wert dieser Quelle steht), sonst die letzten <c>TageZurueck</c> Tage, heute und die
    /// Zukunft. Ohne <paramref name="write"/> nur Vorschau: Konto, Lesbarkeit, Personen, unbekannte Codes und Tagessummen ab
    /// <paramref name="ab"/> (10 Arbeitstage), keine Namen.
    /// </summary>
    public async Task<JsonObject> LaufAsync(bool write, CancellationToken ct, DateOnly? ab = null)
    {
        var o = _options.CurrentValue.Abwesenheit;
        await _gate.WaitAsync(ct);
        try
        {
            var heute = DateOnly.FromDateTime(DateTime.Today);
            var jahr = heute.Year;
            var ordner = o.Ordner.Replace("{jahr}", jahr.ToString(CultureInfo.InvariantCulture));
            var blatt = o.Blatt.Replace("{jj}", (jahr % 100).ToString("00", CultureInfo.InvariantCulture));
            var erlaubt = ShopfloorUnterhalt.Liste(o.Module).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var ende = new DateOnly(jahr, 12, 31);
            var letzterArbeitstag = Enumerable.Range(0, 31).Select(i => ende.AddDays(-i)).First(ShopfloorKalender.IstArbeitstag);
            var result = new JsonObject
            {
                ["ok"] = true,
                ["zeit"] = Jetzt(),
                ["konto"] = $"{Environment.UserDomainName}\\{Environment.UserName}",
                ["ordner"] = ordner,
                ["ordner_lesbar"] = Directory.Exists(ordner),
                ["geschrieben"] = false
            };
            var module = new JsonObject();
            result["module"] = module;
            await Task.Yield();
            var gelesen = new Dictionary<string, ShopfloorAbwesenheit.Liste>(StringComparer.OrdinalIgnoreCase);
            foreach (var (modul, muster) in o.Dateien)
            {
                ct.ThrowIfCancellationRequested();
                var datei = Path.Combine(ordner, muster.Replace("{jahr}", jahr.ToString(CultureInfo.InvariantCulture)));
                var info = new JsonObject { ["datei"] = Path.GetFileName(datei) };
                module[modul] = info;
                try
                {
                    ShopfloorAbwesenheit.Liste liste;
                    using (var ms = new MemoryStream())
                    {
                        // Kollegen haben die Listen offen: nur lesen und Schreibzugriff anderer zulassen
                        using (var fs = new FileStream(datei, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                            await fs.CopyToAsync(ms, ct);
                        ms.Position = 0;
                        using var wb = new XLWorkbook(ms);
                        liste = ShopfloorAbwesenheit.Lies(wb, blatt, jahr);
                    }
                    gelesen[modul] = liste;
                    info["ok"] = true;
                    info["stand_datei"] = File.GetLastWriteTime(datei).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
                    info["personen"] = liste.Personen;
                    info["zeilen_mit_ref"] = liste.ZeilenMitRef;
                    info["arbeitstage"] = liste.Tage.Count;
                    info["unbekannte_codes"] = ShopfloorAbwesenheit.UnbekannteCodes(liste);
                    var vorschauAb = ab ?? heute;
                    var vorschau = new JsonObject();
                    foreach (var (d, t) in liste.Tage.Where(kv => kv.Key >= vorschauAb).Take(10))
                        vorschau[d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)] = new JsonObject
                        {
                            ["ma1"] = t.Ma1, ["ma2"] = t.Ma2, ["ma3"] = t.Ma3, ["frei"] = t.Frei, ["krank"] = t.Krank,
                            ["kommentar"] = ShopfloorAbwesenheit.Kommentar(t)
                        };
                    info["vorschau"] = vorschau;
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    info["ok"] = false;
                    info["meldung"] = ex.GetBaseException().Message;
                    result["ok"] = false;
                }
            }

            // Ausgeliehene zaehlen als FTE in der Linie, in der sie arbeiten (Forecast-Regel 04.12.)
            var ein = ShopfloorAbwesenheit.Ausleihen(gelesen.Values, gelesen.Keys.ToList());
            foreach (var (modul, liste) in gelesen)
            {
                var info = (JsonObject)module[modul]!;
                var einModul = ein.GetValueOrDefault(modul) ?? [];
                var einVorschau = new JsonObject();
                foreach (var (d, n) in einModul.Where(kv => kv.Key >= (ab ?? heute)).OrderBy(kv => kv.Key).Take(10))
                    einVorschau[d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)] = n;
                info["ma_ein_vorschau"] = einVorschau;
                if (!write || (erlaubt.Count > 0 && !erlaubt.Contains(modul)))
                    continue;
                try
                {
                    {
                        var vorbefuellt = HatEigenenWert(modul, letzterArbeitstag);
                        var von = vorbefuellt ? heute.AddDays(-Math.Max(0, o.TageZurueck)) : new DateOnly(jahr, 1, 1);
                        info["vorbefuellen"] = !vorbefuellt;
                        info["von"] = von.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                        var (geschrieben, uebersprungen) = Schreibe(ShopfloorAbwesenheit.Werte(modul, liste, von, ende, einModul));
                        info["tage_geschrieben"] = geschrieben;
                        info["felder_hand_uebersprungen"] = uebersprungen;
                        result["geschrieben"] = true;
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    info["ok"] = false;
                    info["meldung"] = ex.GetBaseException().Message;
                    result["ok"] = false;
                }
            }
            return result;
        }
        finally
        {
            _gate.Release();
        }
    }

    private bool HatEigenenWert(string modul, DateOnly tag)
    {
        var d = tag.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var row = _stores.Store.GetDaily(modul, d, d)[modul]?[d] as JsonObject;
        return string.Equals((string?)row?["meta"]?["ma1"]?["src"], ShopfloorAbwesenheit.Quelle, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Schreibt ohne Ueberschreib-Freigabe: Handeingaben bleiben stehen (Regel: Handeingabe im Board gewinnt immer).</summary>
    private (int Tage, int Uebersprungen) Schreibe(List<JsonObject> tage)
    {
        var store = _stores.Store;
        int n = 0, skip = 0;
        foreach (var t in tage)
        {
            var day = t["day"]!.GetValue<string>();
            // eigener Kommentar von gestern, heute niemand mehr ausgeliehen: Kommentar leeren (fremde Bemerkungen bleiben)
            foreach (var (module, node) in (JsonObject)t["werte"]!)
                if (node is JsonObject w && w["bemerkungen"] is null
                    && store.GetDaily(module, day, day)[module]?[day]?["meta"]?["bemerkungen"]?["src"] is JsonValue src
                    && string.Equals(src.ToString(), ShopfloorAbwesenheit.Quelle, StringComparison.OrdinalIgnoreCase))
                    w["bemerkungen"] = string.Empty;
            var (items, skipped) = ShopfloorSapMengen.BuildItems(t,
                module => store.GetDaily(module, day, day)[module]?[day] as JsonObject, null, quelle: ShopfloorAbwesenheit.Quelle);
            skip += skipped.Count;
            if (items.Count > 0)
            {
                store.ApplyPush(new ShopfloorPush { Items = items }, ShopfloorAbwesenheit.Quelle);
                n++;
            }
        }
        return (n, skip);
    }

    private static string Jetzt() => DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
}
