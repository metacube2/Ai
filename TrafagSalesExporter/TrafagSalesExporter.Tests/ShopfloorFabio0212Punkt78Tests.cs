using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;
using TrafagSalesExporter.Services.Shopfloor;

namespace TrafagSalesExporter.Tests;

/// <summary>
/// Mail Fabio 02.12.2026 Punkte 7 und 8, vorbereitet mit Schalter aus (Auftrag Ingo 02.12. „bereite alles vor“): Verrechnung bis morgen
/// (ShopVerrSet), Stoerungen aus SharePoint, offene Instandhaltungen aus Operations1.
/// </summary>
public class ShopfloorFabio0212Punkt78Tests
{
    private static ShopfloorConfig Config() => ShopfloorConfig.Load(Path.Combine(ShopfloorTestEnv.ShopfloorDir, "shopfloor_config.json"));

    private static List<JsonElement> Rows(string json) => JsonDocument.Parse(json).RootElement.EnumerateArray().Select(e => e.Clone()).ToList();

    // ---------------------------------------------------------------- Punkt 8

    [Fact]
    public void Verrechnung_Summiert_Ohne_IC_CZ_Und_Ohne_Doppelte_Chargen()
    {
        var rows = Rows("""
        [
          {"Tknum":"1","Vbeln":"80001","Posnr":"000010","Kunag":"0000010920","Fksta":"A","Uecha":"000000","Wert":"100.00","WertChf":"100.00","Kurs":"1.00000"},
          {"Tknum":"1","Vbeln":"80001","Posnr":"000020","Kunag":"0000010920","Fksta":"A","Uecha":"000000","Wert":"50.00","WertChf":"47.00","Kurs":"0.94000"},
          {"Tknum":"1","Vbeln":"80002","Posnr":"000010","Kunag":"0000024687","Fksta":"A","Uecha":"000000","Wert":"900.00","WertChf":"900.00","Kurs":"1.00000"},
          {"Tknum":"2","Vbeln":"80003","Posnr":"000010","Kunag":"301497","Fksta":"A","Uecha":"000000","Wert":"10.00","WertChf":"10.00","Kurs":"1.00000"},
          {"Tknum":"2","Vbeln":"80004","Posnr":"000010","Kunag":"0000010920","Fksta":"A","Uecha":"000000","Wert":"300.00","WertChf":"300.00","Kurs":"1.00000"},
          {"Tknum":"2","Vbeln":"80004","Posnr":"900001","Kunag":"0000010920","Fksta":"A","Uecha":"000010","Wert":"120.00","WertChf":"120.00","Kurs":"1.00000"},
          {"Tknum":"2","Vbeln":"80004","Posnr":"900002","Kunag":"0000010920","Fksta":"A","Uecha":"10","Wert":"180.00","WertChf":"180.00","Kurs":"1.00000"},
          {"Tknum":"2","Vbeln":"80005","Posnr":"000010","Kunag":"0000010920","Fksta":"C","Uecha":"000000","Wert":"999.00","WertChf":"999.00","Kurs":"1.00000"},
          {"Tknum":"2","Vbeln":"80006","Posnr":"000010","Kunag":"0000010920","Fksta":"A","Uecha":"","Wert":"40.00","WertChf":"0","Kurs":"0"}
        ]
        """);
        var r = ShopfloorSapVerrechnung.Compute(new DateOnly(2026, 12, 2), rows, ["24687", "301497"]);
        // 100 + 47 + (120 + 180, Hauptposition 300 nicht) + 0 = 447
        Assert.Equal(447.00m, r["werte"]!["verkauf"]!["verrechnung_morgen"]!.GetValue<decimal>());
        var d = r["detail"]!;
        Assert.Equal(3, d["lieferungen"]!.GetValue<int>());              // 80001, 80004, 80006
        Assert.Equal(2, d["ohne_ic_positionen"]!.GetValue<int>());
        Assert.Equal(910.00m, d["ohne_ic_chf"]!.GetValue<decimal>());
        Assert.Equal(1, d["hauptpositionen_chargensplit"]!.GetValue<int>());
        Assert.Equal(1, d["fakturiert_uebersprungen"]!.GetValue<int>());
        Assert.Equal(1, d["ohne_kurs"]!.GetValue<int>());
        Assert.Equal("80004", d["je_lieferung"]![0]!["lieferung"]!.GetValue<string>());
        Assert.Equal("2026-12-02", r["day"]!.GetValue<string>());
    }

