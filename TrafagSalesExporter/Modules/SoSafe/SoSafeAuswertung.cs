using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace TrafagSalesExporter.Modules.SoSafe;

public enum SoSafeQuelle { Keine, AD, Gruppe, Override }

public sealed record SoSafeVorgesetzter(string Name, string Mail, SoSafeQuelle Quelle)
{
    public string QuelleText => Quelle switch
    {
        SoSafeQuelle.Override => "von Hand",
        SoSafeQuelle.Gruppe => "Gruppenregel",
        SoSafeQuelle.AD => "AD",
        _ => "-"
    };
}

public sealed record SoSafeKlick(long Id, DateTime Gesendet, DateTime Geklickt, DateTime? Geoeffnet, string Betreff, bool Fraglich, bool Bestaetigt,
    string? BestaetigtVon)
{
    /// <summary>Zaehlt als Fehlklick (Mail, Kennzahl Wiederholung): nicht fraglich oder fraglich und bestaetigt.</summary>
    public bool Zaehlt => !Fraglich || Bestaetigt;
}

public sealed record SoSafeKlickPerson(string Mail, string Name, string Nutzergruppe, bool AdGefunden, bool AdDeaktiviert,
    SoSafeVorgesetzter? Vorgesetzter, List<SoSafeKlick> Klicks)
{
    public int Zaehlend => Klicks.Count(k => k.Zaehlt);
    public int Fraglich => Klicks.Count(k => k.Fraglich && !k.Bestaetigt);
    /// <summary>Mehr als ein zaehlender Fehlklick im Zeitraum.</summary>
    public bool Wiederholt => Zaehlend > 1;
}

public sealed record SoSafeTeam(SoSafeVorgesetzter Vorgesetzter, List<SoSafeKlickPerson> Personen)
{
    public int Zaehlend => Personen.Sum(p => p.Zaehlend);
    public List<SoSafeKlickPerson> MitZaehlendemKlick => Personen.Where(p => p.Zaehlend > 0).ToList();
}

public sealed record SoSafeBericht(DateOnly Von, DateOnly Bis, string Schluessel, string Titel, List<SoSafeTeam> Teams,
    List<SoSafeKlickPerson> OhneVorgesetzten)
{
    public IEnumerable<SoSafeKlickPerson> AllePersonen => Teams.SelectMany(t => t.Personen).Concat(OhneVorgesetzten);
    public int Klicks => AllePersonen.Sum(p => p.Klicks.Count);
    public int Zaehlend => AllePersonen.Sum(p => p.Zaehlend);
    public int Fraglich => AllePersonen.Sum(p => p.Fraglich);
}

public sealed record SoSafeWoche(DateOnly Montag, int Zustellungen, int Klicks, int Fraglich, int Personen)
{
    public DateOnly Sonntag => Montag.AddDays(6);
    public int Kw => ISOWeek.GetWeekOfYear(Montag.ToDateTime(TimeOnly.MinValue));
    public double? Klickrate => Zustellungen > 0 ? (double)Klicks / Zustellungen : null;
}

public sealed record SoSafeGruppe(string Nutzergruppe, int Personen, int Klicker, SsGruppenregel? Regel, int MitAdVorgesetztem);

/// <summary>Reine Regeln der Auswertung (ohne DB, ohne AD), damit sie testbar sind.</summary>
public static class SoSafeAuswertung
{
    /// <summary>Fraglich (vermutlich Link-Scanner): Klick ohne „Geöffnet“ oder weniger als <paramref name="sekunden"/> nach dem Versand.</summary>
    public static bool IstFraglich(DateTime gesendet, DateTime? geoeffnet, DateTime? geklickt, int sekunden)
        => geklickt is { } k && (geoeffnet is null || (k - gesendet).TotalSeconds < sekunden);

