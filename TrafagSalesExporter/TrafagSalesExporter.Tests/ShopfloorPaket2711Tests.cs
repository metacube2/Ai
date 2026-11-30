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