    [Fact]
    public void Verrechnung_Leer_Ergibt_Null()
    {
        var r = ShopfloorSapVerrechnung.Compute(new DateOnly(2026, 12, 2), [], ["24687"]);
        Assert.Equal(0m, r["werte"]!["verkauf"]!["verrechnung_morgen"]!.GetValue<decimal>());
        Assert.Equal(0, r["detail"]!["lieferungen"]!.GetValue<int>());
    }

    [Fact]
    public void Verrechnung_Feld_In_Konfiguration_Als_Sap_Ohne_Ziel()
    {
        var cfg = Config();
        Assert.True(cfg.IsSapField("verkauf", "verrechnung_morgen"));
        var f = cfg.Modules["verkauf"].Fields.Single(x => x.Key == "verrechnung_morgen");
        Assert.Equal("Verrechnung bis morgen", f.Label);
        Assert.Equal("CHF", f.Unit);
        Assert.Null(f.Col);   // nicht aus dem Excel
        Assert.Contains(ShopfloorSapVerrechnung.Transport, ShopfloorSapSync.NotFoundHint(ShopfloorSapVerrechnung.Set));
    }

    [Fact]
    public void Schalter_Standard_Aus()
    {
        var o = new ShopfloorOptions();
        Assert.False(o.SapVerrechnungEnabled);
        Assert.Equal(["24687", "301497"], o.VerrechnungOhneKundenListe());
        Assert.False(o.Unterhalt.Stoerungen.Enabled);
        Assert.False(o.Unterhalt.Operations1.Enabled);
        Assert.Equal(string.Empty, o.Unterhalt.Operations1.Token);

        var c = new ConfigurationBuilder().AddJsonFile(Path.Combine(ShopfloorTestEnv.ProjectRoot, "appsettings.json")).Build();
        var bound = new ShopfloorOptions();
        c.GetSection(ShopfloorOptions.SectionName).Bind(bound);
        Assert.False(bound.SapVerrechnungEnabled);
        Assert.False(bound.Unterhalt.Stoerungen.Enabled);
        Assert.False(bound.Unterhalt.Operations1.Enabled);
        Assert.Equal(string.Empty, bound.Unterhalt.Operations1.Token);   // Token nur auf dem Server
        Assert.Equal(string.Empty, bound.Unterhalt.Stoerungen.SiteUrl);
        Assert.Equal(["06:50", "12:50"], bound.Unterhalt.ZeitenListe());
    }

    // ---------------------------------------------------------------- Punkt 7a

    [Theory]
    [InlineData("2026-12-01T23:00:00Z", "2026-12-02")]   // Winter: 23:00Z = Folgetag CH (Fabio)
    [InlineData("2026-12-01T22:59:00Z", "2026-12-01")]
    [InlineData("2026-07-01T22:00:00Z", "2026-07-02")]   // Sommer: schon 22:00Z
    [InlineData("2026-07-01T21:59:00Z", "2026-07-01")]
    public void Datum_UTC_Wird_Schweizer_Tag(string utc, string tag)
        => Assert.Equal(DateOnly.Parse(tag), ShopfloorUnterhalt.TagSchweiz(utc));

    [Fact]
    public void Stoerungen_Je_Tag_Mit_Filter_Und_Nullen()
    {
        var o = new ShopfloorStoerungenOptions { NurAbteilungen = "TX, DW" };
        var felder = new[]
        {
            new JsonObject { ["Datum"] = "2026-11-30T23:00:00Z", ["Dauer"] = 1.5, ["Abteilung"] = "TX" },     // 01.12.
            new JsonObject { ["Datum"] = "2026-12-01T08:00:00Z", ["Dauer"] = "2,25", ["Abteilung"] = "DW" },  // 01.12.
            new JsonObject { ["Datum"] = "2026-12-01T09:00:00Z", ["Dauer"] = 4, ["Abteilung"] = "SEH" },      // gefiltert
            new JsonObject { ["Datum"] = "2026-12-05T09:00:00Z", ["Dauer"] = 1, ["Abteilung"] = "TX" },       // Samstag mit Stoerung
            new JsonObject { ["Dauer"] = 1, ["Abteilung"] = "TX" },                                            // ohne Datum
            new JsonObject { ["Datum"] = "2026-10-01T09:00:00Z", ["Dauer"] = 1, ["Abteilung"] = "TX" }        // ausserhalb
        };
        var tage = ShopfloorUnterhalt.Stoerungen(felder, o, new DateOnly(2026, 11, 30), new DateOnly(2026, 12, 7), out var detail);
        var je = tage.ToDictionary(t => t["day"]!.GetValue<string>(), t => t["werte"]!["unterhalt"]!);
        Assert.Equal(2, je["2026-12-01"]!["stoerungen"]!.GetValue<int>());
        Assert.Equal(3.75m, je["2026-12-01"]!["stoer_dauer"]!.GetValue<decimal>());
        Assert.Equal(0, je["2026-11-30"]!["stoerungen"]!.GetValue<int>());   // Arbeitstag ohne Stoerung = 0
        Assert.True(je.ContainsKey("2026-12-05"));                           // Samstag nur, weil dort eine Stoerung ist
        Assert.False(je.ContainsKey("2026-12-06"));                          // Sonntag ohne Stoerung fehlt
        Assert.Equal(1, detail["gefiltert"]!.GetValue<int>());
        Assert.Equal(1, detail["ohne_datum"]!.GetValue<int>());
        Assert.Equal(1, detail["ausserhalb_zeitraum"]!.GetValue<int>());
    }

