using System.Text.Json.Nodes;
using TrafagSalesExporter.Services.Shopfloor;

namespace TrafagSalesExporter.Tests;

/// <summary>Mail Fabio 27.11.2026 (erneut 30.11.): Punkte 14 bis 20 (Go-for-it, Aenderungen, Ablauf, Gaeste, Pendenz aus Status,
/// Materialverfuegbarkeit, Radar-Ziel).</summary>
public class ShopfloorPaket2711Tests
{
    private static ShopfloorConfig Cfg() => ShopfloorConfig.Load(Path.Combine(ShopfloorTestEnv.ShopfloorDir, "shopfloor_config.json"));

    private static bool Flag(JsonObject o, string key)
        => o[key] is JsonValue v && v.TryGetValue<bool>(out var b) && b;

    private static bool ImAblauf(JsonObject a) => !(a["ablauf"] is JsonValue v && v.TryGetValue<bool>(out var b) && !b);

    private static void Rs(Microsoft.Data.Sqlite.SqliteConnection con, string module, string nr, string json)
        => ShopfloorDb.Exec(con, "INSERT INTO records(module,nr,data) VALUES(?,?,?)", module, nr, json);

    private static void Prod(Microsoft.Data.Sqlite.SqliteConnection con, string module, string day, double prod)
        => ShopfloorDb.Exec(con, "INSERT INTO daily(module,day,data) VALUES(?,?,?)", module, day, $$"""{"prod":{{prod}}}""");

    // ---------------------------------------------------------------- Punkt 16: Ablauf Shop-Floor-Meeting

    [Fact]
    public void Punkt16_Ablauf_In_Der_Reihenfolge_Der_Agenda_Ohne_Vorziehen()
    {
        var cfg = Cfg();
        Assert.Empty(ShopfloorMeeting.Lesen(cfg.RawJson).Zuerst);
        var agenda = (JsonNode.Parse(cfg.RawJson)!["agenda"] as JsonArray)!.OfType<JsonObject>().ToList();
        var ablauf = agenda.Where(a => ImAblauf(a) && !Flag(a, "friday")).Select(a => (string)a["module"]!).ToList();
        Assert.Equal(new[] { "pendenzen", "seh", "tr5", "tx", "dw", "ppd", "logistik", "unterhalt", "zd05", "verkauf" }, ablauf);
    }

    [Fact]
    public void Punkt16_Uebersprungene_Punkte_Bleiben_In_Der_Navigation()
    {
        var agenda = (JsonNode.Parse(Cfg().RawJson)!["agenda"] as JsonArray)!.OfType<JsonObject>().ToList();
        var aus = agenda.Where(a => !ImAblauf(a)).Select(a => (string)a["module"]!).ToHashSet();
        foreach (var k in new[] { "highlights", "zust", "ea", "rs_seh", "rs_tr5", "rs_tx", "rs_dw", "grafik", "tvav", "angebote", "czch", "forecast" })
            Assert.Contains(k, aus);
        Assert.All(agenda.Where(a => Flag(a, "sub")), a => Assert.False(ImAblauf(a)));
    }

    // ---------------------------------------------------------------- Punkt 20: Radar Ziel < 0,6 %

    [Fact]
    public void Punkt20_Ziel_Aus_Der_Konfiguration()
    {
        var z = ShopfloorZiele.Lesen(Cfg().RawJson);
        Assert.Equal(0.6, z.RadarVerzugPct);
        Assert.Equal(99.6, z.MaterialverfuegbarkeitPct);
        Assert.Equal(ShopfloorZiele.Standard, ShopfloorZiele.Lesen("""{"modules":[]}"""));
    }

    [Theory]
    [InlineData(0.59, true)]
    [InlineData(0.6, false)]     // „rot ab 0,6 %“
    [InlineData(1.34, false)]
    [InlineData(0.0, true)]
    public void Punkt20_Gruen_Unter_Ziel_Rot_Ab_Ziel(double pct, bool imZiel)
        => Assert.Equal(imZiel, ShopfloorZiele.RadarImZiel(pct, ShopfloorZiele.Standard));

