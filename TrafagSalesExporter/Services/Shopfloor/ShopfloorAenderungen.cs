using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;

namespace TrafagSalesExporter.Services.Shopfloor;

/// <summary>
/// Uebersicht „Aenderungen“ ueber alle Seiten (Mail Fabio 27.11.2026 Punkt 15). Quelle ist die Tabelle <c>history</c>, in die das
/// Board jede Aenderung schreibt: Listen (auch Loeschungen als <c>_geloescht</c>), Tageswerte, ZD05-Zeilen (Code, Bemerkung,
/// Liefertermin), Forecast-Planzahlen und seit 30.11.2026 auch die KW-Werte der ZD05 (<c>zd05_week</c>).
/// <list type="bullet">
/// <item>Filter: Zeitraum <c>von</c>/<c>bis</c> (Tage, je einschliesslich; ohne Angabe seit gestern), Seite (<c>module</c>),
/// Benutzer, Quelle (z. B. manuell, SAP, MES, Excel-Import).</item>
/// <item>Neueste zuerst, seitenweise (<c>limit</c> hoechstens 500, <c>offset</c>); <c>total</c> = Treffer insgesamt.</item>
/// <item>Fuer die Filterlisten liefert die Abfrage die vorkommenden Seiten, Benutzer und Quellen im Zeitraum.</item>
/// </list>
/// </summary>
public static class ShopfloorAenderungen
{
    public const int MaxLimit = 500;

    public static JsonObject Query(SqliteConnection con, string? von, string? bis, string? module, string? user, string? source,
        int limit = 200, int offset = 0, DateTime? heute = null)
    {
        var tag = (heute ?? DateTime.Today).Date;
        var vonTag = Tag(von) ?? tag.AddDays(-1).ToString("yyyy-MM-dd");
        var bisTag = Tag(bis) ?? tag.ToString("yyyy-MM-dd");
        if (string.CompareOrdinal(vonTag, bisTag) > 0) (vonTag, bisTag) = (bisTag, vonTag);
        limit = Math.Clamp(limit <= 0 ? 200 : limit, 1, MaxLimit);
        offset = Math.Max(0, offset);

        // ts ist „yyyy-MM-dd HH:mm:ss“: bis einschliesslich = kleiner als der Folgetag
        var bisExkl = DateTime.ParseExact(bisTag, "yyyy-MM-dd", null).AddDays(1).ToString("yyyy-MM-dd");
        var where = new List<string> { "ts >= ?", "ts < ?" };
        var args = new List<object?> { vonTag, bisExkl };
        var basisWhere = string.Join(" AND ", where);
        var basisArgs = args.ToArray();
        if (!string.IsNullOrWhiteSpace(module)) { where.Add("module = ?"); args.Add(module.Trim()); }
        if (!string.IsNullOrWhiteSpace(user)) { where.Add("user = ?"); args.Add(user.Trim()); }
        if (!string.IsNullOrWhiteSpace(source)) { where.Add("source = ?"); args.Add(source.Trim()); }
        var w = string.Join(" AND ", where);

        var total = ShopfloorDb.QueryOne(con, $"SELECT count(*) n FROM history WHERE {w}", args.ToArray())?.Long("n") ?? 0;
        var rows = new JsonArray();
        foreach (var r in ShopfloorDb.Query(con, $"SELECT * FROM history WHERE {w} ORDER BY ts DESC, id DESC LIMIT ? OFFSET ?",
                     [.. args, limit, offset]))
        {
            var changes = SfJson.ParseObject(r.Str("changes"));
            rows.Add(new JsonObject
            {
                ["id"] = r.Long("id"),
                ["ts"] = r.Str("ts"),
                ["user"] = r.Str("user"),
                ["source"] = r.Str("source"),
                ["module"] = r.Str("module"),
                ["ref"] = r.Str("ref"),
                ["geloescht"] = changes["_geloescht"] is JsonArray { Count: 2 } g && SfJson.Truthy(g[1]),
                ["changes"] = changes
            });
        }

        JsonArray Distinct(string col)
            => new(ShopfloorDb.Query(con, $"SELECT DISTINCT {col} v FROM history WHERE {basisWhere} AND {col} IS NOT NULL AND {col} <> '' ORDER BY {col}", basisArgs)
                .Select(x => (JsonNode?)JsonValue.Create(x.Str("v"))).ToArray());

        return new JsonObject
        {
            ["von"] = vonTag,
            ["bis"] = bisTag,
            ["total"] = total,
            ["limit"] = limit,
            ["offset"] = offset,
            ["rows"] = rows,
            ["modules"] = Distinct("module"),
            ["users"] = Distinct("user"),
            ["sources"] = Distinct("source")
        };
    }

    private static string? Tag(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        s = s.Trim();
        return DateTime.TryParseExact(s.Length > 10 ? s[..10] : s, "yyyy-MM-dd", null, System.Globalization.DateTimeStyles.None, out var d)
            ? d.ToString("yyyy-MM-dd") : null;
    }
}
