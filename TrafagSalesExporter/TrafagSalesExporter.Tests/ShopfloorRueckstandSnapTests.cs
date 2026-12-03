using System.Text.Json;
using System.Text.Json.Nodes;
using TrafagSalesExporter.Services.Shopfloor;

namespace TrafagSalesExporter.Tests;

/// <summary>
/// Rueckstands-Schnappschuss (Entscheide Fabio 03.12.2026) und ZD05-Kennzeichen „neu“ bis zur Bewertung (Fabio/Ingo 03.12.2026).
/// Zeilen erfunden, im Format von ShopKdTerminSet (Datum JJJJMMTT, Posnr sechsstellig).
/// </summary>
public class ShopfloorRueckstandSnapTests
{
    private static Dictionary<(string, string), ShopfloorSapKdTermin.Position> Pos(params (string Vbeln, string Posnr, string Matnr, string Liefer, int Bmeng, string Dispo)[] z)
    {
        var arr = new JsonArray();
        foreach (var (v, p, m, l, b, d) in z)
            arr.Add(new JsonObject
            {
                ["Vbeln"] = v, ["Posnr"] = p, ["Typ"] = "KD", ["Werks"] = "1100", ["Matnr"] = m, ["Kwmeng"] = 10,
                ["Wunsch"] = "20261201", ["Bereit"] = "", ["Liefer"] = l, ["Bmeng"] = b, ["BmengLetzte"] = b, ["Sobkz"] = "", ["Dispo"] = d
            });
        var rows = JsonDocument.Parse(arr.ToJsonString()).RootElement.EnumerateArray().Select(e => e.Clone()).ToList();
        return ShopfloorSapKdTermin.Parse(rows, ["F"]);
    }

    private static readonly Dictionary<string, string> KeinVorrat = new();
    private static readonly DateOnly Tag1 = new(2026, 12, 4);
    private static readonly DateOnly Tag2 = new(2026, 12, 7);

    private static JsonObject Lauf(ShopfloorTestEnv env, Dictionary<(string, string), ShopfloorSapKdTermin.Position> p, DateOnly tag,
        Dictionary<string, string>? vorrat = null)
        => env.Write(con => ShopfloorRueckstandSnap.Erfassen(con, p, vorrat ?? KeinVorrat, tag, tag.ToString("yyyy-MM-dd") + " 04:00:00"));

    [Fact]
    public void Erster_Lauf_Merkt_Termin_Spaeterer_Termin_Gibt_Ereignis_Und_Zaehlt_Als_Verschoben()
    {
        using var env = new ShopfloorTestEnv();
        var r1 = Lauf(env, Pos(("900001", "000010", "12345", "20261214", 30, "EK1")), Tag1);
        Assert.Equal(1, (int)r1["neu"]!);
        Assert.Equal(0, (int)r1["ereignisse"]!);

        var r2 = Lauf(env, Pos(("900001", "000010", "12345", "20261217", 30, "EK1")), Tag2);
        Assert.Equal(1, (int)r2["ereignisse"]!);

        using var con = env.Db.Open();
        var e = ShopfloorRueckstandSnap.Ereignisse(con);
        Assert.Single(e);
        Assert.Equal("spaeter", (string)e[0]!["art"]!);
        Assert.Equal(3L, (long)e[0]!["diff_tage"]!);
        Assert.Equal("TR5", (string)e[0]!["linie"]!);

        var a = ShopfloorRueckstandSnap.Auswertung(con);
        Assert.Equal(1, (int)a["linien"]!["TR5"]!["verschoben"]!);
        var v = a["verschoben"]!.AsArray().Single()!;
        Assert.Equal("2026-12-14", (string)v["erster_termin"]!);
        Assert.Equal("2026-12-17", (string)v["aktueller_termin"]!);
        Assert.Equal(3, (int)v["diff_tage"]!);
        Assert.Equal("2026-12-04", (string)v["gemerkt_am"]!);
    }

    [Fact]
    public void Jede_Verschiebung_Wird_Gespeichert_Der_Erste_Termin_Bleibt()
    {
        using var env = new ShopfloorTestEnv();
        Lauf(env, Pos(("900001", "10", "12345", "20261214", 30, "EL1")), Tag1);
        Lauf(env, Pos(("900001", "10", "12345", "20261215", 30, "EL1")), Tag1);   // ein Tag: auch gespeichert (Entscheid 3)
        Lauf(env, Pos(("900001", "10", "12345", "20261210", 30, "EL1")), Tag2);   // frueher als der erste: nicht mehr verschoben

        using var con = env.Db.Open();
        var e = ShopfloorRueckstandSnap.Ereignisse(con);
        Assert.Equal(["frueher", "spaeter"], e.Select(x => (string)x!["art"]!).ToArray());
        Assert.Equal(-4L, (long)e[0]!["diff_erst_tage"]!);
        Assert.Equal(1L, (long)e[1]!["diff_tage"]!);
        Assert.Equal(0, (int)ShopfloorRueckstandSnap.Auswertung(con)["linien"]!["TX"]!["verschoben"]!);
    }

