using System.Text.Json.Nodes;
using TrafagSalesExporter.Services.Shopfloor;

namespace TrafagSalesExporter.Tests;

public class ShopfloorForecastTests
{
    // Stand Shopfloor_SAP_Feldmapping.xlsx vom 2026-10-14, Blatt Disponenten (Werk 1100)
    [Theory]
    [InlineData("EL3", "TX")]
    [InlineData("EL8", "TX")]
    [InlineData("EK1", "TR5")]
    [InlineData("EKB", "TR5")]
    [InlineData("DS2", "DS")]
    [InlineData("DSN", "DS")]
    [InlineData("DS1", "DS")]
    [InlineData("DL6", "?")]
    [InlineData("DW1", "?")]
    [InlineData("DW2", "DW")]
    [InlineData("DB1", "DW")]
    [InlineData("D10", "DW")]
    [InlineData("SB1", "SEH")]
    [InlineData("SE1", "SEH")]
    [InlineData("SL3", "SEH")]
    [InlineData("SPB", "SEH")]
    [InlineData("017", "CZ")]
    [InlineData("025", "CZ")]
    [InlineData("028", "CZ")]
    [InlineData("010", "?")]
    [InlineData("012", "?")]
    [InlineData("013", "?")]
    [InlineData("016", "?")]
    [InlineData("030", "?")]
    [InlineData("PKA", "?")]
    [InlineData("TL1", "?")]
    [InlineData("XY", "?")]
    public void Disponent_Wird_Der_Abteilung_Zugeordnet(string disponent, string erwartet)
    {
        var order = new JsonObject { ["disponent"] = disponent };
        Assert.Equal(erwartet, ShopfloorForecast.AssignDept(order));
        var config = ShopfloorConfig.Load(Path.Combine(ShopfloorTestEnv.ShopfloorDir, "shopfloor_config.json"));
        var prefixes = config.ForecastPrefix.ToDictionary(kv => kv.Key, kv => kv.Value.ToArray());
        Assert.Equal(erwartet, ShopfloorForecast.AssignDept(order, prefixes));
    }

    [Fact]
    public void Konfiguration_Liefert_Nur_FPY_Aus_Dem_MES_Und_Alles_Andere_Aus_SAP()
    {
        var config = ShopfloorConfig.Load(Path.Combine(ShopfloorTestEnv.ShopfloorDir, "shopfloor_config.json"));
        var auto = config.ModuleList.SelectMany(m => m.Fields.Select(f => (m, f))).Where(x => x.f.Src != "manuell").ToList();
        // Paket 2026-10-16: Verzug MTS entfernt, FPY SEH aus SAP (J11); Paket 2026-11-01: ae_tr5/u_tr5 entfernt (Transmitter = TR5 + TX)
        // 2026-11-09: seh.ziel (Offene Tagesmenge) mit planned_source sap (Fabios config_seh_tagesmenge_sap.js) -> 128
        // 2026-11-13: Module cz, mtf, sensoren entfernt (Paket Fabio 13.11., config_module_entfernen.js, 25 SAP-Felder) -> 103
        // 2026-11-17 (Ergaenzung Fabio): einkauf.bestellnr Handeingabe; tx.prod, prod_s1, prod_s2 aus dem MES (Michaels
        // ProdMengePerDisponent.xlsm ruft TMS_MES.dbo.getProdQtyPerDayOfMonthPerDisponent auf) -> 99 SAP + 6 MES = 105
        // 2026-11-25 (Paket Fabio 24.11.): logistik.offene_kauf und Modul einkauf (we_sap) entfernt -> 97 SAP + 6 MES
        // 2026-11-26 (Welle 2 / Punkt 9): tvav pl_auf, sobkz; angebote termin_sap, fa, pl_auf, sobkz; je RS-Liste wunsch_sap, bereit_sap,
        // liefer_sap, auftraege_sap -> 97 + 2 + 4 + 16 = 119 SAP
        // 2026-12-02 (Fabio Punkt 8, vorbereitet): verkauf.verrechnung_morgen -> 120 SAP
        Assert.Equal(120, auto.Count(x => x.f.Src == "sap"));
        var mes = auto.Where(x => x.f.Src == "mes").ToList();
        Assert.Equal(6, mes.Count);   // FPY TR5, TX, DW sowie TX Tagesmenge und Schicht 1/2
        Assert.All(mes, x => Assert.True(x.f.Key == "fpy" || x.m.Key == "tx", $"{x.m.Key}.{x.f.Key}"));
        Assert.DoesNotContain(auto, x => x.m.Key == "einkauf" && x.f.Key == "bestellnr");
        // Schnittstellen-Seite (app.js viewSchema): jeder Status beginnt mit einer der vier Stufen, die dort gezaehlt werden
        Assert.All(auto, x => Assert.Matches("^(geliefert seit|definiert|in Überprüfung|offen)", (string?)x.f.Sap?["status"] ?? ""));
        Assert.All(auto, x => Assert.NotNull(x.f.Sap));
    }

