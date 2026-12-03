using System.Globalization;
using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;

namespace TrafagSalesExporter.Services.Shopfloor;

/// <summary>
/// Rueckstands-Schnappschuss (Entscheide Fabio 03.12.2026, Anhang Entscheide_Rueckstand_Schnappschuss_2026-12-03.txt): je offener
/// Kundenauftragsposition aus <c>ShopKdTerminSet</c> (Werksabruf im SAP-Lauf) wird der erste gesehene bestaetigte Termin gemerkt, also das
/// spaeteste VBEP-EDATU mit BMENG &gt; 0, dazu die Summe der bestaetigten Menge. Jede spaetere Abweichung wird als Ereignis mit der Differenz in
/// Tagen gespeichert, auch um einen Tag (Entscheid 3). Gezaehlt wird fuer TR5, TX und DW (Entscheid 4), gespeichert werden alle Positionen.
/// Es wird nichts in den Rueckstandslisten angelegt und keine Mail ausgeloest; Verschiebungen vor dem Starttag werden nicht nachgeholt
/// (Entscheid 2). Schalter <c>Shopfloor:SapRueckstandSnapEnabled</c>.
/// <para>Linie: Disponent aus dem Set (Eigenschaft <c>Dispo</c>, sobald SAP sie liefert), sonst Uebergang ueber den Disponenten der
/// Auftragsliste des Vorrats (gleiches Material), zugeordnet wie beim Verzug (<see cref="ShopfloorSapVerzug.Abteilung"/>).</para>
/// </summary>
public static class ShopfloorRueckstandSnap
{
    public static readonly string[] Linien = ["TR5", "TX", "DW"];

    /// <summary>Schutz: liefert SAP weniger als diesen Anteil der bisher offenen Positionen, wird keine Position als weg markiert.</summary>
    public const double SchutzAnteil = 0.5;

    private sealed record Zeile(string Matnr, string Dispo, string Linie, string ErstLiefer, string AktLiefer, long AktBmeng, bool Offen);

