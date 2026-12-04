using ClosedXML.Excel;
using TrafagSalesExporter.Services.Shopfloor;

namespace TrafagSalesExporter.Tests;

/// <summary>Abwesenheiten aus den Abwesenheitslisten PPA (Regel 04.12.2026). Erfundene Liste, keine echten Personen.</summary>
public class ShopfloorAbwesenheitTests
{
    /// <summary>Blatt wie die echten Listen: Zeile 1 Monat, Zeile 4 Tag, ab Zeile 10 Personen, darunter Summenzeile ohne Namen,
    /// Legende und #REF!-Block. Spalte D = 30.11.2026 (Mo), E bis I = 01. bis 05.12.2026 (Di bis Sa).</summary>
    private static XLWorkbook Liste()
    {
        var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("Januar - Dezember 26");
        ws.Cell(1, 1).Value = "Jahr 2026";
        ws.Cell(1, 3).Value = new DateTime(2026, 11, 1);
        ws.Cell(4, 3).Value = 29;
        ws.Cell(4, 4).Value = 30;
        ws.Cell(1, 5).Value = new DateTime(2026, 12, 1);
        for (var i = 0; i < 5; i++)
            ws.Cell(4, 5 + i).Value = i + 1;
        ws.Cell(8, 1).Value = "Name / Vorname";
        void P(int z, string name, params string[] codes)
        {
            ws.Cell(z, 1).Value = name;
            for (var i = 0; i < codes.Length; i++)
                if (codes[i].Length > 0)
                    ws.Cell(z, 4 + i).Value = codes[i];
        }
        //            Mo 30.11. Di 01. Mi 02. Do 03. Fr 04. Sa 05.
        P(10, "Person A", "", "s2", "1", "Kr", "KV", "s1");
        P(11, "Person B", "S1", "1p", "Ko", "NA", "ts", "");
        P(12, "Person C", "SEH", "TR5", "SEH", "s3", "0.5", "");
        P(15, "Person F", "", "", "", "xyz", "", "");               // Fuellzeile mit unbekanntem Code
        P(13, "Person D", "HG", "M", "A", "S", "kr", "");
        ws.Cell(14, 4).Value = 12;                                  // Summenzeile ohne Namen
        ws.Cell(16, 1).Value = "Abwesenheitsbezeichnung:";
        P(20, "Person E", "1", "1", "1", "1", "1", "1");            // unter der Legende: nicht lesen
        return wb;
    }