    [Fact]
    public void Punkt20_Radar_Liefert_Ziel_Und_Farbe_Je_Sparte_Und_Total()
    {
        using var env = new ShopfloorTestEnv();
        env.Write(con =>
        {
            Prod(con, "tr5", "2026-03-02", 10000);
            Prod(con, "dw", "2026-03-02", 10000);
            Rs(con, "rs_tr5", "A", """{"datum":"2026-03-01","menge_rs":50,"verursacher":["Einkauf"]}""");   // 0,50 % -> gruen
            Rs(con, "rs_dw", "B", """{"datum":"2026-03-01","menge_rs":60,"verursacher":["GFS DE"]}""");     // 0,60 % -> rot
            return true;
        });
        var r = env.Write(con => ShopfloorRadar.Compute(con, "2026-11-30", ShopfloorZiele.Standard));
        JsonObject Row(string k) => r["rows"]!.AsArray().Select(x => x!.AsObject()).Single(x => (string)x["key"]! == k);
        Assert.Equal(0.6, (double)r["ziel_pct"]!);
        Assert.True((bool)Row("tr5")["im_ziel"]!);
        Assert.False((bool)Row("dw")["im_ziel"]!);
        Assert.True((bool)Row("total")["im_ziel"]!);      // 110 / 20'000 = 0,55 %
        Assert.Null(Row("tx")["im_ziel"]);                // ohne Produktion keine Farbe
    }

    // ---------------------------------------------------------------- Punkt 19: Materialverfuegbarkeit statt Bewertungskennzahl

    private static void Zd05Tag(Microsoft.Data.Sqlite.SqliteConnection con, string day, int code2)
        => ShopfloorDb.Exec(con, "INSERT INTO zd05_days(day,kpi) VALUES(?,?)", day, $$"""{"code2":{{code2}},"kennzahl":1.4}""");

    [Theory]
    [InlineData(99.6, true)]      // „Ist 99,60 gruen?“ ja: Ziel ≥ 99,6
    [InlineData(99.59, false)]
    [InlineData(99.68, true)]     // YTD laut Fabio 27.11.: gruen
    public void Punkt19_Gruen_Ab_Ziel(double mv, bool imZiel)
        => Assert.Equal(imZiel, ShopfloorZiele.MatVerfImZiel(mv, ShopfloorZiele.Standard));

    [Fact]
    public void Punkt19_Kachel_Zeigt_Vorwoche_Solange_Laufende_Kw_Keinen_Sap_Nenner_Hat()
    {
        using var env = new ShopfloorTestEnv();
        env.Write(con =>
        {
            Zd05Tag(con, "2026-11-24", 6);   // KW 48: 6 / 1582 -> 99,62 %
            Zd05Tag(con, "2026-11-30", 6);   // KW 49 laufend, ohne Nenner
            ShopfloorZd05.SaveWeek(con, "2026-W48", new JsonObject { ["nenner"] = 1582 }, "koi");
            ShopfloorZd05.SaveWeek(con, "2026-W49", new JsonObject { ["nenner"] = 900 }, "koi");   // Handwert: zaehlt fuer die Kachel nicht
            Zd05Tag(con, "2026-10-13", 8);   // KW 42: 8 / 1465 -> 99,45 % rot
            ShopfloorZd05.SaveWeek(con, "2026-W42", new JsonObject { ["nenner"] = 1465 }, "koi");
            return true;
        });
        var h = env.Write(con => ShopfloorZd05.History(con, ziele: ShopfloorZiele.Standard, heute: new DateTime(2026, 11, 30)));
        var k = h["mv_kachel"]!.AsObject();
        Assert.Equal("vorwoche", (string)k["quelle"]!);
        Assert.Equal("2026-W48", (string)k["kw"]!);
        Assert.Equal(99.62, (double)k["mv"]!, 2);
        Assert.True((bool)k["im_ziel"]!);
        Assert.Equal(99.6, (double)h["mv_ziel"]!);
        Assert.Equal(new[] { "2026-W42", "2026-W48" }, k["verlauf"]!.AsArray().Select(x => (string)x!["kw"]!).ToArray());
        var weeks = h["weeks"]!.AsArray().Select(w => w!.AsObject()).ToDictionary(w => (string)w["kw"]!);
        Assert.True((bool)weeks["2026-W48"]["mv_im_ziel"]!);
        Assert.False((bool)weeks["2026-W42"]["mv_im_ziel"]!);
        Assert.NotNull(h["mv_ytd"]!["im_ziel"]);
    }

