using System.Text.Json;
using System.Text.Json.Nodes;
using TrafagSalesExporter.Services.Shopfloor;

namespace TrafagSalesExporter.Tests;

public sealed class ShopfloorSapSyncTests
{
    private static List<JsonElement> Rows(string json)
        => JsonDocument.Parse(json).RootElement.EnumerateArray().Select(e => e.Clone()).ToList();

    [Fact]
    public void Zd05_Zeilen_Wie_Der_Excel_Import()
    {
        var rows = ShopfloorSapSync.Zd05Rows(Rows("""
            [{"Werks":"1100","Matnr":"B44222","Dispo":"003","Maktx":"PCBA","Udek":"20261023","Dismm":"Z2","Lzcode":"N0X0","VerbrWbz":5203,"SibeOpt":0,"SibeAkt":0,"AntPlan":176,"Tendenz":"G"},
             {"Werks":"1100","Matnr":"000000000000063500","Dispo":"001","Maktx":"X","Udek":"00000000","Dismm":"PD","Lzcode":"","VerbrWbz":"12","SibeOpt":3,"SibeAkt":5,"AntPlan":0,"Tendenz":"R"}]
            """));

        Assert.Equal(2, rows.Count);
        var first = (JsonObject)rows[0]!;
        Assert.Equal("B44222", (string?)first["material"]);
        Assert.Equal("2026-10-23", (string?)first["unterdeck"]);
        Assert.Equal("Z2", (string?)first["dmk"]);
        Assert.Equal(5203, (int)first["verbr_wbz"]!);
        Assert.Equal(176, (int)first["ant_plan"]!);
        var second = (JsonObject)rows[1]!;
        Assert.Equal("63500", (string?)second["material"]);
        Assert.Equal("", (string?)second["unterdeck"]);
        Assert.Equal(12, (int)second["verbr_wbz"]!);
    }

    [Fact]
    public void Auftraege_Fuer_Den_Forecast_Bis_Zum_Horizont()
    {
        var rows = ShopfloorSapSync.OrderRows(Rows("""
            [{"Aufnr":"0002360008","Typ":"PA","Werks":"1100","Datum":"20261013","Matnr":"000000000000063500","Dispo":"EL2","Menge":60,"Meins":"ST"},
             {"Aufnr":"000001234567","Typ":"FE","Werks":"1100","Datum":"20261201","Matnr":"64494","Dispo":"EK1","Menge":10,"Meins":"ST"}]
            """), new DateOnly(2026, 11, 10));

        var only = Assert.Single(rows);
        var o = (JsonObject)only!;
        Assert.Equal("2026-10-13", (string?)o["day"]);
        Assert.Equal("2360008", (string?)o["auftrag"]);
        Assert.Equal("63500", (string?)o["material"]);
        Assert.Equal("EL2", (string?)o["disponent"]);
        Assert.Equal(60, (int)o["menge"]!);
    }

    [Fact]
    public void Abgleich_Nur_An_Werktagen_Und_Einmal_Je_Zeitpunkt()
    {
        var times = new[] { "05:45", "12:45" };
        var mittwoch = new DateTime(2026, 10, 7, 13, 0, 0);
        Assert.Equal(new DateTime(2026, 10, 7, 12, 45, 0), ShopfloorSapSync.DueSlot(times, mittwoch, DateTime.MinValue));
        Assert.Null(ShopfloorSapSync.DueSlot(times, mittwoch, new DateTime(2026, 10, 7, 12, 45, 0)));
        Assert.Null(ShopfloorSapSync.DueSlot(times, new DateTime(2026, 10, 10, 13, 0, 0), DateTime.MinValue));
        Assert.Null(ShopfloorSapSync.DueSlot(times, new DateTime(2026, 10, 7, 5, 0, 0), DateTime.MinValue));
    }

    [Fact]
    public void Zd05_Hat_Eigenen_Zeitpunkt_0645()
    {
        // Fabio 01.12.2026: ZD05 kurz vor Marcos Lauf um etwa 06:50, nicht mehr um 04:00
        var o = new ShopfloorOptions();
        Assert.Equal(["06:45"], o.Zd05SyncTimes);
        var montag = new DateTime(2026, 12, 7, 6, 46, 0);
        Assert.Equal(new DateTime(2026, 12, 7, 6, 45, 0), ShopfloorSapSync.DueSlot(o.Zd05SyncTimes, montag, DateTime.MinValue));
        Assert.Null(ShopfloorSapSync.DueSlot(o.Zd05SyncTimes, new DateTime(2026, 12, 7, 6, 44, 0), DateTime.MinValue));
    }