    [Fact]
    public void Liest_Personen_Bis_Zur_Legende_Und_Bucht_Nach_Regel()
    {
        using var wb = Liste();
        var l = ShopfloorAbwesenheit.Lies(wb, "Januar - Dezember 26", 2026);
        Assert.Equal(5, l.Personen);
        Assert.Equal([new DateOnly(2026, 11, 30), new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 2), new DateOnly(2026, 12, 3),
            new DateOnly(2026, 12, 4)], l.Tage.Keys);                   // Samstag 05.12. und 29.11. (So) fehlen
        var mo = l.Tage[new DateOnly(2026, 11, 30)];
        Assert.Equal((4.0, 0.0, 0.0, 0.0), (mo.Ma1, mo.Ma2, mo.Frei, mo.Krank)); // leer, S1, HG = Schicht 1; SEH ausgeliehen
        Assert.Equal("1 MA in SEH", ShopfloorAbwesenheit.Kommentar(mo));
        var di = l.Tage[new DateOnly(2026, 12, 1)];
        Assert.Equal((1.0, 1.0, 2.0, 0.0), (di.Ma1, di.Ma2, di.Frei, di.Krank));
        var mi = l.Tage[new DateOnly(2026, 12, 2)];
        Assert.Equal((1.0, 0.0, 3.0, 0.0), (mi.Ma1, mi.Ma2, mi.Frei, mi.Krank));
        var dO = l.Tage[new DateOnly(2026, 12, 3)];
        Assert.Equal((0.0, 0.0, 1.0, 1.0), (dO.Ma1, dO.Ma2, dO.Frei, dO.Krank)); // NA zaehlt nicht
        Assert.Equal(1.0, dO.Ma3);                                               // s3 = Schicht 3 Nacht
        Assert.Equal(1, dO.Unbekannt["xyz"]);
        var fr = l.Tage[new DateOnly(2026, 12, 4)];
        Assert.Equal((2.0, 0.0, 1.0, 1.0), (fr.Ma1, fr.Ma2, fr.Frei, fr.Krank)); // Kv und 0.5 je halb, ts nicht, kr klein
        Assert.Equal(1, ShopfloorAbwesenheit.UnbekannteCodes(l)["xyz"]!.GetValue<int>());
    }

    [Fact]
    public void Zeile_Mit_Ref_Wird_Uebersprungen()
    {
        using var wb = Liste();
        wb.Worksheet(1).Cell(11, 6).Value = "#REF!";
        var l = ShopfloorAbwesenheit.Lies(wb, "Januar - Dezember 26", 2026);
        Assert.Equal(4, l.Personen);
        Assert.Equal(1, l.ZeilenMitRef);
    }

    [Fact]
    public void Werte_Nur_Im_Zeitraum_Und_Kommentar_Nur_Bei_Ausleihe()
    {
        using var wb = Liste();
        var l = ShopfloorAbwesenheit.Lies(wb, "Januar - Dezember 26", 2026);
        var w = ShopfloorAbwesenheit.Werte("tx", l, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 2));
        Assert.Equal(2, w.Count);
        var di = w[0]["werte"]!["tx"]!;
        Assert.Equal("1 MA in TR5", di["bemerkungen"]!.GetValue<string>());
        Assert.Equal(1.0, di["ma2"]!.GetValue<double>());
        Assert.Equal(0.0, di["ma3"]!.GetValue<double>());                     // TX hat Schicht 3
        Assert.Null(ShopfloorAbwesenheit.Werte("seh", l, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 1))[0]["werte"]!["seh"]!["ma3"]);
        Assert.Equal("1 MA in SEH", w[1]["werte"]!["tx"]!["bemerkungen"]!.GetValue<string>());
        var o = new ShopfloorAbwesenheitOptions();
        Assert.False(o.Enabled);
        Assert.DoesNotContain(o.Dateien.Values, d => d.Contains("Kopie", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(["seh", "tr5", "tx", "dw"], o.Dateien.Keys.OrderBy(k => k switch { "seh" => 0, "tr5" => 1, "tx" => 2, _ => 3 }));
        Assert.Equal(7, o.TageZurueck);
    }

    [Fact]
    public void Kommentar_Fasst_Mehrere_Abteilungen_Zusammen()
    {
        var t = new ShopfloorAbwesenheit.Tag();
        foreach (var c in new[] { "DW", "dw", "SEH", "TR5" })
            ShopfloorAbwesenheit.Buche(t, c);
        Assert.Equal("2 MA in DW, 1 MA in SEH, 1 MA in TR5", ShopfloorAbwesenheit.Kommentar(t));
        Assert.Equal(0.0, t.Ma1 + t.Ma2 + t.Frei + t.Krank);
    }

    [Fact]
    public void Ausgeliehene_Zaehlen_Als_Fte_In_Der_Ziellinie()
    {
        using var wb = Liste();
        var tx = ShopfloorAbwesenheit.Lies(wb, "Januar - Dezember 26", 2026);
        var ein = ShopfloorAbwesenheit.Ausleihen([tx], ["tx", "seh", "tr5"]);
        Assert.Equal(1.0, ein["seh"][new DateOnly(2026, 11, 30)]);
        Assert.Equal(1.0, ein["tr5"][new DateOnly(2026, 12, 1)]);
        Assert.False(ein.ContainsKey("dw"));                                   // DW nicht gelesen: faellt weg
        var w = ShopfloorAbwesenheit.Werte("seh", tx, new DateOnly(2026, 11, 30), new DateOnly(2026, 12, 1), ein["seh"]);
        Assert.Equal(1.0, w[0]["werte"]!["seh"]!["ma_ein"]!.GetValue<double>());
        Assert.Equal(0.0, w[1]["werte"]!["seh"]!["ma_ein"]!.GetValue<double>());
    }

    [Fact]
    public void Leistung_Aenderung_Steht_Im_Protokoll_Mit_Person()
    {
        using var env = new ShopfloorTestEnv();
        env.Write(con => ShopfloorForecast.SaveSettings(con, "SEH", new System.Text.Json.Nodes.JsonObject { ["leistung"] = 465 }, "teamleiter.a"));
        env.Write(con => ShopfloorForecast.SaveSettings(con, "SEH", new System.Text.Json.Nodes.JsonObject { ["leistung"] = "480" }, "teamleiter.b"));
        var h = env.Write(con => ShopfloorDb.Query(con, "SELECT user, changes FROM history WHERE module='forecast' AND ref='SEH/einstellungen' ORDER BY id"));
        Assert.Equal(2, h.Count);
        Assert.Equal("teamleiter.b", h[1].Str("user"));
        Assert.Contains("465", h[1].Str("changes"));
        Assert.Contains("480", h[1].Str("changes"));
        var fc = env.Write(con => ShopfloorForecast.GetWeek(con, "2026-12-07"));
        Assert.Equal("teamleiter.b", fc["settings"]!["SEH"]!["updated_by"]!.GetValue<string>());
    }
}