    [Fact]
    public void Unbestaetigte_Position_Merkt_Den_Ersten_Bestaetigten_Termin_Ohne_Ereignis()
    {
        using var env = new ShopfloorTestEnv();
        Lauf(env, Pos(("900002", "10", "55555", "", 0, "D01")), Tag1);
        var r = Lauf(env, Pos(("900002", "10", "55555", "20261220", 5, "D01")), Tag2);
        Assert.Equal(1, (int)r["erstmals_bestaetigt"]!);
        Assert.Equal(0, (int)r["ereignisse"]!);

        using var con = env.Db.Open();
        var a = ShopfloorRueckstandSnap.Auswertung(con);
        Assert.Equal(1, (int)a["linien"]!["DW"]!["bestaetigt"]!);
        Assert.Equal(0, (int)a["linien"]!["DW"]!["verschoben"]!);
    }

    [Fact]
    public void Andere_Bestaetigte_Menge_Am_Gleichen_Termin_Ist_Ereignis_Menge()
    {
        using var env = new ShopfloorTestEnv();
        Lauf(env, Pos(("900003", "10", "12345", "20261214", 30, "EK1")), Tag1);
        Lauf(env, Pos(("900003", "10", "12345", "20261214", 20, "EK1")), Tag2);
        using var con = env.Db.Open();
        var e = ShopfloorRueckstandSnap.Ereignisse(con).Single()!;
        Assert.Equal("menge", (string)e["art"]!);
        Assert.Equal(30L, (long)e["menge_alt"]!);
        Assert.Equal(20L, (long)e["menge_neu"]!);
    }

    [Fact]
    public void Linie_Aus_Vorrat_Wenn_Set_Keinen_Disponenten_Liefert_SEH_Und_Ohne_Linie_Nicht_In_Der_Liste()
    {
        using var env = new ShopfloorTestEnv();
        var vorrat = new Dictionary<string, string> { ["12345"] = "EL7", ["77777"] = "S01" };
        Lauf(env, Pos(("900004", "10", "12345", "20261214", 1, ""), ("900004", "20", "77777", "20261214", 1, ""), ("900004", "30", "88888", "20261214", 1, "")), Tag1, vorrat);
        Lauf(env, Pos(("900004", "10", "12345", "20261218", 1, ""), ("900004", "20", "77777", "20261218", 1, ""), ("900004", "30", "88888", "20261218", 1, "")), Tag2, vorrat);

        using var con = env.Db.Open();
        var a = ShopfloorRueckstandSnap.Auswertung(con);
        Assert.Equal("TX", (string)a["verschoben"]!.AsArray().Single()!["linie"]!);
        Assert.Equal(2, (int)a["linien"]!["andere/ohne Linie"]!["verschoben"]!);
        var alle = ShopfloorRueckstandSnap.Auswertung(con, alle: true);
        Assert.Equal(3, alle["verschoben"]!.AsArray().Count);
        Assert.Equal(1, (int)alle["linien"]!["SEH"]!["offen"]!);
        Assert.Equal(1, (int)alle["linien"]!["ohne Linie"]!["offen"]!);
    }

    [Fact]
    public void Ereignis_Ohne_Linie_Zaehlt_Unter_Der_Linie_Sobald_SAP_Den_Disponenten_Liefert()
    {
        using var env = new ShopfloorTestEnv();
        Lauf(env, Pos(("900005", "10", "12345", "20261214", 1, "")), Tag1);
        Lauf(env, Pos(("900005", "10", "12345", "20261216", 1, "")), Tag1);          // Ereignis, Linie noch unbekannt
        using (var con = env.Db.Open())
            Assert.Empty(ShopfloorRueckstandSnap.Ereignisse(con));
        Lauf(env, Pos(("900005", "10", "12345", "20261216", 1, "EK3")), Tag2);       // SAP liefert Dispo, kein neues Ereignis

        using var con2 = env.Db.Open();
        var e = ShopfloorRueckstandSnap.Ereignisse(con2).Single()!;
        Assert.Equal("TR5", (string)e["linie"]!);
        Assert.Equal(1, (int)ShopfloorRueckstandSnap.Auswertung(con2)["linien"]!["TR5"]!["ereignisse_spaeter"]!);
    }