    [Theory]
    [InlineData("CoPaSumSet", "T76K912866")]
    [InlineData("ShopRmSet", "T76K912740 + T76K912738")]
    [InlineData("ShopProdSet", "T76K912740 + T76K912738")]
    [InlineData("ShopZd05Set", "T76K912718")]
    [InlineData("ShopAufSet", "T76K912718")]
    public void NotFound_Hint_Names_The_Transport_Of_The_Requested_Set(string set, string transport)
    {
        // Bis 2026-11-10 nannte der Hinweis bei jedem 404 die Auftraege von ShopRm/ShopProd, auch fuer CoPaSumSet.
        var hint = ShopfloorSapSync.NotFoundHint(set);

        Assert.Contains(transport, hint);
        // Zweite uebliche Ursache nach einem Import: der Gateway-Cache.
        Assert.Contains("Gateway-Cache", hint);
        if (set == "CoPaSumSet")
            Assert.DoesNotContain("T76K912740", hint);
        // VZ/VR aendern nur die Datenmethode von ShopAufSet und koennen keinen 404 ausloesen.
        Assert.DoesNotContain("T76K912797", hint);
        Assert.DoesNotContain("T76K912860", hint);
    }

    [Fact]
    public async Task Zd05_Ein_Fehler_Je_Disponent_Bricht_Nicht_Ab_Und_Wird_Gemeldet()
    {
        // Bis 2026-11-27 brach ein Fehler bei einem Disponenten den ganzen SAP-Abgleich ab (auch Forecast, Mengen, Verkauf).
        var gelesen = new List<string>();
        Task<List<JsonElement>> Lesen(string dispo)
        {
            gelesen.Add(dispo);
            if (dispo == "005") throw new HttpRequestException("500 Internal Server Error");
            return Task.FromResult(Rows($$"""[{"Matnr":"M{{dispo}}"}]"""));
        }

        var (rows, fehler) = await ShopfloorSapSync.ReadZd05Async(["001", " 003 ", "", "001", "005", "006"], Lesen, CancellationToken.None);

        // Leer und doppelt uebersprungen (die Konfigurationsbindung kann Listen an die Codevorgabe anhaengen).
        Assert.Equal(["001", "003", "005", "006"], gelesen);
        Assert.Equal(["M001", "M003", "M006"], rows.Select(r => r.GetProperty("Matnr").GetString()));
        var f = Assert.Single(fehler);
        Assert.Equal("005", f.Dispo);
        Assert.Contains("500", f.Meldung);
    }

    [Fact]
    public async Task Zd05_Abbruch_Bleibt_Ein_Abbruch()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ShopfloorSapSync.ReadZd05Async(["001"],
            _ => Task.FromException<List<JsonElement>>(new OperationCanceledException(cts.Token)), cts.Token));
    }

    [Fact]
    public void Zd05_Disponenten_001_Bis_006()
    {
        // Entscheid Fabio/Marco 27.11.2026 (Punkt 12), wirksam nach T76K912964 in P76.
        string[] soll = ["001", "002", "003", "004", "005", "006"];
        Assert.Equal(soll, new ShopfloorOptions().Zd05Dispo);
        var appsettings = JsonNode.Parse(File.ReadAllText(Path.Combine(ShopfloorTestEnv.ProjectRoot, "appsettings.json")))!["Shopfloor"]!;
        Assert.Equal(soll, appsettings["Zd05Dispo"]!.AsArray().Select(n => (string?)n));
    }

    [Fact]
    public void NotFound_Hint_For_An_Unknown_Set_Names_No_Transport()
    {
        var hint = ShopfloorSapSync.NotFoundHint("C_SALESANALYTICSQRY_1(P_DisplayCurrency='CHF')/Results");

        Assert.DoesNotContain("T76K", hint);
        Assert.Contains("Gateway-Cache", hint);
    }
}
