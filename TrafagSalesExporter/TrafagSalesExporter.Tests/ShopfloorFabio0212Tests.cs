using System.Text.Json;
using System.Text.Json.Nodes;
using TrafagSalesExporter.Services.Shopfloor;

namespace TrafagSalesExporter.Tests;

/// <summary>Mail Fabio 02.12.2026, neue Wuensche Shopfloor Board Punkte 1-6 (Auftrag Ingo „mach was Fabio noch gesagt hat“).</summary>
public class ShopfloorFabio0212Tests
{
    private static ShopfloorConfig Config() => ShopfloorConfig.Load(Path.Combine(ShopfloorTestEnv.ShopfloorDir, "shopfloor_config.json"));
    private static string Js() => File.ReadAllText(Path.Combine(ShopfloorTestEnv.ProjectRoot, "wwwroot", "shopfloor", "app.js"));

    // Punkt 4: Rueckstandslisten erledigt, sobald „Datum Abschluss“ gefuellt ist; Status zaehlt dort nicht mehr. Uebrige Listen weiter nach Status.
    [Fact]
    public void Rueckstandslisten_Erledigt_Nach_Datum_Abschluss()
    {
        var cfg = Config();
        foreach (var k in new[] { "rs_seh", "rs_tr5", "rs_tx", "rs_dw" })
            Assert.True(cfg.Modules[k].ErledigtNachAbschluss, k);
        Assert.False(cfg.Modules["pendenzen"].ErledigtNachAbschluss);

        var rs = cfg.Modules["rs_tx"];
        Assert.True(cfg.IstErledigt(new JsonObject { ["status"] = "offen", ["abschluss"] = "2026-12-01" }, rs));
        Assert.False(cfg.IstErledigt(new JsonObject { ["status"] = "erledigt" }, rs));
        Assert.False(cfg.IstErledigt(new JsonObject { ["status"] = "erledigt", ["abschluss"] = "" }, rs));

        var pend = cfg.Modules["pendenzen"];
        Assert.True(cfg.IstErledigt(new JsonObject { ["status"] = "erledigt" }, pend));
        Assert.False(cfg.IstErledigt(new JsonObject { ["status"] = "offen", ["abschluss"] = "2026-12-01" }, pend));

        var js = Js();
        Assert.Contains("const recErledigt = (m, r) => nachAbschluss(m) ? !!(r.data && r.data.abschluss)", js);
        Assert.Contains("const isOpenRec = (m, r) => m.status_field ? !recErledigt(m, r) : true;", js);
    }

    // Punkt 4 im Server: Zaehlung offener Eintraege (Statusuebersicht) folgt derselben Regel.
    [Fact]
    public void Statuszaehlung_Rueckstand_Nach_Abschlussdatum()
    {
        using var env = new ShopfloorTestEnv();
        env.Write(con => env.Store.SaveRecord(con, "rs_tx", null, ShopfloorTestEnv.Obj("""{"status":"erledigt","material":"A","datum":"2026-12-01"}"""), "tst"));
        env.Write(con => env.Store.SaveRecord(con, "rs_tx", null, ShopfloorTestEnv.Obj("""{"status":"offen","abschluss":"2026-12-01","material":"B","datum":"2026-12-01"}"""), "tst"));
        env.Write(con => env.Store.SaveRecord(con, "rs_tx", null, ShopfloorTestEnv.Obj("""{"status":"offen","material":"C","datum":"2026-12-01"}"""), "tst"));
        var st = env.Store.AgendaStatus("2026-12-02");
        Assert.Equal(2, (long)st["rs_tx"]!["open"]!);
    }

    // Punkt 5: Seite 7.4 CZ-CH aus Navigation und Ablauf, Modul (und damit die Eintraege) bleibt.
    [Fact]
    public void Seite_CzCh_Nicht_Mehr_Im_Ablauf_Modul_Bleibt()
    {
        var cfg = Config();
        Assert.True(cfg.Modules.ContainsKey("czch"));
        var agenda = JsonNode.Parse(cfg.RawJson)!["agenda"]!.AsArray();
        Assert.DoesNotContain(agenda, a => (string?)a!["module"] == "czch");
        Assert.Contains(agenda, a => (string?)a!["module"] == "angebote");
    }