    // ---------------------------------------------------------------- Punkt 7b

    [Fact]
    public void Operations1_Offen_Nur_Fabios_Status()
    {
        var antwort = JsonNode.Parse("""
        {"data":[
          {"id":1,"status":"not-started"},{"id":2,"status":"in-progress"},{"id":3,"status":"paused"},{"id":4,"status":"PROBLEM"},
          {"id":5,"status":"scheduled"},{"id":6,"status":"in-edit"},{"id":7,"status":"done"},{"id":8,"status":"cancelled"},
          {"id":9,"status":"in_progress"}],
         "links":{"next":"orders?page=2"}}
        """);
        var e = ShopfloorUnterhalt.Eintraege(antwort, "");
        Assert.Equal(9, e.Count);
        var (offen, _, je) = ShopfloorUnterhalt.OffeneInstandhaltungen(e, new ShopfloorOperations1Options { StatusFeld = "status" });
        Assert.Equal(5, offen);
        Assert.Equal(1, je["done"]!.GetValue<int>());
        Assert.Equal("https://api.operations1.app/tenants/trafag/orders?page=2",
            ShopfloorUnterhalt.NaechsteSeite(antwort, "https://api.operations1.app/tenants/trafag"));
    }

    [Fact]
    public void Operations1_Statusfeld_Verschachtelt_Und_Liste_Direkt()
    {
        var antwort = JsonNode.Parse("""[{"state":{"key":"paused"}},{"state":{"name":"done"}}]""");
        var e = ShopfloorUnterhalt.Eintraege(antwort, "");
        var (offen, _, _) = ShopfloorUnterhalt.OffeneInstandhaltungen(e, new ShopfloorOperations1Options { StatusFeld = "state" });
        Assert.Equal(1, offen);
        Assert.Null(ShopfloorUnterhalt.NaechsteSeite(antwort, "https://x"));
        var mitFeld = ShopfloorUnterhalt.Eintraege(JsonNode.Parse("""{"result":{"orders":[{"status":"problem"}]}}"""), "result.orders");
        Assert.Single(mitFeld);
    }

    // ---------------------------------------------------------------- Sammelmail B1: ueberfaellige Auftraege

    [Fact]
    public void Forecast_Liest_Ueberfaellige_Bis_60_Tage()
    {
        Assert.Equal(60, new ShopfloorOptions().ForecastRueckTage);
        var rows = Rows("""
        [{"Aufnr":"1","Datum":"20261015","Typ":"FE"},{"Aufnr":"2","Datum":"20261201","Typ":"PA"},
         {"Aufnr":"3","Datum":"20261202","Typ":"FE"},{"Aufnr":"4","Datum":"00000000"},{"Aufnr":"5","Datum":"20261220"}]
        """);
        var vor = ShopfloorSapSync.VorHeute(rows, new DateOnly(2026, 12, 2)).Select(x => x.GetProperty("Aufnr").GetString()).ToList();
        Assert.Equal(["1", "2"], vor);   // heute und spaeter kommen aus dem Aufruf ab heute, ohne Datum faellt weg
        var orderRows = ShopfloorSapSync.OrderRows(ShopfloorSapSync.VorHeute(rows, new DateOnly(2026, 12, 2)), new DateOnly(2026, 12, 30));
        Assert.Equal("2026-10-15", orderRows[0]!["day"]!.GetValue<string>());
    }

    // ---------------------------------------------------------------- Sammelmail B2: Rueckstandslisten Stammfelder