    /// <summary>
    /// Vorgesetzter in dieser Reihenfolge (Nachtrag Ingo 2026-12-01): (1) von Hand je Person, (2) Gruppenregel der Nutzergruppe
    /// (gilt fuer alle der Gruppe, auch wenn das AD einen manager hat), (3) AD-Attribut manager, sonst keiner.
    /// </summary>
    public static SoSafeVorgesetzter? VorgesetzterFuer(string nutzergruppe, SsPerson? person, IReadOnlyDictionary<string, SsGruppenregel> regeln)
    {
        if (person is { OverrideMail: { } om } && !string.IsNullOrWhiteSpace(om))
            return new SoSafeVorgesetzter(Leer(person.OverrideName, om), om.Trim().ToLowerInvariant(), SoSafeQuelle.Override);
        if (regeln.TryGetValue(nutzergruppe ?? string.Empty, out var r) && !string.IsNullOrWhiteSpace(r.VorgesetzterMail))
            return new SoSafeVorgesetzter(Leer(r.VorgesetzterName, r.VorgesetzterMail), r.VorgesetzterMail.Trim().ToLowerInvariant(), SoSafeQuelle.Gruppe);
        if (person is { ManagerMail: { } mm } && !string.IsNullOrWhiteSpace(mm))
            return new SoSafeVorgesetzter(Leer(person.ManagerName, mm), mm.Trim().ToLowerInvariant(), SoSafeQuelle.AD);
        return null;
    }

    private static string Leer(string? name, string ersatz) => string.IsNullOrWhiteSpace(name) ? ersatz.Trim() : name.Trim();

