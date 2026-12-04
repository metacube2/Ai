using System.Text.Json.Nodes;
using TrafagSalesExporter.Services.Shopfloor;

namespace TrafagSalesExporter.Tests;

/// <summary>Operations1 (Shopfloor Punkt 7b): Vorgaben aus der Mail zum API-Benutzer API_User_Shopfloor vom 04.12.2026.</summary>
public class ShopfloorOperations1Tests
{
    [Fact]
    public void Vorgaben_Passen_Zur_Mail_Vom_04_12()
    {
        var o = new ShopfloorOperations1Options();
        Assert.Equal("2026-10-19", o.AcceptVersion);                        // Header accept-version
        Assert.Equal("orders", o.OrdersPfad);                               // GET /orders
        Assert.EndsWith("/tenants/trafag", o.BaseUrl);                      // Tenant trafag
        Assert.Equal("not-started,in-progress,paused,problem", o.OffenStatus);   // scheduled zaehlt nicht
        Assert.True(o.PauseMs * 49 / 1000.0 >= 60.0 * 49 / 100 - 0.001);   // hoechstens 100 Anfragen pro Minute bei 50 Seiten
        Assert.False(o.Enabled);
        Assert.Equal(string.Empty, o.Token);                                // Token nur auf dem Server
        Assert.Equal("state", o.StatusFeld);                                // Vorschau 04.12.: Orders und Reports liefern state
        Assert.Equal(200, o.PageSize);                                      // API-Doku: pageSize 10 bis 200
        Assert.Equal("archived", o.ArchivFeld);
        Assert.False(o.HandwerteUeberschreiben);                            // nur per Server-Schalter (Freigabe Ingo 04.12.)
    }

    [Fact]
    public void SeitenUrl_Mit_PageIndex_Und_Wiederholtem_States()
    {
        var u = ShopfloorUnterhalt.SeitenUrl("https://api.operations1.app/tenants/trafag/", "/orders", 200, 2, ["not-started", "in-progress"]);
        Assert.Equal("https://api.operations1.app/tenants/trafag/orders?pageSize=200&pageIndex=2&states=not-started&states=in-progress", u);
        Assert.Equal("https://x/reports?a=1&pageSize=10&pageIndex=0", ShopfloorUnterhalt.SeitenUrl("https://x", "reports?a=1", 10, 0, []));
    }

    [Fact]
    public void Archivierte_Offene_Zaehlen_Separat_Nicht_In_Ih_Offen()
    {
        var e = new List<JsonObject>
        {
            new() { ["state"] = "not-started", ["archived"] = false },
            new() { ["state"] = "paused" },
            new() { ["state"] = "problem", ["archived"] = true },
            new() { ["state"] = "done", ["archived"] = true },          // nicht offen: weder noch
            new() { ["state"] = "scheduled" }
        };
        var (offen, arch, je) = ShopfloorUnterhalt.OffeneInstandhaltungen(e, new ShopfloorOperations1Options());
        Assert.Equal(2, offen);
        Assert.Equal(1, arch);
        Assert.Equal(1, je["scheduled"]!.GetValue<int>());
    }

    [Fact]
    public void Faellig_Feld_Zaehlt_Nur_Bis_Heute_Und_Teilt_Auf()
    {
        var e = new List<JsonObject>
        {
            new() { ["state"] = "not-started", ["startDate"] = "2026-12-03T07:00:00Z", ["dueDate"] = "2026-12-10" },
            new() { ["state"] = "in-progress", ["startDate"] = "2026-12-03T23:30:00Z" },                  // Schweiz 04.12. = heute
            new() { ["state"] = "not-started", ["startDate"] = "2026-12-20T07:00:00Z" },                  // spaeter
            new() { ["state"] = "not-started" },                                                          // ohne Datum
            new() { ["state"] = "paused", ["startDate"] = "2026-12-01", ["archived"] = true },            // archiviert separat
            new() { ["state"] = "done", ["startDate"] = "2026-12-01" }
        };
        var heute = new DateOnly(2026, 12, 4);
        var o = new ShopfloorOperations1Options();
        Assert.Equal(string.Empty, o.FaelligFeld);
        Assert.Equal(4, ShopfloorUnterhalt.OffeneInstandhaltungen(e, o, heute).Offen);
        o.FaelligFeld = "startDate";
        var (offen, arch, _) = ShopfloorUnterhalt.OffeneInstandhaltungen(e, o, heute);
        Assert.Equal(2, offen);
        Assert.Equal(1, arch);
        var a = ShopfloorUnterhalt.FaelligAufteilung(e, o, heute, "startDate", "dueDate");
        Assert.Equal(1, a["startDate"]!["vor_heute"]!.GetValue<int>());
        Assert.Equal(1, a["startDate"]!["heute"]!.GetValue<int>());
        Assert.Equal(1, a["startDate"]!["spaeter"]!.GetValue<int>());
        Assert.Equal(1, a["startDate"]!["ohne"]!.GetValue<int>());
        Assert.Equal(3, a["dueDate"]!["ohne"]!.GetValue<int>());
        o.FaelligModus = "heute";                                                // Entscheid Ingo 04.12.: nur heute faellige
        Assert.Equal(1, ShopfloorUnterhalt.OffeneInstandhaltungen(e, o, heute).Offen);
        Assert.Equal(0, ShopfloorUnterhalt.OffeneInstandhaltungen(e, o, heute).Archiviert);
    }