    [Fact]
    public void Rueckstand_Fuellt_Stammfelder_Nur_Wenn_Leer()
    {
        var p = new ShopfloorSapKdTermin.Position("419371", "10", "1200", "47110", "NAT 8252", 30, "2026-12-01", "", "2026-12-10", 30, 30, "E",
            [new("FA", "1241683", 10, "2026-12-04", "2026-12-07", ""), new("FA", "1241690", 20, "2026-12-09", "2026-12-11", "")],
            [new("PA", "9000001", 5, "2026-12-20", "2026-12-22", "E")]) { Kunde = "Muster AG" };
        var neu = ShopfloorSapKdTermin.Felder("rs_tx", p, null, false);
        Assert.Equal("47110", neu["vknr"]!.GetValue<string>());
        Assert.Equal("NAT 8252", neu["typencode"]!.GetValue<string>());
        Assert.Equal(30, neu["bestellmenge"]!.GetValue<int>());
        Assert.Equal("Muster AG", neu["kunde"]!.GetValue<string>());
        Assert.Equal("2026-12-09", neu["eckendtermin"]!.GetValue<string>());   // spaetester FA-Endtermin, Planauftrag zaehlt nicht

        var bestehend = new JsonObject { ["vknr"] = "von Hand", ["kunde"] = "Kunde aus Excel", ["bestellmenge"] = 12 };
        var lauf = ShopfloorSapKdTermin.Felder("rs_tx", p, bestehend, true);
        Assert.False(lauf.ContainsKey("vknr"));
        Assert.False(lauf.ContainsKey("kunde"));
        Assert.False(lauf.ContainsKey("bestellmenge"));
        Assert.True(lauf.ContainsKey("typencode"));
        Assert.True(lauf.ContainsKey("liefer_sap"));

        // ohne Name1 im Set (heutiger Stand) und ohne FA: kein Kunde, kein Eckendtermin
        var lager = p with { Sobkz = "", Fa = [], Pa = [] };
        var f2 = ShopfloorSapKdTermin.Felder("rs_seh", lager with { Kunde = "" }, null, false);
        Assert.False(f2.ContainsKey("kunde"));
        Assert.False(f2.ContainsKey("eckendtermin"));

        var js = File.ReadAllText(Path.Combine(ShopfloorTestEnv.ProjectRoot, "wwwroot", "shopfloor", "app.js"));
        Assert.Contains("const kdMod = k => KD_MODS.includes(k) || /^rs_/.test(k);", js);
    }

    [Fact]
    public void Kundenname_Aus_Name1()
    {
        var rows = Rows("""[{"Typ":"KD","Vbeln":"419371","Posnr":"000010","Matnr":"47110","Name1":"Muster AG","Kwmeng":"30"}]""");
        var p = ShopfloorSapKdTermin.Parse(rows, ["F"]).Single().Value;
        Assert.Equal("Muster AG", p.Kunde);
    }

    // ---------------------------------------------------------------- Schreiben: Handwerte bleiben

    [Fact]
    public void Quelle_Ersetzt_Nur_Eigene_Werte()
    {
        var computed = new JsonObject
        {
            ["day"] = "2026-12-02",
            ["werte"] = new JsonObject { ["unterhalt"] = new JsonObject { ["stoerungen"] = 3, ["stoer_dauer"] = 2.5m, ["ih_offen"] = 7 } }
        };
        var bestehend = new JsonObject
        {
            ["data"] = new JsonObject { ["stoerungen"] = 1, ["stoer_dauer"] = 9, ["ih_offen"] = 4 },
            ["meta"] = new JsonObject
            {
                ["stoerungen"] = new JsonObject { ["src"] = "SHAREPOINT" },
                ["ih_offen"] = new JsonObject { ["src"] = "SAP" }
            }
        };
        var (items, skipped) = ShopfloorSapMengen.BuildItems(computed, _ => bestehend, quelle: ShopfloorUnterhalt.QuelleSharePoint);
        var fields = items.Single()!["fields"]!.AsObject();
        Assert.True(fields.ContainsKey("stoerungen"));        // eigener Wert wird ersetzt
        Assert.False(fields.ContainsKey("stoer_dauer"));      // Handwert bleibt
        Assert.False(fields.ContainsKey("ih_offen"));         // fremde Quelle gilt als Handwert
        Assert.Equal(2, skipped.Count);
        // Standard bleibt SAP
        var (sapItems, _) = ShopfloorSapMengen.BuildItems(computed, _ => bestehend);
        Assert.True(sapItems.Single()!["fields"]!.AsObject().ContainsKey("ih_offen"));
    }
}
