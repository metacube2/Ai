namespace TrafagSalesExporter.Modules.SoSafe;

public sealed record SoSafeKennzahlen(int Zustellungen, int Fehlklicks, int Fraglich, double? Klickrate, int PersonenMitFehlklick,
    int Wiederholer, int OhneVorgesetzten);

public sealed record SoSafeRate(string Bezeichnung, int Zustellungen, int Fehlklicks, int Fraglich)
{
    public double? Klickrate => Zustellungen > 0 ? (double)Fehlklicks / Zustellungen : null;
}

public sealed record SoSafeWochenRate(DateOnly Montag, int Zustellungen, int Fehlklicks, int Fraglich)
{
    public double? Klickrate => Zustellungen > 0 ? (double)Fehlklicks / Zustellungen : null;
    public string Kw => $"KW {System.Globalization.ISOWeek.GetWeekOfYear(Montag.ToDateTime(TimeOnly.MinValue))}";
}

public sealed record SoSafeStatistikErgebnis(
    SoSafeKennzahlen Kennzahlen,
    List<SoSafeWochenRate> Wochen,
    List<SoSafeRate> Gruppen,
    List<(string Bucket, int Personen)> Wiederholer,
    List<SoSafeRate> Vorlagen,
    int[,] Heatmap);

/// <summary>
/// Statistik fuer den Grafikteil der Seite (Nachtrag 2 Ingo 2026-12-01). Kohorte nach Versanddatum: Zustellungen = Mail Status
/// „Ausgeliefert“ mit Versand im Zeitraum, Fehlklick = davon geklickt und nicht fraglich (oder fraglich und bestaetigt),
/// Klickrate = Fehlklicks / Zustellungen. Keine Namen im Ergebnis.
/// </summary>
public static class SoSafeStatistik
{
    public const string Ausgeliefert = "Ausgeliefert";
    /// <summary>Vorlagen mit weniger Zustellungen erscheinen nicht in den Top 10 (sonst fuehren Einzelfaelle mit 100 %).</summary>
    public const int MindestZustellungenVorlage = 20;

    public static SoSafeStatistikErgebnis Rechne(IEnumerable<SsZustellung> alle, IReadOnlyDictionary<string, SsPerson> personen,
        IReadOnlyDictionary<string, SsGruppenregel> regeln, DateOnly von, DateOnly bis, string? gruppe, int fraglichSekunden, int wochen = 26)
    {
        var a = von.ToDateTime(TimeOnly.MinValue);
        var b = bis.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var basis = alle.Where(z => string.IsNullOrEmpty(gruppe) || z.Nutzergruppe == gruppe).ToList();
        var imZeitraum = basis.Where(z => z.Gesendet >= a && z.Gesendet < b).ToList();

        var kennzahlen = Kennzahlen(imZeitraum, personen, regeln, fraglichSekunden);

        // Wochen: die letzten <wochen> abgeschlossenen Kalenderwochen bis „bis“ (eine angebrochene Woche zeigte sonst 0 %)
        var letzte = SoSafeAuswertung.Wochenstart(bis.AddDays(1)).AddDays(-7);
        var wochenListe = new List<SoSafeWochenRate>();
        for (var i = wochen - 1; i >= 0; i--)
        {
            var m = letzte.AddDays(-7 * i);
            var wa = m.ToDateTime(TimeOnly.MinValue);
            var wb = m.AddDays(7).ToDateTime(TimeOnly.MinValue);
            var w = basis.Where(z => z.Gesendet >= wa && z.Gesendet < wb).ToList();
            wochenListe.Add(new SoSafeWochenRate(m, w.Count(Zugestellt), w.Count(z => Zaehlt(z, fraglichSekunden)), w.Count(z => Offen(z, fraglichSekunden))));
        }

        var gruppen = imZeitraum.GroupBy(z => string.IsNullOrWhiteSpace(z.Nutzergruppe) ? "(ohne Gruppe)" : z.Nutzergruppe)
            .Select(g => Rate(g.Key, g, fraglichSekunden))
            .Where(r => r.Zustellungen > 0)
            .OrderByDescending(r => r.Klickrate).ThenBy(r => r.Bezeichnung, StringComparer.Ordinal)
            .ToList();

        var jePerson = imZeitraum.Where(z => Zaehlt(z, fraglichSekunden)).GroupBy(z => z.Mail, StringComparer.OrdinalIgnoreCase).Select(g => g.Count()).ToList();
        var wiederholer = new List<(string, int)>
        {
            ("1", jePerson.Count(n => n == 1)), ("2", jePerson.Count(n => n == 2)), ("3", jePerson.Count(n => n == 3)),
            ("4", jePerson.Count(n => n == 4)), ("5+", jePerson.Count(n => n >= 5))
        };

        var vorlagen = imZeitraum.GroupBy(z => Vorlage(z))
            .Select(g => Rate(g.Key, g, fraglichSekunden))
            .Where(r => r.Zustellungen >= MindestZustellungenVorlage)
            .OrderByDescending(r => r.Klickrate).ThenByDescending(r => r.Zustellungen)
            .Take(10)
            .ToList();

        // Heatmap Wochentag (0 = Montag) x Stunde der zaehlenden Klicks
        var heat = new int[7, 24];
        foreach (var z in imZeitraum.Where(z => Zaehlt(z, fraglichSekunden)))
        {
            var k = z.Geklickt!.Value;
            heat[((int)k.DayOfWeek + 6) % 7, k.Hour]++;
        }

        return new SoSafeStatistikErgebnis(kennzahlen, wochenListe, gruppen, wiederholer, vorlagen, heat);
    }

