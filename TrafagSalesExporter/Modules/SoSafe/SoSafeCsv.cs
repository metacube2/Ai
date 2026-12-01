using System.Globalization;
using System.Text;

namespace TrafagSalesExporter.Modules.SoSafe;

/// <summary>Eine gelesene Zeile des SoSafe-Exports.</summary>
public sealed record SoSafeCsvZeile(
    string KampagnenId, string KampagnenName, string TemplateId, string TemplateName, string Betreff,
    string Mail, string Vorname, string Nachname, string Sprache, string Nutzergruppe, string MailStatus,
    DateTime Gesendet, DateTime? Geoeffnet, DateTime? Geklickt, DateTime? Interagiert, DateTime? Gelernt,
    DateTime? Geantwortet, DateTime? Gemeldet, bool Mobile, bool Landingpage);

/// <summary><paramref name="Uebersprungen"/>: Zeilen ohne Mailadresse oder Versandzeit (nicht zuordenbar).</summary>
public sealed record SoSafeCsvErgebnis(List<SoSafeCsvZeile> Zeilen, List<string> Fehler, int Uebersprungen = 0);

/// <summary>
/// Liest den SoSafe-Export „Simulation Report“: Semikolon, UTF-8 (mit oder ohne BOM), Kopfzeile mit deutschen Spaltennamen,
/// Zeitstempel ISO ohne Zone (2026-03-01T07:35:13). Spalten werden ueber den Namen gefunden, die Reihenfolge ist egal.
/// </summary>
public static class SoSafeCsv
{
    public static readonly string[] Pflichtspalten =
    [
        "Kampagnen-ID", "Template ID", "Benutzer-E-Mail", "Gesendet", "Geklickt"
    ];

    public static SoSafeCsvErgebnis Lies(Stream stream)
    {
        using var reader = new StreamReader(stream, new UTF8Encoding(false), detectEncodingFromByteOrderMarks: true);
        return Lies(reader);
    }

    public static SoSafeCsvErgebnis Lies(TextReader reader)
    {
        var zeilen = new List<SoSafeCsvZeile>();
        var fehler = new List<string>();
        var datensaetze = Datensaetze(reader).GetEnumerator();
        if (!datensaetze.MoveNext())
        {
            fehler.Add("Datei ist leer.");
            return new SoSafeCsvErgebnis(zeilen, fehler);
        }

        var kopf = datensaetze.Current.Select(k => k.Trim().TrimStart('﻿')).ToList();
        var index = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < kopf.Count; i++)
            index.TryAdd(kopf[i], i);
        var fehlend = Pflichtspalten.Where(p => !index.ContainsKey(p)).ToList();
        if (fehlend.Count > 0)
        {
            fehler.Add("Spalten fehlen: " + string.Join(", ", fehlend) + ". Ist das der SoSafe-Export „Simulation Report“?");
            return new SoSafeCsvErgebnis(zeilen, fehler);
        }

        var nr = 1;
        var uebersprungen = new List<int>();
        while (datensaetze.MoveNext())
        {
            nr++;
            var f = datensaetze.Current;
            if (f.Count == 1 && string.IsNullOrWhiteSpace(f[0]))
                continue;
            string W(string spalte) => index.TryGetValue(spalte, out var i) && i < f.Count ? f[i].Trim() : string.Empty;

            var mail = W("Benutzer-E-Mail").ToLowerInvariant();
            var gesendet = Zeit(W("Gesendet"));
            if (mail.Length == 0 || gesendet is null)
            {
                // z. B. Benutzer, die in SoSafe geloescht sind (Export ohne Mailadresse): nicht zuordenbar
                uebersprungen.Add(nr);
                continue;
            }

            zeilen.Add(new SoSafeCsvZeile(
                W("Kampagnen-ID"), W("Kampagnenname"), W("Template ID"), W("Template Name"), W("E-Mail-Betreff"),
                mail, W("Vorname des Benutzers"), W("Nachname des Benutzers"), W("Sprache des Benutzers"), W("Nutzergruppe"),
                W("Mail Status"), gesendet.Value, Zeit(W("Geöffnet")), Zeit(W("Geklickt")), Zeit(W("Interagiert")),
                Zeit(W("Gelernt")), Zeit(W("Geantwortet")), Zeit(W("Gemeldet")), Wahr(W("Mobile")), Wahr(W("Landingpage"))));
        }
        if (uebersprungen.Count > 0)
            fehler.Add($"{uebersprungen.Count} Zeilen ohne Mailadresse oder Versandzeit uebersprungen (Zeile {string.Join(", ", uebersprungen.Take(5))}{(uebersprungen.Count > 5 ? ", ..." : "")}).");
        return new SoSafeCsvErgebnis(zeilen, fehler, uebersprungen.Count);
    }

    /// <summary>ISO ohne Zone wie im Export; mit Zone (Z/+hh:mm) wird auf Ortszeit umgerechnet. Leer = null.</summary>
    public static DateTime? Zeit(string? wert)
    {
        wert = wert?.Trim();
        if (string.IsNullOrEmpty(wert))
            return null;
        if (DateTime.TryParseExact(wert, ["yyyy-MM-ddTHH:mm:ss", "yyyy-MM-ddTHH:mm:ss.FFFFFFF", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-ddTHH:mm"],
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
            return d;
        if (DateTimeOffset.TryParse(wert, CultureInfo.InvariantCulture, DateTimeStyles.None, out var o))
            return o.LocalDateTime;
        return null;
    }

    private static bool Wahr(string wert) => wert.Equals("true", StringComparison.OrdinalIgnoreCase) || wert == "1";

    /// <summary>Semikolon-getrennte Datensaetze; Felder in Anfuehrungszeichen duerfen Semikolon, "" und Zeilenumbrueche enthalten.</summary>
    public static IEnumerable<List<string>> Datensaetze(TextReader reader)
    {
        var felder = new List<string>();
        var feld = new StringBuilder();
        var inAnf = false;
        var hatInhalt = false;
        int c;
        while ((c = reader.Read()) != -1)
        {
            var ch = (char)c;
            hatInhalt = true;
            if (inAnf)
            {
                if (ch == '"')
                {
                    if (reader.Peek() == '"') { feld.Append('"'); reader.Read(); }
                    else inAnf = false;
                }
                else feld.Append(ch);
                continue;
            }
            switch (ch)
            {
                case '"' when feld.Length == 0:
                    inAnf = true;
                    break;
                case ';':
                    felder.Add(feld.ToString()); feld.Clear();
                    break;
                case '\r':
                    break;
                case '\n':
                    felder.Add(feld.ToString()); feld.Clear();
                    yield return felder;
                    felder = [];
                    hatInhalt = false;
                    break;
                default:
                    feld.Append(ch);
                    break;
            }
        }
        if (hatInhalt)
        {
            felder.Add(feld.ToString());
            yield return felder;
        }
    }
}
