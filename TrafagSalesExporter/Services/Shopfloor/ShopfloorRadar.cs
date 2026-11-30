using System.Globalization;
using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;

namespace TrafagSalesExporter.Services.Shopfloor;

/// <summary>
/// Radar Kundenverfuegbarkeit: Verzug durch Einkauf und GFS je Sparte (Paket Fabio 24.11.2026, Punkt 5, Vorlage Marco Widmer).
/// <list type="bullet">
/// <item>Prod. Menge YTD = Summe der Tagesproduktion (<c>daily.prod</c>) vom 01.01. bis zum Vortag des Stichtags. Marcos Excel-Spalte
/// „Produzierte Jahresmenge kumuliert“ am Vortag ist dieselbe Summe (am 29.10.2026 nachgerechnet: alle vier Sparten = Zeile 28.10.).</item>
/// <item>Verzug Einkauf / GFS YTD = Summe „Menge im Rueckstand“ der RS-Zeilen mit Eintragsdatum im Jahr bis zum Stichtag, mit Ursache
/// „Einkauf“ bzw. „GFS DE“ in „Verursacher / beteiligt“; abgeschlossene Zeilen zaehlen mit.</item>
/// <item>% = (Einkauf + GFS) ÷ Prod. Menge YTD; eine Zeile mit beiden Ursachen steht in beiden Spalten, zaehlt im Total aber nur einmal.</item>
/// </list>
/// </summary>
public static class ShopfloorRadar
{
    public static readonly (string Sparte, string Label, string Prod, string Rs)[] Sparten =
    [
        ("seh", "Sensoren (SEH)", "seh", "rs_seh"),
        ("tr5", "TR5", "tr5", "rs_tr5"),
        ("tx", "TX", "tx", "rs_tx"),
        ("dw", "DW", "dw", "rs_dw")
    ];

    public const string Einkauf = "Einkauf";
    public const string Gfs = "GFS DE";

    /// <summary>
    /// Ziel (Fabio 27.11.2026 Punkt 20): % unter <c>ziele.radar_verzug_pct</c> (Standard 0,6) ist im Ziel, ab dem Wert nicht.
    /// Jede Zeile traegt <c>im_ziel</c> (null ohne Prod. Menge), der Kopf <c>ziel_pct</c>.
    /// </summary>
    public static JsonObject Compute(SqliteConnection con, string stichtag, ShopfloorZiele.Werte? ziele = null)
    {
        ziele ??= ShopfloorZiele.Standard;
        var tag = ShopfloorZd05.ParseDay(stichtag);
        var jan1 = $"{tag.Year}-01-01";
        var vortag = tag.AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var rows = new JsonArray();
        double tProd = 0, tEk = 0, tGfs = 0, tVz = 0;
        int tZeilen = 0, tBeide = 0;
        foreach (var (sparte, label, prodModule, rsModule) in Sparten)
        {
            double prod = 0;
            var tage = 0;
            foreach (var r in ShopfloorDb.Query(con, "SELECT data FROM daily WHERE module=? AND day>=? AND day<=?", prodModule, jan1, vortag))
            {
                var p = SfJson.AsDouble(SfJson.Get(SfJson.ParseObject(r.Str("data")), "prod"));
                if (p is null) continue;
                prod += p.Value;
                tage++;
            }
            var (ek, gfs, verzug, zeilen, beide) = Verzug(
                ShopfloorDb.Query(con, "SELECT data FROM records WHERE module=? AND deleted=0", rsModule)
                    .Select(r => SfJson.ParseObject(r.Str("data"))),
                jan1, stichtag);
            rows.Add(Row(sparte, label, prod, ek, gfs, verzug, zeilen, beide, tage));
            tProd += prod; tEk += ek; tGfs += gfs; tVz += verzug; tZeilen += zeilen; tBeide += beide;
        }
        rows.Add(Row("total", "Total", tProd, tEk, tGfs, tVz, tZeilen, tBeide, null));
        foreach (var row in rows.OfType<JsonObject>())
            row["im_ziel"] = ShopfloorZiele.RadarImZiel(SfJson.AsDouble(row["prozent"]), ziele);
        var stand = ShopfloorDb.QueryOne(con,
            "SELECT max(updated_at) u FROM records WHERE module IN ('rs_seh','rs_tr5','rs_tx','rs_dw') AND deleted=0")?.Str("u");
        return new JsonObject
        {
            ["stichtag"] = stichtag,
            ["prod_bis"] = vortag,
            ["rs_stand"] = stand,
            ["ziel_pct"] = ziele.RadarVerzugPct,
            ["rows"] = rows
        };
    }

    // ------------------------------------------------------------ Radar je Stichtag festhalten (Fabio/Marco 27.11.2026 Punkt 13)
    // Werden RS-Zeilen nachtraeglich umgeteilt, korrigiert oder geloescht, aendern sich die YTD-Zahlen rueckwirkend. Darum wird der
    // Radar je Stichtag als Ganzes gespeichert (Tabelle radar_stichtag) und der Verlauf aus diesen Werten gezeigt; „heute“ rechnet live.

    /// <summary>Stunde, ab der am Monatsletzten automatisch festgehalten wird (Ortszeit Server).</summary>
    public const int MonatsendeAbStunde = 18;