    [Fact]
    public void Punkt19_Kachel_Rechnet_Laufende_Kw_Mit_Sap_Nenner()
    {
        using var env = new ShopfloorTestEnv();
        env.Write(con =>
        {
            Zd05Tag(con, "2026-12-01", 2);
            Zd05Tag(con, "2026-12-02", 4);   // hoechster Tageswert bisher
            ShopfloorZd05.SaveWeekSap(con, "2026-W49", 1000);
            return true;
        });
        var k = env.Write(con => ShopfloorZd05.History(con, heute: new DateTime(2026, 12, 2)))["mv_kachel"]!.AsObject();
        Assert.Equal("laufend", (string)k["quelle"]!);
        Assert.Equal("2026-W49", (string)k["kw"]!);
        Assert.Equal(99.6, (double)k["mv"]!, 2);
        Assert.True((bool)k["im_ziel"]!);
    }

    [Fact]
    public void Punkt19_Seite_Zeigt_Die_Bewertungskennzahl_Nicht_Mehr()
    {
        var js = File.ReadAllText(Path.Combine(ShopfloorTestEnv.ProjectRoot, "wwwroot", "shopfloor", "app.js"));
        Assert.DoesNotContain("Bewertungskennzahl ·", js);
        Assert.DoesNotContain(">Kennzahl ${f2(", js);
        Assert.DoesNotContain("zdTrendSvg", js);
        Assert.Contains("Materialverfügbarkeit", js);
    }

    // ---------------------------------------------------------------- Punkt 15: Seite „Aenderungen“

    private static void Hist(Microsoft.Data.Sqlite.SqliteConnection con, string module, string refKey, string ts, string user, string source, string changes)
        => ShopfloorDb.Exec(con, "INSERT INTO history(module,ref,ts,user,source,changes) VALUES(?,?,?,?,?,?)", module, refKey, ts, user, source, changes);

    [Fact]
    public void Punkt15_Vorgabe_Seit_Gestern_Neueste_Zuerst_Mit_Filterlisten()
    {
        using var env = new ShopfloorTestEnv();
        env.Write(con =>
        {
            Hist(con, "tr5", "2026-11-27", "2026-11-28 08:00:00", "alt", "manuell", """{"prod":[1,2]}""");            // vor gestern
            Hist(con, "tr5", "2026-11-29", "2026-11-29 07:00:00", "koi", "manuell", """{"prod":[null,800]}""");
            Hist(con, "pendenzen", "P-1", "2026-11-30 09:00:00", "wid", "manuell", """{"_geloescht":[false,true]}""");
            Hist(con, "zd05", "2026-11-30/B66360", "2026-11-30 10:00:00", "wid", "manuell", """{"code":[null,"2"]}""");
            Hist(con, "seh", "2026-11-30", "2026-11-30 04:00:00", "SAP", "SAP", """{"prod":[null,3000]}""");
            return true;
        });
        var r = env.Write(con => ShopfloorAenderungen.Query(con, null, null, null, null, null, heute: new DateTime(2026, 11, 30)));
        Assert.Equal("2026-11-29", (string)r["von"]!);
        Assert.Equal(4, (long)r["total"]!);
        var rows = r["rows"]!.AsArray().Select(x => x!.AsObject()).ToList();
        Assert.Equal("zd05", (string)rows[0]["module"]!);
        Assert.True((bool)rows.Single(x => (string)x["module"]! == "pendenzen")["geloescht"]!);
        Assert.Equal(new[] { "SAP", "manuell" }, r["sources"]!.AsArray().Select(x => (string)x!).ToArray());
        Assert.DoesNotContain("alt", r["users"]!.AsArray().Select(x => (string)x!));
    }

