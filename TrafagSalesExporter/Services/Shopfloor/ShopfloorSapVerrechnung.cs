using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace TrafagSalesExporter.Services.Shopfloor;

/// <summary>
/// Operations (Shopfloor), 2026-12-02, Mail Fabio Palma vom 02.12. Punkt 8: Verkauf „Verrechnung bis morgen“ = Wert, der bis zum
/// naechsten Arbeitstag effektiv fakturiert wird. Definition Fabio (in P76 geprueft):
/// <list type="bullet">
/// <item>Transporte mit Gesamtstatus „disponiert“ (VTTK-STTRG = 1, STDIS = X, noch nicht abgefertigt); ueber VTTP die Lieferungen,
/// davon die Positionen mit LIPS-FKSTA ungleich C. Das liefert das Set <see cref="Set"/> (ZPOWERBI_EINKAUF_SRV) je Lieferposition.</item>
/// <item>Wert anteilig aus dem Auftrag: VBAP-NETWR / KWMENG x LIPS-LFIMG, in CHF zum Tageskurs (Kurstyp M); rechnet SAP (WertChf).</item>
/// <item>Ohne Intercompany CZ: Auftraggeber 24687 und 301497 (<see cref="ShopfloorOptions.VerrechnungOhneKunden"/>), filtert das Board.</item>
/// <item>Kein Ziel, keine Ampel, nur die Zahl. Stand beim SAP-Abruf, geschrieben auf den Abfragetag (spaeterer Lauf ersetzt).</item>
/// </list>
/// Chargensplit: Hat eine Position Unterpositionen (UECHA = ihre POSNR), zaehlen nur die Unterpositionen, damit nichts doppelt kommt.
/// Kontrolle Fabio P76 02.12.2026 11:00: rund 374'000 CHF in 55 Lieferungen. Doku: docs/SHOPFLOOR_2026-10-07.md Abschnitt 33.
/// </summary>
public static class ShopfloorSapVerrechnung
{
    public const string Set = "ShopVerrSet";
    public const string Feld = "verrechnung_morgen";

    /// <summary>Transport des Sets in T76 (fuer den 404-Hinweis).</summary>
    public const string Transport = "TRANSPORT_OFFEN";

    /// <summary>Werte fuer den Abfragetag aus den Zeilen von ShopVerrSet. Schreibt nichts.</summary>
    public static JsonObject Compute(DateOnly day, IReadOnlyList<JsonElement> rows, IReadOnlyCollection<string> ohneKunden)
    {
        var ohne = new HashSet<string>(ohneKunden.Select(Kunde), StringComparer.Ordinal);
        // Hauptpositionen mit Chargen-Unterpositionen (Lieferung, POSNR der Hauptposition)
        var mitUnterpositionen = rows
            .Where(r => Posnr(Text(r, "Uecha")) is { Length: > 0 } u && u != "000000")
            .Select(r => (Text(r, "Vbeln"), Posnr(Text(r, "Uecha"))))
            .ToHashSet();
        decimal summe = 0m;
        var lieferungen = new Dictionary<string, decimal>(StringComparer.Ordinal);
        int positionen = 0, ic = 0, hauptpos = 0, ohneKurs = 0, fakturiert = 0;
        decimal icWert = 0m;
        foreach (var r in rows)
        {
            var vbeln = Text(r, "Vbeln");
            if (Text(r, "Fksta") == "C")
            {
                fakturiert++;
                continue;
            }
            if (mitUnterpositionen.Contains((vbeln, Posnr(Text(r, "Posnr")))))
            {
                hauptpos++;
                continue;
            }
            var wert = Dec(r, "WertChf");
            if (ohne.Contains(Kunde(Text(r, "Kunag"))))
            {
                ic++;
                icWert += wert;
                continue;
            }
            if (Dec(r, "Kurs") == 0m && Dec(r, "Wert") != 0m)
                ohneKurs++;
            positionen++;
            summe += wert;
            lieferungen[vbeln] = lieferungen.GetValueOrDefault(vbeln) + wert;
        }
        var liste = new JsonArray();
        foreach (var (vbeln, wert) in lieferungen.OrderByDescending(x => x.Value))
            liste.Add(new JsonObject { ["lieferung"] = vbeln, ["chf"] = Round(wert) });
        return new JsonObject
        {
            ["day"] = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["zeilen"] = rows.Count,
            ["werte"] = new JsonObject { ["verkauf"] = new JsonObject { [Feld] = Round(summe) } },
            ["detail"] = new JsonObject
            {
                ["lieferungen"] = lieferungen.Count,
                ["positionen"] = positionen,
                ["ohne_ic_positionen"] = ic,
                ["ohne_ic_chf"] = Round(icWert),
                ["hauptpositionen_chargensplit"] = hauptpos,
                ["fakturiert_uebersprungen"] = fakturiert,
                ["ohne_kurs"] = ohneKurs,
                ["je_lieferung"] = liste
            }
        };
    }

    /// <summary>Kundennummer ohne fuehrende Nullen (SAP liefert KUNNR 10-stellig).</summary>
    public static string Kunde(string kunnr) => kunnr.Trim().TrimStart('0');

    private static string Posnr(string posnr)
    {
        var s = posnr.Trim();
        return s.Length is > 0 and < 6 && s.All(char.IsAsciiDigit) ? s.PadLeft(6, '0') : s;
    }

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static string Text(JsonElement x, string name)
        => x.TryGetProperty(name, out var v)
            ? v.ValueKind switch
            {
                JsonValueKind.String => v.GetString()?.Trim() ?? string.Empty,
                JsonValueKind.Number => v.GetRawText(),
                _ => string.Empty
            }
            : string.Empty;

    private static decimal Dec(JsonElement x, string name)
        => x.TryGetProperty(name, out var v)
            ? v.ValueKind switch
            {
                JsonValueKind.Number when v.TryGetDecimal(out var d) => d,
                JsonValueKind.String when decimal.TryParse(v.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var s) => s,
                _ => 0m
            }
            : 0m;
}