    // Punkt 6: Gaeste QS, Facility Management, Prozesstechnik; QS = Q / MQS ohne zweiten Abteilungseintrag; FM und PT in der Abteilungsliste.
    [Fact]
    public void Gaeste_Und_Abteilungen_Ergaenzt()
    {
        var root = JsonNode.Parse(Config().RawJson)!;
        var gaeste = root["lists"]!["gaeste"]!.AsArray().Select(x => (string)x!).ToList();
        Assert.Equal(["GFS", "CZ", "IT", "Masterdata", "Qualitätssicherung (Wareneingangsprüfung)", "Facility Management", "Prozesstechnik"], gaeste);
        var abt = root["lists"]!["abteilung"]!.AsArray().Select(x => (string)x!).ToList();
        Assert.Contains("Facility Management", abt);
        Assert.Contains("Prozesstechnik", abt);
        Assert.Single(abt, a => a.Contains("Q", StringComparison.Ordinal) && a.Contains("MQS", StringComparison.Ordinal));
        Assert.DoesNotContain(abt, a => a.StartsWith("Qualit", StringComparison.Ordinal));
        Assert.Equal("Diverse", abt[^1]);
        Assert.Equal("Q / MQS", (string?)root["gaeste_abteilung"]!["Qualitätssicherung (Wareneingangsprüfung)"]);
        Assert.Contains("abteilung: (S.cfg.gaeste_abteilung || {})[g] || g", Js());
    }

    // Punkte 1-3: Auftragstyp aus SAP, alle Auftraege des letzten Abrufs nach Termin, ODER-Suche und Schalter im Board.
    [Fact]
    public void Forecast_Alle_Auftraege_Mit_Typ_Nach_Termin()
    {
        var rows = ShopfloorSapSync.OrderRows(JsonDocument.Parse("""
            [{"Aufnr":"000001279556","Typ":"FE","Datum":"20261120","Matnr":"C15610","Dispo":"DS1","Menge":20},
             {"Aufnr":"0002526829","Typ":"PA","Datum":"20261121","Matnr":"58613","Dispo":"EL2","Menge":45}]
            """).RootElement.EnumerateArray().ToList(), new DateOnly(2026, 12, 31));
        Assert.Equal("FE", (string?)rows[0]!["typ"]);
        Assert.Equal("PA", (string?)rows[1]!["typ"]);

        using var env = new ShopfloorTestEnv();
        env.Write(con => ShopfloorForecast.ImportOrders(con, ShopfloorTestEnv.Arr("""
            [{"day":"2026-11-02","auftrag":"alt","material":"M0","menge":1,"disponent":"EL2"}]
            """), "tst"));
        env.Write(con => ShopfloorForecast.ImportOrders(con, ShopfloorTestEnv.Arr("""
            [{"day":"2026-12-10","auftrag":"3","material":"M3","menge":5,"disponent":"EK1","typ":"FE"},
             {"day":"2026-12-03","auftrag":"1","material":"M1","menge":7,"disponent":"EL2","typ":"FE","naechster_vorgang":"0010 / X"},
             {"day":"2026-12-04","auftrag":"2","material":"M2","menge":9,"disponent":"EL2","typ":"PA"}]
            """), "SAP"));
        var r = env.Store.GetForecastOrders()!.AsObject();
        var o = r["orders"]!.AsArray().Select(x => x!.AsObject()).ToList();
        Assert.Equal(["1", "2", "3"], o.Select(x => (string)x["auftrag"]!));   // nur letzter Abruf, nach Termin; alter Tag 02.11. nicht dabei
        Assert.Equal("FE", (string?)o[2]["typ"]);
        Assert.Equal("TR5", (string?)o[2]["dept"]);
        Assert.Equal(("2026-12-03", "2026-12-10"), ((string?)r["von"], (string?)r["bis"]));

        var js = Js();
        Assert.Contains("split(/[\\s,;]+/)", js);
        Assert.Contains("words.some(w => h.includes(w))", js);
        Assert.Contains("const fcAbgeschlossen = (o, nv) => nv && o.typ === \"FE\" && !o.naechster_vorgang;", js);
        Assert.Contains("zu: true", js);
        Assert.Contains("api(\"GET\", \"api/forecast/orders\")", js);
    }
}