    /// <summary>
    /// Radar fuer <paramref name="stichtag"/> rechnen und speichern. Ein bestehender Stand desselben Stichtags wird nur ersetzt, wenn
    /// <paramref name="ueberschreiben"/> gesetzt ist (Knopf); der automatische Monatsabschluss ueberschreibt nie.
    /// <c>art</c>: „monatsende“ (automatisch am Tag), „nachgeholt“ (automatisch spaeter, z. B. Server war aus) oder „manuell“.
    /// </summary>
    public static JsonObject? Festhalten(SqliteConnection con, string stichtag, string user, string art, ShopfloorZiele.Werte? ziele = null,
        bool ueberschreiben = false)
    {
        var vorhanden = ShopfloorDb.QueryOne(con, "SELECT stichtag FROM radar_stichtag WHERE stichtag=?", stichtag) is not null;
        if (vorhanden && !ueberschreiben) return null;
        var r = Compute(con, stichtag, ziele);
        ShopfloorDb.Exec(con, "INSERT OR REPLACE INTO radar_stichtag(stichtag,data,created_at,created_by,art) VALUES(?,?,?,?,?)",
            stichtag, SfJson.Dump(r), ShopfloorDb.Now(), user, art);
        return r;
    }

    /// <summary>Monatsletzter des Monats von <paramref name="d"/>.</summary>
    public static DateTime Monatsletzter(DateTime d) => new DateTime(d.Year, d.Month, 1).AddMonths(1).AddDays(-1);

    /// <summary>
    /// Automatischer Monatsabschluss: am Monatsletzten ab <see cref="MonatsendeAbStunde"/> Uhr den Stand dieses Tages festhalten; fehlt der
    /// Stand des Vormonats (Server war aus), wird er beim naechsten Mal nachgeholt (art „nachgeholt“, Zahlen dann Stand Nachholzeitpunkt).
    /// Liefert die neu festgehaltenen Stichtage.
    /// </summary>
    public static List<string> MonatsendeFaellig(SqliteConnection con, DateTime jetzt, ShopfloorZiele.Werte? ziele = null)
    {
        var neu = new List<string>();
        var heute = jetzt.Date;
        var vormonat = Monatsletzter(heute.AddDays(-heute.Day));   // letzter Tag des Vormonats
        // nur nachholen, wenn die Reihe schon VOR dem Vormonat begonnen hat (keine kuenstliche Vergangenheit mit heutigen Zahlen)
        var gibtStaende = ShopfloorDb.QueryOne(con, "SELECT count(*) n FROM radar_stichtag WHERE stichtag < ?", Tag(vormonat))?.Long("n") > 0;
        if (gibtStaende && Festhalten(con, Tag(vormonat), "Shop-Floor", "nachgeholt", ziele) is not null)
            neu.Add(Tag(vormonat));
        if (heute == Monatsletzter(heute) && jetzt.Hour >= MonatsendeAbStunde
            && Festhalten(con, Tag(heute), "Shop-Floor", "monatsende", ziele) is not null)
            neu.Add(Tag(heute));
        return neu;
    }

    /// <summary>Gespeicherte Staende, aeltester zuerst (Kopf und Zeilen wie <see cref="Compute"/>, dazu Zeitpunkt, Benutzer, Art).</summary>
    public static JsonArray Verlauf(SqliteConnection con)
    {
        var arr = new JsonArray();
        foreach (var r in ShopfloorDb.Query(con, "SELECT * FROM radar_stichtag ORDER BY stichtag"))
        {
            var d = SfJson.ParseObject(r.Str("data"));
            d["festgehalten_am"] = r.Str("created_at");
            d["festgehalten_von"] = r.Str("created_by");
            d["art"] = r.Str("art");
            arr.Add(d);
        }
        return arr;
    }

    private static string Tag(DateTime d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>Summen der RS-Zeilen mit Eintragsdatum <paramref name="von"/> bis <paramref name="bis"/> (je einschliesslich).</summary>
    public static (double Einkauf, double Gfs, double Verzug, int Zeilen, int Beide) Verzug(IEnumerable<JsonObject> records, string von, string bis)
    {
        double ek = 0, gfs = 0, verzug = 0;
        int zeilen = 0, beide = 0;
        foreach (var d in records)
        {
            var datum = SfJson.PyStr(SfJson.Get(d, "datum"));
            if (datum.Length < 10) continue;
            datum = datum[..10];
            if (string.CompareOrdinal(datum, von) < 0 || string.CompareOrdinal(datum, bis) > 0) continue;
            var v = Verursacher(SfJson.Get(d, "verursacher"));
            var isEk = v.Contains(Einkauf);
            var isGfs = v.Contains(Gfs);
            if (!isEk && !isGfs) continue;
            var menge = SfJson.AsDouble(SfJson.Get(d, "menge_rs")) ?? 0;
            if (isEk) ek += menge;
            if (isGfs) gfs += menge;
            if (isEk && isGfs) beide++;
            verzug += menge;
            zeilen++;
        }
        return (ek, gfs, verzug, zeilen, beide);
    }

    private static HashSet<string> Verursacher(JsonNode? n)
    {
        var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (n is JsonArray a)
            foreach (var x in a)
                set.Add(SfJson.PyStr(x).Trim());
        else if (n is not null)
            foreach (var s in SfJson.PyStr(n).Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                set.Add(s);
        return set;
    }

    private static JsonObject Row(string key, string label, double prod, double ek, double gfs, double verzug, int zeilen, int beide, int? tage)
        => new()
        {
            ["key"] = key,
            ["label"] = label,
            ["prod_ytd"] = prod,
            ["prod_tage"] = tage,
            ["verzug_einkauf"] = ek,
            ["verzug_gfs"] = gfs,
            ["verzug_total"] = verzug,
            ["zeilen"] = zeilen,
            ["zeilen_beide"] = beide,
            ["prozent"] = prod > 0 ? Math.Round(verzug / prod * 100, 2) : null
        };
}