    public static Dictionary<string, SsGruppenregel> RegelnNachGruppe(IEnumerable<SsGruppenregel> regeln)
        => regeln.GroupBy(r => r.Nutzergruppe, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

    /// <summary>Erstbericht: heute minus <paramref name="monate"/> Monate bis gestern (je einschliesslich).</summary>
    public static (DateOnly Von, DateOnly Bis) Erstbericht(DateOnly heute, int monate) => (heute.AddMonths(-monate), heute.AddDays(-1));

    public static DateOnly Wochenstart(DateOnly tag) => tag.AddDays(-(((int)tag.DayOfWeek + 6) % 7));

    /// <summary>Montag der letzten abgeschlossenen Kalenderwoche (Mo–So) vor <paramref name="heute"/>.</summary>
    public static DateOnly LetzteWoche(DateOnly heute) => Wochenstart(heute).AddDays(-7);

    public static string SchluesselErstbericht(DateOnly von, DateOnly bis) => $"6M:{von:yyyy-MM-dd}:{bis:yyyy-MM-dd}";
    public static string SchluesselWoche(DateOnly montag) => $"KW:{montag:yyyy-MM-dd}";

    public static string WochenTitel(DateOnly montag)
        => $"KW {ISOWeek.GetWeekOfYear(montag.ToDateTime(TimeOnly.MinValue))}/{ISOWeek.GetYear(montag.ToDateTime(TimeOnly.MinValue))} ({montag:dd.MM.} bis {montag.AddDays(6):dd.MM.yyyy})";

    /// <summary>Alle Klicks mit Klickdatum in [von, bis], je Person und je Vorgesetztem.</summary>
    public static SoSafeBericht Bericht(IEnumerable<SsZustellung> zustellungen, IReadOnlyDictionary<string, SsPerson> personen,
        IReadOnlyDictionary<string, SsGruppenregel> regeln, DateOnly von, DateOnly bis, int fraglichSekunden, string schluessel, string titel)
    {
        var start = von.ToDateTime(TimeOnly.MinValue);
        var ende = bis.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var klickPersonen = zustellungen
            .Where(z => z.Geklickt is { } k && k >= start && k < ende)
            .GroupBy(z => z.Mail, StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                var letzte = g.OrderByDescending(z => z.Gesendet).First();
                personen.TryGetValue(g.Key, out var p);
                var klicks = g.OrderBy(z => z.Geklickt)
                    .Select(z => new SoSafeKlick(z.Id, z.Gesendet, z.Geklickt!.Value, z.Geoeffnet, z.Betreff,
                        IstFraglich(z.Gesendet, z.Geoeffnet, z.Geklickt, fraglichSekunden), z.BestaetigtAm is not null, z.BestaetigtVon))
                    .ToList();
                return new SoSafeKlickPerson(g.Key, letzte.Name.Length > 0 ? letzte.Name : g.Key, letzte.Nutzergruppe,
                    p?.AdGefunden ?? false, p?.AdDeaktiviert ?? false, VorgesetzterFuer(letzte.Nutzergruppe, p, regeln), klicks);
            })
            .OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        var teams = klickPersonen.Where(p => p.Vorgesetzter is not null)
            .GroupBy(p => p.Vorgesetzter!.Mail, StringComparer.OrdinalIgnoreCase)
            .Select(g => new SoSafeTeam(g.First().Vorgesetzter!, g.ToList()))
            .OrderBy(t => t.Vorgesetzter.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        var ohne = klickPersonen.Where(p => p.Vorgesetzter is null).ToList();
        return new SoSafeBericht(von, bis, schluessel, titel, teams, ohne);
    }

    /// <summary>Kennzahlen je Kalenderwoche, juengste zuerst: Zustellungen nach Versanddatum, Klicks nach Klickdatum.</summary>
    public static List<SoSafeWoche> Wochen(IEnumerable<SsZustellung> zustellungen, DateOnly letzterMontag, int anzahl, int fraglichSekunden)
    {
        var liste = zustellungen.ToList();
        var result = new List<SoSafeWoche>();
        for (var i = 0; i < anzahl; i++)
        {
            var montag = letzterMontag.AddDays(-7 * i);
            var a = montag.ToDateTime(TimeOnly.MinValue);
            var b = montag.AddDays(7).ToDateTime(TimeOnly.MinValue);
            var zu = liste.Count(z => z.Gesendet >= a && z.Gesendet < b);
            var kl = liste.Where(z => z.Geklickt is { } k && k >= a && k < b).ToList();
            result.Add(new SoSafeWoche(montag, zu, kl.Count,
                kl.Count(z => IstFraglich(z.Gesendet, z.Geoeffnet, z.Geklickt, fraglichSekunden) && z.BestaetigtAm is null),
                kl.Select(z => z.Mail).Distinct(StringComparer.OrdinalIgnoreCase).Count()));
        }
        return result;
    }

    /// <summary>Alle Nutzergruppen aus den Daten mit Personen, Klickern und ob eine Regel greift (neue Gruppen fallen auf).</summary>
    public static List<SoSafeGruppe> Gruppen(IEnumerable<SsZustellung> zustellungen, IReadOnlyDictionary<string, SsPerson> personen,
        IReadOnlyDictionary<string, SsGruppenregel> regeln)
    {
        // Gruppe je Person nach ihrer juengsten Zustellung
        var jePerson = zustellungen.GroupBy(z => z.Mail, StringComparer.OrdinalIgnoreCase)
            .Select(g => (Mail: g.Key, Gruppe: g.OrderByDescending(z => z.Gesendet).First().Nutzergruppe, Klicker: g.Any(z => z.Geklickt is not null)))
            .ToList();
        return jePerson.GroupBy(x => x.Gruppe, StringComparer.Ordinal)
            .Select(g => new SoSafeGruppe(g.Key, g.Count(), g.Count(x => x.Klicker), regeln.GetValueOrDefault(g.Key),
                g.Count(x => personen.TryGetValue(x.Mail, out var p) && !string.IsNullOrWhiteSpace(p.ManagerMail))))
            .OrderByDescending(x => x.Personen)
            .ToList();
    }

    /// <summary>Deutsche Mail fuer die Gruppen CH, AT und Deutschland (DE, TRDE, MSATRDE), sonst englisch.</summary>
    public static bool IstDeutsch(string? nutzergruppe)
        => Regex.IsMatch(nutzergruppe ?? string.Empty, @"(^|-)(CH|AT|DE|TRDE|MSATRDE)(-|$)", RegexOptions.IgnoreCase);

    public static string Liste(IEnumerable<string> werte) => string.Join(", ", werte);
}

/// <summary>Text der Mail an einen Vorgesetzten (nur zaehlende Fehlklicks).</summary>
public static class SoSafeMailText
{
    public sealed record Mail(string Betreff, string Text, int Personen, int Klicks);