    [Fact]
    public void Punkt15_Filter_Seite_Benutzer_Quelle_Und_Seiten()
    {
        using var env = new ShopfloorTestEnv();
        env.Write(con =>
        {
            for (var i = 0; i < 7; i++)
                Hist(con, "tr5", "2026-11-30", $"2026-11-30 08:0{i}:00", i % 2 == 0 ? "koi" : "wid", i < 5 ? "manuell" : "Excel-Import", """{"ziel":[1,2]}""");
            Hist(con, "tx", "2026-11-30", "2026-11-30 09:00:00", "koi", "manuell", """{"ziel":[1,2]}""");
            return true;
        });
        var heute = new DateTime(2026, 11, 30);
        Assert.Equal(7, (long)env.Write(con => ShopfloorAenderungen.Query(con, "2026-11-30", "2026-11-30", "tr5", null, null, heute: heute))["total"]!);
        Assert.Equal(5, (long)env.Write(con => ShopfloorAenderungen.Query(con, null, null, null, "koi", null, heute: heute))["total"]!);
        Assert.Equal(2, (long)env.Write(con => ShopfloorAenderungen.Query(con, null, null, null, null, "Excel-Import", heute: heute))["total"]!);
        var seite2 = env.Write(con => ShopfloorAenderungen.Query(con, null, null, null, null, null, limit: 3, offset: 6, heute: heute));
        Assert.Equal(8, (long)seite2["total"]!);
        Assert.Equal(2, seite2["rows"]!.AsArray().Count);
        // Zeitraum: bis einschliesslich, vertauschte Grenzen werden getauscht
        Assert.Equal(8, (long)env.Write(con => ShopfloorAenderungen.Query(con, "2026-11-30", "2026-11-01", null, null, null, heute: heute))["total"]!);
    }

    [Fact]
    public void Punkt15_Kw_Werte_Der_Zd05_Stehen_Im_Verlauf()
    {
        using var env = new ShopfloorTestEnv();
        env.Write(con =>
        {
            ShopfloorZd05.SaveWeek(con, "2026-W48", new JsonObject { ["nenner"] = 1582 }, "wid");
            ShopfloorZd05.SaveWeek(con, "2026-W48", new JsonObject { ["nenner"] = 1582 }, "wid");    // unveraendert: kein Eintrag
            ShopfloorZd05.SaveWeek(con, "2026-W48", new JsonObject { ["off_best"] = "12" }, "wid");
            return true;
        });
        var h = env.Write(con => ShopfloorDb.Query(con, "SELECT changes FROM history WHERE module='zd05_week' AND ref='2026-W48' ORDER BY id")
            .Select(x => x.Str("changes")).ToList());
        Assert.Equal(2, h.Count);
        Assert.Contains("\"nenner\":[null,1582]", h[0]!);
        Assert.Contains("\"off_best\":[null,12]", h[1]!);
    }

    [Fact]
    public void Punkt15_Seite_Und_Route_Im_Board()
    {
        var js = File.ReadAllText(Path.Combine(ShopfloorTestEnv.ProjectRoot, "wwwroot", "shopfloor", "app.js"));
        Assert.Contains("href=\"#/aenderungen\"", js);
        Assert.Contains("parts[0] === \"aenderungen\") await viewAenderungen()", js);
        Assert.Contains("api/history/all?", js);
    }

    // ---------------------------------------------------------------- Punkt 14: Status Bereich auf allen Tagesseiten

    [Fact]
    public void Punkt14_Status_Bereich_Steht_Auf_Allen_Acht_Tagesseiten()
    {
        var cfg = Cfg();
        var mitStatus = cfg.ModuleList.Where(m => m.Kind == "daily" && m.Fields.Any(f => f.Key == "ampel")).Select(m => m.Key).ToList();
        Assert.Equal(new[] { "seh", "tr5", "tx", "dw", "ppd", "logistik", "unterhalt", "verkauf" }, mitStatus);
        foreach (var k in mitStatus)
            foreach (var f in new[] { "ampel", "ampel_pct", "ampel_text" })
                Assert.Contains(cfg.Modules[k].Fields, x => x.Key == f);
        Assert.Contains(cfg.Modules["verkauf"].Fields, x => x.Key == "goforit" && x.Type == "num");
    }
}