    [Fact]
    public void Planned_Source_Aus_Fabios_Paketen_Gilt_Als_Quelle()
    {
        // Fabios config_patch.js setzt planned_source (Python-Original); der Port liest src (Fall 2026-10-16)
        var config = ShopfloorConfig.FromJson("""
            {"modules":[{"key":"seh","kind":"daily","fields":[{"key":"fpy","label":"FPY (SAP, Woche)","type":"num","src":"mes","planned_source":"sap"},{"key":"prod","label":"Produktion","type":"num","src":"sap"}]}]}
            """);
        Assert.Equal("sap", config.Modules["seh"].Fields[0].Src);
        Assert.Equal("sap", config.Modules["seh"].Fields[1].Src);
        Assert.DoesNotContain("planned_source", config.RawJson);
        Assert.Contains("FPY (SAP, Woche)", config.RawJson);   // Umlaute/Klammern unveraendert
        Assert.Equal(2, System.Text.RegularExpressions.Regex.Matches(config.RawJson, "\"src\":\"sap\"").Count);

        const string ohne = """{"modules":[{"key":"x","fields":[{"key":"a","src":"mes"}]}]}""";
        Assert.Same(ohne, ShopfloorConfig.FromJson(ohne).RawJson);   // ohne planned_source: Datei unveraendert ausgeliefert
    }

    [Fact]
    public void Explizite_Abteilung_Hat_Vorrang()
    {
        var order = new JsonObject { ["abteilung"] = "seh", ["disponent"] = "EL1" };
        Assert.Equal("SEH", ShopfloorForecast.AssignDept(order));
    }

    [Fact]
    public void Import_Ersetzt_Datumsbereich_Und_Liefert_Eine_Abteilung_Und_Einen_Tag()
    {
        using var env = new ShopfloorTestEnv();
        env.Write(con => ShopfloorForecast.ImportOrders(con, ShopfloorTestEnv.Arr("""
            [
              {"day":"2026-10-13","auftrag":"1","material":"M1","menge":100,"disponent":"EL2"},
              {"day":"2026-10-13","auftrag":"2","material":"M2","menge":"50","disponent":"EL5"},
              {"day":"2026-10-14","auftrag":"3","material":"M3","menge":20,"disponent":"EK1"},
              {"day":"2026-10-15","auftrag":"4","material":"M4","menge":null,"disponent":"EK1"}
            ]
            """), "tst", "Upload", "plan.xlsx"));

        // Zweiter Import ueberlappt: ersetzt nur 13. bis 14., nicht frueher.
        var r = env.Write(con => ShopfloorForecast.ImportOrders(con, ShopfloorTestEnv.Arr("""
            [{"day":"2026-10-13","auftrag":"9","material":"M9","menge":70,"disponent":"EL1"}]
            """), "tst"));
        Assert.Equal("2026-10-13", (string)r["von"]!);
        Assert.Equal(1, (int)r["pro_abteilung"]!["TX"]!);

        var week = env.Store.GetForecast("2026-10-12")!.AsObject();
        var orders = week["orders"]!.AsArray().Select(x => x!.AsObject()).ToList();
        // 13.10. wurde ersetzt (ein TX-Auftrag), der TR5-Auftrag vom 14.10. bleibt bestehen
        Assert.Equal(2, orders.Count);
        var tx = orders.Single(o => (string)o["dept"]! == "TX" && (string)o["day"]! == "2026-10-13");
        Assert.Equal(70, (double)tx["menge"]!, 3);
        Assert.Equal("TR5", (string)orders.Single(o => (string)o["day"]! == "2026-10-14")["dept"]!);
        Assert.NotNull(week["import"]);
    }

    [Fact]
    public void Import_Ohne_Auftraege_Wirft_Fachfehler()
    {
        using var env = new ShopfloorTestEnv();
        var ex = Assert.Throws<ShopfloorException>(() => env.Write(con => ShopfloorForecast.ImportOrders(con, ShopfloorTestEnv.Arr("""[{"day":"2026-10-13"}]"""), "tst")));
        Assert.Equal(400, ex.StatusCode);
    }

    [Fact]
    public void Planwerte_Und_Einstellungen_Werden_Pro_Abteilung_Und_Tag_Gespeichert()
    {
        using var env = new ShopfloorTestEnv();
        env.Store.PostForecast("plan", ShopfloorTestEnv.Obj("""{"dept":"TX","day":"2026-10-13","changes":{"ma1":"4,5","ma2":3,"plan":"1'200","notiz":"Schicht 2 verstaerken","unbekannt":9}}"""), "tst");
        env.Store.PostForecast("settings", ShopfloorTestEnv.Obj("""{"dept":"TX","changes":{"leistung":12.5,"ziel_auslastung":""}}"""), "tst");
        env.Store.PostForecast("plan", ShopfloorTestEnv.Obj("""{"dept":"TX","day":"2026-10-13","changes":{"ma2":null}}"""), "tst");

        var week = env.Store.GetForecast("2026-10-12")!.AsObject();
        var plan = week["plan"]!["TX"]!["2026-10-13"]!.AsObject();

        Assert.Equal(4.5, (double)plan["ma1"]!, 3);
        Assert.Equal(1200, (double)plan["plan"]!, 3);
        Assert.Null(plan["ma2"]);                       // geleert
        Assert.Null(plan["unbekannt"]);                 // nur bekannte Felder
        Assert.Equal("Schicht 2 verstaerken", (string)plan["notiz"]!);
        Assert.Equal(12.5, (double)week["settings"]!["TX"]!["leistung"]!, 3);
        Assert.Equal("tst", (string)plan["updated_by"]!);
    }
}