    /// <summary>Material -> Disponent aus der juengsten gespeicherten Auftragsliste des Vorrats (Uebergang, bis das Set den Disponenten liefert).</summary>
    public static Dictionary<string, string> DispoAusVorrat(SqliteConnection con)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        var r = ShopfloorDb.QueryOne(con, "SELECT data FROM vorrat_auftraege ORDER BY day DESC LIMIT 1");
        if (JsonNode.Parse(r?.Str("data") ?? "[]") is not JsonArray arr)
            return map;
        foreach (var n in arr)
        {
            if (n is not JsonObject o) continue;
            var m = SfJson.Str(SfJson.Get(o, "material")).Trim();
            var d = SfJson.Str(SfJson.Get(o, "disponent")).Trim();
            if (m.Length > 0 && d.Length > 0)
                map.TryAdd(m, d);
        }
        return map;
    }

    /// <summary>Linie zum Disponenten wie beim Verzug (SEH S*, TR5 EK*, TX EL*, DW D*); unbekannt -> leer.</summary>
    public static string Linie(string dispo) => dispo.Length == 0 ? string.Empty : ShopfloorSapVerzug.Abteilung(dispo) ?? string.Empty;

    /// <summary>
    /// Einen Lauf erfassen. Neue Positionen merken den aktuellen bestaetigten Termin als ersten; eine bisher unbestaetigte Position merkt ihn
    /// beim ersten bestaetigten Termin. Abweichungen gegen den letzten Stand werden Ereignisse: <c>spaeter</c>, <c>frueher</c>, <c>menge</c>
    /// (gleicher Termin, andere bestaetigte Menge), <c>unbestaetigt</c> (keine bestaetigte Einteilung mehr). Positionen, die SAP nicht mehr
    /// liefert, gelten als weg (geliefert oder ohne offenen Bedarf), ausser der Schutz greift.
    /// </summary>
    public static JsonObject Erfassen(SqliteConnection con, IReadOnlyDictionary<(string Vbeln, string Posnr), ShopfloorSapKdTermin.Position> positionen,
        IReadOnlyDictionary<string, string> dispoAusVorrat, DateOnly heute, string ts)
    {
        var tag = Iso(heute);
        var bestand = new Dictionary<(string, string), Zeile>();
        foreach (var r in ShopfloorDb.Query(con, "SELECT * FROM rs_snap"))
            bestand[(r.Str("vbeln") ?? string.Empty, r.Str("posnr") ?? string.Empty)] = new Zeile(r.Str("matnr") ?? string.Empty,
                r.Str("dispo") ?? string.Empty, r.Str("linie") ?? string.Empty, r.Str("erst_liefer") ?? string.Empty,
                r.Str("akt_liefer") ?? string.Empty, r.Long("akt_bmeng"), r.Long("offen") != 0);
        var bisherOffen = bestand.Values.Count(z => z.Offen);

        int neu = 0, erstBestaetigt = 0, ereignisse = 0, weg = 0;
        foreach (var (key, p) in positionen)
        {
            bestand.TryGetValue(key, out var alt);
            var dispo = p.Dispo.Length > 0 ? p.Dispo
                : dispoAusVorrat.TryGetValue(p.Matnr, out var dv) ? dv
                : alt?.Dispo ?? string.Empty;
            var linie = Linie(dispo);
            if (alt is null)
            {
                ShopfloorDb.Exec(con, """
                    INSERT INTO rs_snap(vbeln,posnr,matnr,dispo,linie,erst_liefer,erst_bmeng,erst_tag,akt_liefer,akt_bmeng,erfasst_ts,zuletzt_ts,offen,weg_ts)
                    VALUES(?,?,?,?,?,?,?,?,?,?,?,?,1,NULL)
                    """, key.Vbeln, key.Posnr, p.Matnr, dispo, linie, Leer(p.Liefer), p.Liefer.Length > 0 ? p.Bmeng : null,
                    p.Liefer.Length > 0 ? tag : null, Leer(p.Liefer), p.Bmeng, ts, ts);
                neu++;
                continue;
            }

            if (alt.ErstLiefer.Length == 0 && p.Liefer.Length > 0)
            {
                // Erster bestaetigter Termin dieser Position: gemerkt, kein Ereignis
                ShopfloorDb.Exec(con, "UPDATE rs_snap SET erst_liefer=?, erst_bmeng=?, erst_tag=? WHERE vbeln=? AND posnr=?",
                    p.Liefer, p.Bmeng, tag, key.Vbeln, key.Posnr);
                erstBestaetigt++;
            }
            else if (alt.ErstLiefer.Length > 0 && (alt.AktLiefer != p.Liefer || alt.AktBmeng != p.Bmeng))
            {
                var art = p.Liefer.Length == 0 ? "unbestaetigt"
                    : alt.AktLiefer.Length == 0 ? (string.CompareOrdinal(p.Liefer, alt.ErstLiefer) > 0 ? "spaeter" : p.Liefer == alt.ErstLiefer ? "menge" : "frueher")
                    : string.CompareOrdinal(p.Liefer, alt.AktLiefer) > 0 ? "spaeter"
                    : string.CompareOrdinal(p.Liefer, alt.AktLiefer) < 0 ? "frueher"
                    : "menge";
                ShopfloorDb.Exec(con, """
                    INSERT INTO rs_snap_ereignis(ts,tag,vbeln,posnr,matnr,linie,art,alt_liefer,neu_liefer,diff_tage,diff_erst_tage,alt_bmeng,neu_bmeng)
                    VALUES(?,?,?,?,?,?,?,?,?,?,?,?,?)
                    """, ts, tag, key.Vbeln, key.Posnr, p.Matnr, linie, art, Leer(alt.AktLiefer), Leer(p.Liefer),
                    Tage(alt.AktLiefer, p.Liefer), Tage(alt.ErstLiefer, p.Liefer), alt.AktBmeng, p.Bmeng);
                ereignisse++;
            }
            ShopfloorDb.Exec(con, "UPDATE rs_snap SET matnr=?, dispo=?, linie=?, akt_liefer=?, akt_bmeng=?, zuletzt_ts=?, offen=1, weg_ts=NULL WHERE vbeln=? AND posnr=?",
                p.Matnr, dispo, linie, Leer(p.Liefer), p.Bmeng, ts, key.Vbeln, key.Posnr);
        }

        var schutz = positionen.Count == 0 || positionen.Count < bisherOffen * SchutzAnteil;
        if (!schutz)
            foreach (var (key, z) in bestand)
                if (z.Offen && !positionen.ContainsKey(key))
                {
                    ShopfloorDb.Exec(con, "UPDATE rs_snap SET offen=0, weg_ts=? WHERE vbeln=? AND posnr=?", ts, key.Item1, key.Item2);
                    weg++;
                }

        return new JsonObject
        {
            ["ok"] = true, ["tag"] = tag, ["positionen_sap"] = positionen.Count, ["neu"] = neu, ["erstmals_bestaetigt"] = erstBestaetigt,
            ["ereignisse"] = ereignisse, ["weg"] = weg, ["schutz"] = schutz && bisherOffen > 0
        };
    }

    /// <summary>
    /// Zaehlung fuer die Zaehlphase: je Linie offene und bestaetigte Positionen, verschobene (aktueller bestaetigter Termin spaeter als der
    /// gemerkte) und Ereignisse; dazu die Liste der verschobenen Positionen von TR5, TX und DW. <paramref name="alle"/>: auch andere Linien.
    /// </summary>
    public static JsonObject Auswertung(SqliteConnection con, bool alle = false)
    {
        var zeilen = ShopfloorDb.Query(con, "SELECT * FROM rs_snap");
        var start = ShopfloorDb.QueryOne(con, "SELECT min(erfasst_ts) AS s FROM rs_snap")?.Str("s");
        bool Gezaehlt(string l) => alle || Linien.Contains(l);
        static string Gruppe(string l) => l.Length == 0 ? "ohne Linie" : l;

        var jeLinie = new SortedDictionary<string, JsonObject>(StringComparer.Ordinal);
        JsonObject Zaehler(string l) => jeLinie.TryGetValue(l, out var o) ? o
            : jeLinie[l] = new JsonObject { ["offen"] = 0, ["bestaetigt"] = 0, ["verschoben"] = 0, ["ereignisse_spaeter"] = 0 };
        void Plus(JsonObject o, string k) => o[k] = (int)o[k]! + 1;

        var liste = new List<JsonObject>();
        int offenAlle = 0, bestaetigtAlle = 0;
        foreach (var r in zeilen)
        {
            if (r.Long("offen") == 0) continue;
            var linie = r.Str("linie") ?? string.Empty;
            var erst = r.Str("erst_liefer") ?? string.Empty;
            var akt = r.Str("akt_liefer") ?? string.Empty;
            offenAlle++;
            if (akt.Length > 0) bestaetigtAlle++;
            var z = Zaehler(Gezaehlt(linie) ? Gruppe(linie) : "andere/ohne Linie");
            Plus(z, "offen");
            if (akt.Length > 0) Plus(z, "bestaetigt");
            if (erst.Length > 0 && akt.Length > 0 && string.CompareOrdinal(akt, erst) > 0)
            {
                Plus(z, "verschoben");
                if (Gezaehlt(linie))
                    liste.Add(new JsonObject
                    {
                        ["linie"] = linie, ["vbeln"] = r.Str("vbeln"), ["posnr"] = r.Str("posnr"), ["material"] = r.Str("matnr"),
                        ["disponent"] = r.Str("dispo"), ["erster_termin"] = erst, ["gemerkt_am"] = r.Str("erst_tag"), ["aktueller_termin"] = akt,
                        ["diff_tage"] = Tage(erst, akt), ["menge_gemerkt"] = r.Long("erst_bmeng"), ["menge_aktuell"] = r.Long("akt_bmeng")
                    });
            }
        }
        foreach (var e in ShopfloorDb.Query(con, $"SELECT {LinieSql} AS linie, count(*) AS n {EreignisFrom} WHERE e.art='spaeter' GROUP BY 1"))
        {
            var l = e.Str("linie") ?? string.Empty;
            var g = Gezaehlt(l) ? Gruppe(l) : "andere/ohne Linie";
            Zaehler(g)["ereignisse_spaeter"] = (int)Zaehler(g)["ereignisse_spaeter"]! + (int)e.Long("n");
        }

        var linienObj = new JsonObject();
        foreach (var (k, v) in jeLinie)
            linienObj[k] = v;
        var arr = new JsonArray();
        foreach (var x in liste.OrderByDescending(x => (int?)x["diff_tage"] ?? 0).ThenBy(x => (string?)x["vbeln"], StringComparer.Ordinal))
            arr.Add(x);
        return new JsonObject
        {
            ["start"] = start, ["offen"] = offenAlle, ["bestaetigt"] = bestaetigtAlle, ["linien"] = linienObj,
            ["verschoben"] = arr, ["hinweis"] = "Nur Zaehlung (Entscheide Fabio 03.12.2026): es wird nichts in den Rueckstandslisten angelegt."
        };
    }

    /// <summary>Ereignisse (neueste zuerst), standardmaessig nur TR5, TX und DW.</summary>
    public static JsonArray Ereignisse(SqliteConnection con, bool alle = false, int max = 1000)
    {
        var arr = new JsonArray();
        foreach (var r in ShopfloorDb.Query(con, $"SELECT e.*, {LinieSql} AS linie {EreignisFrom} ORDER BY e.id DESC"))
        {
            var l = r.Str("linie") ?? string.Empty;
            if (!alle && !Linien.Contains(l)) continue;
            arr.Add(new JsonObject
            {
                ["ts"] = r.Str("ts"), ["linie"] = l, ["art"] = r.Str("art"), ["vbeln"] = r.Str("vbeln"), ["posnr"] = r.Str("posnr"),
                ["material"] = r.Str("matnr"), ["alt"] = r.Str("alt_liefer"), ["neu"] = r.Str("neu_liefer"),
                ["diff_tage"] = r.IsNull("diff_tage") ? null : r.Long("diff_tage"),
                ["diff_erst_tage"] = r.IsNull("diff_erst_tage") ? null : r.Long("diff_erst_tage"),
                ["menge_alt"] = r.Long("alt_bmeng"), ["menge_neu"] = r.Long("neu_bmeng")
            });
            if (arr.Count >= max) break;
        }
        return arr;
    }

    // Linie eines Ereignisses beim Auswerten aus der Position (sie kann spaeter bekannt werden, sobald SAP den Disponenten liefert),
    // sonst die beim Ereignis gespeicherte.
    private const string LinieSql = "COALESCE(NULLIF(s.linie,''), e.linie, '')";
    private const string EreignisFrom = "FROM rs_snap_ereignis e LEFT JOIN rs_snap s ON s.vbeln = e.vbeln AND s.posnr = e.posnr";

    private static string? Leer(string s) => s.Length == 0 ? null : s;

    private static string Iso(DateOnly d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>Tage von <paramref name="von"/> bis <paramref name="bis"/> (ISO); fehlt eines, null.</summary>
    private static int? Tage(string von, string bis)
        => DateOnly.TryParseExact(von, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var a)
           && DateOnly.TryParseExact(bis, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var b)
            ? b.DayNumber - a.DayNumber
            : null;
}