    public static SoSafeKennzahlen Kennzahlen(List<SsZustellung> imZeitraum, IReadOnlyDictionary<string, SsPerson> personen,
        IReadOnlyDictionary<string, SsGruppenregel> regeln, int fraglichSekunden)
    {
        var zugestellt = imZeitraum.Count(Zugestellt);
        var fehl = imZeitraum.Where(z => Zaehlt(z, fraglichSekunden)).ToList();
        var jePerson = fehl.GroupBy(z => z.Mail, StringComparer.OrdinalIgnoreCase).ToList();
        var ohne = jePerson.Count(g =>
        {
            personen.TryGetValue(g.Key, out var p);
            return SoSafeAuswertung.VorgesetzterFuer(g.OrderByDescending(z => z.Gesendet).First().Nutzergruppe, p, regeln) is null;
        });
        return new SoSafeKennzahlen(zugestellt, fehl.Count, imZeitraum.Count(z => Offen(z, fraglichSekunden)),
            zugestellt > 0 ? (double)fehl.Count / zugestellt : null, jePerson.Count, jePerson.Count(g => g.Count() > 1), ohne);
    }

    private static SoSafeRate Rate(string name, IEnumerable<SsZustellung> zeilen, int sek)
    {
        var l = zeilen.ToList();
        return new SoSafeRate(name, l.Count(Zugestellt), l.Count(z => Zaehlt(z, sek)), l.Count(z => Offen(z, sek)));
    }

    public static string Vorlage(SsZustellung z)
        => !string.IsNullOrWhiteSpace(z.TemplateName) ? z.TemplateName.Trim() : !string.IsNullOrWhiteSpace(z.Betreff) ? z.Betreff.Trim() : z.TemplateId;

    public static bool Zugestellt(SsZustellung z) => string.Equals(z.MailStatus, Ausgeliefert, StringComparison.OrdinalIgnoreCase);

    /// <summary>Zaehlender Fehlklick: geklickt und nicht fraglich, oder fraglich und bestaetigt.</summary>
    public static bool Zaehlt(SsZustellung z, int sek)
        => z.Geklickt is not null && (!SoSafeAuswertung.IstFraglich(z.Gesendet, z.Geoeffnet, z.Geklickt, sek) || z.BestaetigtAm is not null);

    /// <summary>Fraglicher, noch nicht bestaetigter Klick.</summary>
    public static bool Offen(SsZustellung z, int sek)
        => z.Geklickt is not null && SoSafeAuswertung.IstFraglich(z.Gesendet, z.Geoeffnet, z.Geklickt, sek) && z.BestaetigtAm is null;
}