    /// <summary>Null, wenn im Team kein zaehlender Fehlklick bleibt.</summary>
    public static Mail? Erstelle(SoSafeTeam team, DateOnly von, DateOnly bis, string? testHinweisEmpfaenger = null)
    {
        var leute = team.MitZaehlendemKlick;
        if (leute.Count == 0)
            return null;
        var deutsch = leute.Any(p => SoSafeAuswertung.IstDeutsch(p.Nutzergruppe));
        var englisch = leute.Any(p => !SoSafeAuswertung.IstDeutsch(p.Nutzergruppe));
        var sb = new StringBuilder();
        if (testHinweisEmpfaenger is not null)
        {
            sb.AppendLine($"[TEST] Diese Mail ginge an: {team.Vorgesetzter.Name} <{team.Vorgesetzter.Mail}>");
            sb.AppendLine();
        }
        if (deutsch)
            Deutsch(sb, team, leute, von, bis);
        if (deutsch && englisch)
        {
            sb.AppendLine();
            sb.AppendLine("------------------------------------------------------------");
            sb.AppendLine();
        }
        if (englisch)
            Englisch(sb, team, leute, von, bis);

        var betreff = deutsch
            ? $"Phishing-Simulation: Fehlklicks in Ihrem Team ({von:dd.MM.yyyy} bis {bis:dd.MM.yyyy})"
            : $"Phishing simulation: clicks in your team ({von:dd.MM.yyyy} to {bis:dd.MM.yyyy})";
        if (testHinweisEmpfaenger is not null)
            betreff = "[TEST] " + betreff;
        return new Mail(betreff, sb.ToString(), leute.Count, leute.Sum(p => p.Zaehlend));
    }

    private static void Deutsch(StringBuilder sb, SoSafeTeam team, List<SoSafeKlickPerson> leute, DateOnly von, DateOnly bis)
    {
        sb.AppendLine($"Guten Tag {team.Vorgesetzter.Name}");
        sb.AppendLine();
        sb.AppendLine($"Im Zeitraum {von:dd.MM.yyyy} bis {bis:dd.MM.yyyy} haben folgende Mitarbeitende aus Ihrem Team in der Phishing-Simulation (SoSafe) auf den Link einer simulierten Phishing-Mail geklickt:");
        sb.AppendLine();
        foreach (var p in leute)
        {
            sb.AppendLine($"- {p.Name} ({p.Zaehlend} {(p.Zaehlend == 1 ? "Klick" : "Klicks")})");
            foreach (var k in p.Klicks.Where(k => k.Zaehlt))
                sb.AppendLine($"    {k.Geklickt:dd.MM.yyyy HH:mm}  „{k.Betreff}“");
        }
        sb.AppendLine();
        sb.AppendLine("Die genannten Mitarbeitenden erhalten eine Ermahnung und danach eine Schulung zum Erkennen von Phishing-Mails.");
        sb.AppendLine("Bitte sprechen Sie das Thema in Ihrem Team an. Bei Fragen wenden Sie sich an die ICT.");
        sb.AppendLine();
        sb.AppendLine("Freundliche Grüsse");
        sb.AppendLine("Trafag ICT");
    }

    private static void Englisch(StringBuilder sb, SoSafeTeam team, List<SoSafeKlickPerson> leute, DateOnly von, DateOnly bis)
    {
        sb.AppendLine($"Dear {team.Vorgesetzter.Name}");
        sb.AppendLine();
        sb.AppendLine($"Between {von:dd.MM.yyyy} and {bis:dd.MM.yyyy}, the following members of your team clicked the link in a simulated phishing email (SoSafe phishing simulation):");
        sb.AppendLine();
        foreach (var p in leute)
        {
            sb.AppendLine($"- {p.Name} ({p.Zaehlend} {(p.Zaehlend == 1 ? "click" : "clicks")})");
            foreach (var k in p.Klicks.Where(k => k.Zaehlt))
                sb.AppendLine($"    {k.Geklickt:dd.MM.yyyy HH:mm}  \"{k.Betreff}\"");
        }
        sb.AppendLine();
        sb.AppendLine("These employees will receive a reminder, followed by training on how to recognise phishing emails.");
        sb.AppendLine("Please raise the topic with your team. If you have any questions, please contact Trafag ICT.");
        sb.AppendLine();
        sb.AppendLine("Kind regards");
        sb.AppendLine("Trafag ICT");
    }
}