    [Fact]
    public void Fehlende_Position_Ist_Weg_Ausser_SAP_Liefert_Viel_Weniger_Als_Bisher()
    {
        using var env = new ShopfloorTestEnv();
        Lauf(env, Pos(("1", "10", "1", "20261214", 1, "EK1"), ("2", "10", "1", "20261214", 1, "EK1"), ("3", "10", "1", "20261214", 1, "EK1")), Tag1);

        var schutz = Lauf(env, Pos(("1", "10", "1", "20261214", 1, "EK1")), Tag2);   // 1 von 3: Schutz
        Assert.True((bool)schutz["schutz"]!);
        Assert.Equal(0, (int)schutz["weg"]!);

        var r = Lauf(env, Pos(("1", "10", "1", "20261214", 1, "EK1"), ("2", "10", "1", "20261214", 1, "EK1")), Tag2);
        Assert.Equal(1, (int)r["weg"]!);
        using var con = env.Db.Open();
        Assert.Equal(2, (int)ShopfloorRueckstandSnap.Auswertung(con)["linien"]!["TR5"]!["offen"]!);
    }

    [Fact]
    public void Schnappschuss_Legt_Keine_Eintraege_In_Den_Rueckstandslisten_An()
    {
        using var env = new ShopfloorTestEnv();
        Lauf(env, Pos(("900001", "10", "12345", "20261214", 30, "EK1")), Tag1);
        Lauf(env, Pos(("900001", "10", "12345", "20261230", 30, "EK1")), Tag2);
        using var con = env.Db.Open();
        Assert.Equal(0L, ShopfloorDb.QueryOne(con, "SELECT count(*) AS n FROM records WHERE module LIKE 'rs_%'")!.Long("n"));
    }

    // ------------------------------------------------------------------ ZD05 „neu“ bleibt bis zur Bewertung

    private static JsonArray Zd(params string[] materialien)
        => new(materialien.Select(m => (JsonNode?)new JsonObject { ["material"] = m, ["text"] = "Teil " + m }).ToArray());

    [Fact]
    public void Zd05_Neu_Bleibt_Bis_Ein_Handfeld_Gefuellt_Ist()
    {
        using var env = new ShopfloorTestEnv();
        env.Write(con => ShopfloorZd05.ImportRows(con, "2026-12-01", Zd("A"), "tst"));
        env.Write(con => ShopfloorZd05.SaveRow(con, "2026-12-01", "A", ShopfloorTestEnv.Obj("""{"bemerkung":"bewertet"}"""), "tst"));
        env.Write(con => ShopfloorZd05.ImportRows(con, "2026-12-02", Zd("A", "B", "C"), "tst"));          // B, C neu
        env.Write(con => ShopfloorZd05.SaveRow(con, "2026-12-02", "C", ShopfloorTestEnv.Obj("""{"code":2}"""), "tst"));

        var r = env.Write(con => ShopfloorZd05.ImportRows(con, "2026-12-03", Zd("A", "B", "C", "D"), "tst"));

        Assert.Equal(2, (int)r["neu"]!);            // B (noch nicht bewertet) und D (erstmals)
        Assert.Equal(1, (int)r["neu_erstmals"]!);
        var rows = env.Store.GetZd05("2026-12-03")!["rows"]!.AsArray().Select(x => x!.AsObject()).ToDictionary(x => (string)x["material"]!);
        Assert.Null(rows["A"]["neu"]);
        Assert.True((bool)rows["B"]["neu"]!);
        Assert.Null(rows["C"]["neu"]);              // bewertet (Code), also nicht mehr neu
        Assert.True((bool)rows["D"]["neu"]!);
    }

    [Fact]
    public void Zd05_Zweiter_Import_Am_Nachmittag_Nimmt_Neu_Am_Folgetag_Nicht_Weg()
    {
        using var env = new ShopfloorTestEnv();
        env.Write(con => ShopfloorZd05.ImportRows(con, "2026-12-01", Zd("A"), "tst"));
        env.Write(con => ShopfloorZd05.SaveRow(con, "2026-12-01", "A", ShopfloorTestEnv.Obj("""{"code":1}"""), "tst"));
        env.Write(con => ShopfloorZd05.ImportRows(con, "2026-12-02", Zd("A"), "tst"));                    // Morgen
        env.Write(con => ShopfloorZd05.ImportRows(con, "2026-12-02", Zd("A", "B"), "tst"));               // 16:43, B neu
        var r = env.Write(con => ShopfloorZd05.ImportRows(con, "2026-12-03", Zd("A", "B"), "tst"));
        Assert.Equal(1, (int)r["neu"]!);
        Assert.Equal(0, (int)r["neu_erstmals"]!);
    }
}