    [Fact]
    public void Wartungen_Nach_Fabios_Regel_04_12()
    {
        var r = new List<JsonObject>
        {
            new() { ["state"] = "done", ["orderId"] = "o1", ["localeCode"] = "de", ["updatedAt"] = "2026-11-30T23:30:00Z" },   // CH, 01.12. Schweizer Zeit
            new() { ["state"] = "done", ["orderId"] = "o2", ["localeCode"] = "cs", ["updatedAt"] = "2026-12-01T08:00:00Z" },   // CZ separat
            new() { ["state"] = "done", ["localeCode"] = "de", ["updatedAt"] = "2026-12-01T08:00:00Z" },                       // ohne Order
            new() { ["state"] = "paused", ["orderId"] = "o3", ["updatedAt"] = "2026-12-01T08:00:00Z" },                        // nicht erledigt
            new() { ["state"] = "done", ["orderId"] = "o4", ["updatedAt"] = "2026-12-01T08:00:00Z", ["createdByUserName"] = "Dummy" },
            new() { ["state"] = "done", ["orderId"] = "o5", ["updatedAt"] = "2026-12-02T08:00:00Z", ["updatedByUserName"] = "dummy test" }
        };
        var o = new ShopfloorOperations1Options();
        Assert.False(o.WartungenEnabled);
        var tage = ShopfloorUnterhalt.Wartungen(r, o, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 2));
        Assert.Equal(2, tage.Count);
        var t1 = tage[0]["werte"]!["unterhalt"]!;
        Assert.Equal("2026-12-01", tage[0]["day"]!.GetValue<string>());
        Assert.Equal(1, t1["vih_anz"]!.GetValue<int>());
        Assert.Equal(1, t1["vih_anz_cz"]!.GetValue<int>());
        Assert.Equal(0, tage[1]["werte"]!["unterhalt"]!["vih_anz"]!.GetValue<int>());
    }

    [Fact]
    public void Reports_Auswertung_Ohne_Namen_Mit_Monatszaehlung()
    {
        var r = new List<JsonObject>
        {
            new() { ["state"] = "done", ["orderId"] = "o1", ["localeCode"] = "de", ["updatedAt"] = "2026-11-30T23:30:00Z",
                    ["createdAt"] = "2026-11-10T08:00:00Z", ["cycleTime"] = 3600, ["createdByUserName"] = "Muster" },
            new() { ["state"] = "done", ["localeCode"] = "cs", ["updatedAt"] = "2026-11-05T08:00:00Z", ["createdByUserName"] = "Dummy" },
            new() { ["state"] = "in-progress", ["orderId"] = "o2", ["updatedAt"] = "2026-11-06T08:00:00Z", ["archived"] = true }
        };
        var a = ShopfloorUnterhalt.ReportsAuswertung(r, new ShopfloorOperations1Options(), new DateOnly(2026, 11, 1));
        Assert.Equal(3, a["gesamt"]!.GetValue<int>());
        Assert.Equal(2, a["je_state"]!["done"]!.GetValue<int>());
        Assert.Equal(2, a["mit_order"]!.GetValue<int>());
        Assert.Equal(1, a["dummy_treffer"]!["createdByUserName"]!.GetValue<int>());
        Assert.Equal(1, a["archiviert"]!.GetValue<int>());
        // 30.11. 23:30Z ist in der Schweiz schon der 01.12.: faellt aus November heraus
        Assert.Equal(2, a["monat_alle_zustaende"]!["updatedAt"]!.GetValue<int>());
        Assert.Equal(0, a["monat_done_mit_order"]!["updatedAt"]!.GetValue<int>());
        Assert.Equal(1, a["monat_done_mit_order"]!["createdAt"]!.GetValue<int>());
        Assert.DoesNotContain("Muster", a.ToJsonString());               // keine Personennamen in der Ausgabe
        Assert.DoesNotContain("Dummy", a.ToJsonString());
    }
}
