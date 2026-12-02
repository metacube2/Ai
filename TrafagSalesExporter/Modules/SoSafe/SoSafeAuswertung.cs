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
    /// <summary>
    /// Klick-Stufe nach den Regeln der IT-Sicherheit (Entwurf Oscar 30.11.2026, Entscheid Ingo 01.12.): zaehlende Klicks seit dem Stichtag
    /// <c>SoSafe:Mail:RegelnAb</c> bis zum Ende des Berichtszeitraums, ueber alle Daten (nicht nur den Zeitraum). 0 = Klicks nur vor dem
    /// Stichtag oder Regeln noch nicht in Kraft (dann SoSafe E-Learning als Refresher).
    /// </summary>
    public int Stufe { get; init; }
    /// <summary>
    /// Fruehere zaehlende Klicks vor dem Berichtszeitraum, die in die Stufe eingehen (ab Stichtag), zur Transparenz in der Mail
    /// (Wunsch Ingo 01.12.). Ohne Stichtag leer.
    /// </summary>
    public List<SoSafeKlick> FruehereKlicks { get; init; } = [];
    /// <summary>
    /// Zaehlende Klicks vor dem Berichtszeitraum und vor dem Stichtag (ohne Stichtag: alle frueheren). Zaehlen nicht fuer die Massnahme,
    /// stehen nur im ersten Mail an einen Empfaenger zur Information (Kaderinformation Oscar 02.12.2026).
    /// </summary>
    public List<SoSafeKlick> VorStichtag { get; init; } = [];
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
        IReadOnlyDictionary<string, SsGruppenregel> regeln, DateOnly von, DateOnly bis, int fraglichSekunden, string schluessel, string titel,
        DateOnly? stufenAb = null)
    {
        var start = von.ToDateTime(TimeOnly.MinValue);
        var ende = bis.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var alle = zustellungen as IReadOnlyCollection<SsZustellung> ?? zustellungen.ToList();
        // Stufe je Person: zaehlende Klicks ab Stichtag bis Ende des Zeitraums (fraglich nur, wenn bestaetigt)
        var stufen = stufenAb is { } ab
            ? alle.Where(z => z.Geklickt is { } k && k >= ab.ToDateTime(TimeOnly.MinValue) && k < ende
                              && (!IstFraglich(z.Gesendet, z.Geoeffnet, z.Geklickt, fraglichSekunden) || z.BestaetigtAm is not null))
                .GroupBy(z => z.Mail, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        // fruehere zaehlende Klicks ab Stichtag vor dem Zeitraum (fuer die Mail)
        var frueher = stufenAb is { } ab2
            ? alle.Where(z => z.Geklickt is { } k && k >= ab2.ToDateTime(TimeOnly.MinValue) && k < start
                              && (!IstFraglich(z.Gesendet, z.Geoeffnet, z.Geklickt, fraglichSekunden) || z.BestaetigtAm is not null))
                .GroupBy(z => z.Mail, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.OrderBy(z => z.Geklickt)
                    .Select(z => new SoSafeKlick(z.Id, z.Gesendet, z.Geklickt!.Value, z.Geoeffnet, z.Betreff,
                        IstFraglich(z.Gesendet, z.Geoeffnet, z.Geklickt, fraglichSekunden), z.BestaetigtAm is not null, z.BestaetigtVon)).ToList(),
                    StringComparer.OrdinalIgnoreCase)
            : new Dictionary<string, List<SoSafeKlick>>(StringComparer.OrdinalIgnoreCase);
        // zaehlende Klicks vor dem Zeitraum und vor dem Stichtag: nur zur Information im ersten Mail (Kaderinformation 02.12.2026)
        var grenze = stufenAb is { } ab3 && ab3.ToDateTime(TimeOnly.MinValue) < start ? ab3.ToDateTime(TimeOnly.MinValue) : start;
        var vorStichtag = alle.Where(z => z.Geklickt is { } k && k < grenze
                                          && (!IstFraglich(z.Gesendet, z.Geoeffnet, z.Geklickt, fraglichSekunden) || z.BestaetigtAm is not null))
            .GroupBy(z => z.Mail, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.OrderBy(z => z.Geklickt)
                .Select(z => new SoSafeKlick(z.Id, z.Gesendet, z.Geklickt!.Value, z.Geoeffnet, z.Betreff,
                    IstFraglich(z.Gesendet, z.Geoeffnet, z.Geklickt, fraglichSekunden), z.BestaetigtAm is not null, z.BestaetigtVon)).ToList(),
                StringComparer.OrdinalIgnoreCase);
        var klickPersonen = alle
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
                    p?.AdGefunden ?? false, p?.AdDeaktiviert ?? false, VorgesetzterFuer(letzte.Nutzergruppe, p, regeln), klicks)
                {
                    Stufe = stufen.GetValueOrDefault(g.Key), FruehereKlicks = frueher.GetValueOrDefault(g.Key) ?? [],
                    VorStichtag = vorStichtag.GetValueOrDefault(g.Key) ?? []
                };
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

/// <summary>
/// Text der Mail an einen Vorgesetzten (nur zaehlende Fehlklicks). Seit 01.12.2026 nach den Klick-Stufen der IT-Sicherheit (Entwurf Oscar
/// 30.11., Begriffe nach Alex: „E-Mail Phishing Simulation“, „SoSafe E-Learning“; Entscheid Ingo: ab 2 Klicks HR in Kopie, ab 3 gelbe,
/// ab 4 rote Karte im Hinweis fuer HR). Ohne Stichtag (Regeln noch nicht in Kraft) gilt fuer alle: SoSafe E-Learning als Refresher.
/// </summary>
public static class SoSafeMailText
{
    public sealed record Mail(string Betreff, string Text, int Personen, int Klicks, bool HrKopie = false);

    /// <summary>Ab dieser Stufe geht die Mail in Kopie an HR (Entscheid Ingo 01.12.: ab 2 Klicks).</summary>
    public const int HrAbStufe = 2;

    /// <summary>Null, wenn im Team kein zaehlender Fehlklick bleibt.</summary>
    public const string BegruendungDe = "Die Bedrohung durch Cyberkriminalität nimmt laufend zu. Ein besonders häufiges Einfallstor sind gefälschte E-Mails (Phishing), die uns als Nutzerinnen und Nutzer am digitalen Arbeitsplatz erreichen. Mit regelmässigen E-Mail Phishing Simulationen prüfen und schärfen wir die Aufmerksamkeit aller Mitarbeitenden. Die bisherigen Ergebnisse zeigen, dass wir uns verbessern müssen. Deshalb beziehen wir die Vorgesetzten stärker ein und es gelten klare Regeln bei wiederholten Klicks. Die simulierten Mails sind ungefährlich; ein Klick zeigt aber, wo wir noch aufmerksamer werden müssen.";
    public const string BegruendungEn = "The threat of cybercrime is constantly increasing. Fake emails (phishing) that reach us at our digital workplace are one of the most common entry points. With regular email phishing simulations we test and sharpen the attention of all employees. Our results so far show that we need to improve. We are therefore involving managers more closely, and clear rules apply to repeated clicks. The simulated emails are harmless, but a click shows where we need to be more attentive.";

    /// <summary>
    /// Mail fuer einen Eintrag des Versandplans (Person selbst, Teamleiter mit Bereichsleiter in Kopie, Laenderverantwortlicher, P&amp;C-Log).
    /// <paramref name="mitFrueheren"/>: fruehere Klicks nur im ersten Mail an diesen Empfaenger (Kaderinformation 02.12.2026).
    /// </summary>
    public static Mail FuerPlan(SoSafeGeplanteMail gm, DateOnly von, DateOnly bis, DateOnly? regelnAb, string? testHinweisEmpfaenger = null, string? hrKopie = null,
        bool mitFrueheren = true)
    {
        if (gm.Rolle == SoSafeRolle.Mitarbeitende)
            return FuerPerson(gm.Personen[0], von, bis, regelnAb, testHinweisEmpfaenger);
        var team = new SoSafeTeam(new SoSafeVorgesetzter(gm.Name, gm.Mail, SoSafeQuelle.AD), gm.Personen);
        return Erstelle(team, von, bis, testHinweisEmpfaenger, regelnAb, gm.Rolle == SoSafeRolle.PundC ? null : hrKopie, gm.Rolle, gm.Kopie,
            mitFrueheren || gm.Rolle == SoSafeRolle.PundC)!;
    }

    /// <summary>Mail an die Person selbst (1 Klick oder Refresher): Auftrag Phishing Training, ohne Vorgesetzte, ohne HR.</summary>
    public static Mail FuerPerson(SoSafeKlickPerson p, DateOnly von, DateOnly bis, DateOnly? regelnAb, string? testHinweisEmpfaenger = null)
    {
        var deutsch = SoSafeAuswertung.IstDeutsch(p.Nutzergruppe);
        var stufe = regelnAb is null ? 0 : p.Stufe;
        var sb = new StringBuilder();
        if (testHinweisEmpfaenger is not null)
        {
            sb.AppendLine($"[TEST] Diese Mail ginge an: {p.Name} <{p.Mail}> (Mitarbeitende)");
            sb.AppendLine();
        }
        var klicks = p.Klicks.Where(k => k.Zaehlt).ToList();
        if (deutsch)
        {
            sb.AppendLine($"Guten Tag {p.Name}");
            sb.AppendLine();
            sb.AppendLine(BegruendungDe);
            sb.AppendLine();
            sb.AppendLine($"Sie haben im Zeitraum {von:dd.MM.yyyy} bis {bis:dd.MM.yyyy} in der E-Mail Phishing Simulation (SoSafe) auf den Link einer simulierten Phishing-Mail geklickt:");
            foreach (var k in klicks)
                sb.AppendLine($"    {k.Geklickt:dd.MM.yyyy HH:mm}  „{k.Betreff}“");
            sb.AppendLine();
            sb.AppendLine(stufe == 1
                ? "Für Sie gilt deshalb: Verpflichtendes Phishing Training. Bitte absolvieren Sie das Training."
                : "Bitte absolvieren Sie das Phishing Training (Refresher).");
            if (regelnAb is { } ab)
            {
                sb.AppendLine();
                sb.AppendLine($"Seit dem {ab:dd.MM.yyyy} gelten folgende Regeln (gezählt werden Klicks ab diesem Datum):");
                RegelnDe(sb);
            }
            sb.AppendLine();
            sb.AppendLine("Freundliche Grüsse");
            sb.AppendLine("Trafag ICT");
        }
        else
        {
            sb.AppendLine($"Dear {p.Name}");
            sb.AppendLine();
            sb.AppendLine(BegruendungEn);
            sb.AppendLine();
            sb.AppendLine($"Between {von:dd.MM.yyyy} and {bis:dd.MM.yyyy}, you clicked the link in a simulated phishing email (SoSafe email phishing simulation):");
            foreach (var k in klicks)
                sb.AppendLine($"    {k.Geklickt:dd.MM.yyyy HH:mm}  \"{k.Betreff}\"");
            sb.AppendLine();
            sb.AppendLine(stufe == 1
                ? "The following therefore applies to you: Mandatory phishing training. Please complete the training."
                : "Please complete the phishing training (refresher).");
            if (regelnAb is { } ab)
            {
                sb.AppendLine();
                sb.AppendLine($"Since {ab:dd.MM.yyyy} the following rules apply (clicks are counted from this date):");
                RegelnEn(sb);
            }
            sb.AppendLine();
            sb.AppendLine("Kind regards");
            sb.AppendLine("Trafag ICT");
        }
        var betreff = deutsch ? "E-Mail Phishing Simulation: Phishing Training" : "Email phishing simulation: phishing training";
        if (testHinweisEmpfaenger is not null)
            betreff = "[TEST] " + betreff;
        return new Mail(betreff, sb.ToString(), 1, klicks.Count);
    }

    private static void RegelnDe(StringBuilder sb)
    {
        sb.AppendLine("- 1x Klicken: Verpflichtendes Phishing Training");
        sb.AppendLine("- 2x Klicken: Gespräch mit Teamleiter (Gesprächsnotizen an P&C)");
        sb.AppendLine("- 3x Klicken: Gespräch mit Teamleiter und Bereichsleiter (Gesprächsnotizen an P&C): „gelbe Karte“");
        sb.AppendLine("- 4x Klicken: Weitere disziplinarische Massnahmen falls nötig: „rote Karte“");
    }

    private static void RegelnEn(StringBuilder sb)
    {
        sb.AppendLine("- 1 click: Mandatory phishing training");
        sb.AppendLine("- 2 clicks: Conversation with team leader (notes to P&C)");
        sb.AppendLine("- 3 clicks: Conversation with team leader and head of department (notes to P&C): \"yellow card\"");
        sb.AppendLine("- 4 clicks: Further disciplinary measures if necessary: \"red card\"");
    }

    private static string BereichDe(SoSafeRolle? r) => r switch
    {
        SoSafeRolle.PundC => "allen Gesellschaften",
        SoSafeRolle.Bereichsleiter => "Ihrem Bereich",
        SoSafeRolle.Laenderverantwortlicher => "Ihrem Verantwortungsbereich",
        _ => "Ihrem Team"
    };

    private static string BereichEn(SoSafeRolle? r) => r switch
    {
        SoSafeRolle.PundC => "all companies",
        SoSafeRolle.Bereichsleiter => "your department",
        SoSafeRolle.Laenderverantwortlicher => "your area of responsibility",
        _ => "your team"
    };

    private static string AuftragDe(SoSafeRolle? r) => r switch
    {
        SoSafeRolle.Teamleiter => "Bitte sorgen Sie dafür, dass die genannte Massnahme je Person umgesetzt wird: Beim 1. Klick absolviert die Person das Phishing Training (sie erhält dazu eine eigene Mail). Ab dem 2. Klick führen Sie das Gespräch und senden die Gesprächsnotiz an P&C, ab dem 3. Klick zusammen mit dem Bereichsleiter.",
        SoSafeRolle.Bereichsleiter => "Bitte führen Sie zusammen mit dem jeweiligen Teamleiter das Gespräch und senden Sie die Gesprächsnotiz an P&C.",
        SoSafeRolle.Laenderverantwortlicher => "Bitte führen bzw. veranlassen Sie das Gespräch mit den genannten Mitarbeitenden und senden Sie die Gesprächsnotiz an P&C.",
        SoSafeRolle.PundC => "Diese Übersicht dient P&C zur Kontrolle. Die Gesprächsnotizen senden die Teamleiter bzw. Länderverantwortlichen an P&C.",
        _ => "Bitte sprechen Sie das Thema in Ihrem Team an."
    };

    private static string AuftragEn(SoSafeRolle? r) => r switch
    {
        SoSafeRolle.Teamleiter => "Please make sure the action listed for each employee is carried out: after the 1st click the employee completes the phishing training (they receive their own email). From the 2nd click you hold the conversation and send the note to P&C, from the 3rd click together with the head of department.",
        SoSafeRolle.Bereichsleiter => "Please hold the conversation together with the respective team leader and send the note to P&C.",
        SoSafeRolle.Laenderverantwortlicher => "Please hold or arrange the conversation with the employees named above and send the note to P&C.",
        SoSafeRolle.PundC => "This overview is for P&C's control. The team leaders or country managers send the conversation notes to P&C.",
        _ => "Please raise the topic with your team."
    };

    /// <summary>Null, wenn im Team kein zaehlender Fehlklick bleibt.</summary>
    public static Mail? Erstelle(SoSafeTeam team, DateOnly von, DateOnly bis, string? testHinweisEmpfaenger = null, DateOnly? regelnAb = null,
        string? hrKopie = null, SoSafeRolle? rolle = null, IReadOnlyList<SoSafeVorgesetzter>? kopie = null, bool mitFrueheren = true)
    {
        var leute = team.MitZaehlendemKlick;
        if (leute.Count == 0)
            return null;
        kopie ??= [];
        // P&C (Bubikon) bekommt das Log deutsch; sonst je nach Gruppen der Personen deutsch, englisch oder beides
        var deutsch = rolle == SoSafeRolle.PundC || leute.Any(p => SoSafeAuswertung.IstDeutsch(p.Nutzergruppe));
        var englisch = rolle != SoSafeRolle.PundC && leute.Any(p => !SoSafeAuswertung.IstDeutsch(p.Nutzergruppe));
        // HR-Kopie nur mit eingetragener Adresse (Entscheid Ingo 01.12.: vorerst ohne Mail an HR, spaeter einbauen)
        var mitHr = regelnAb is not null && !string.IsNullOrWhiteSpace(hrKopie) && leute.Any(p => p.Stufe >= HrAbStufe);
        var sb = new StringBuilder();
        if (testHinweisEmpfaenger is not null)
        {
            sb.AppendLine($"[TEST] Diese Mail ginge an: {team.Vorgesetzter.Name} <{team.Vorgesetzter.Mail}>{(rolle is { } ro ? $" ({SoSafeVersandPlan.RolleText(ro)})" : "")}");
            if (kopie.Count > 0)
                sb.AppendLine($"[TEST] Kopie ginge an: {string.Join(", ", kopie.Select(k => $"{k.Name} <{k.Mail}>"))}");
            if (mitHr)
                sb.AppendLine($"[TEST] Kopie ginge an: {hrKopie!.Trim()}");
            sb.AppendLine();
        }
        if (deutsch)
            Deutsch(sb, team, leute, von, bis, regelnAb, mitHr, rolle, kopie, mitFrueheren);
        if (deutsch && englisch)
        {
            sb.AppendLine();
            sb.AppendLine("------------------------------------------------------------");
            sb.AppendLine();
        }
        if (englisch)
            Englisch(sb, team, leute, von, bis, regelnAb, mitHr, rolle, kopie, mitFrueheren);

        var betreff = rolle == SoSafeRolle.PundC
            ? $"E-Mail Phishing Simulation: Log für P&C ({von:dd.MM.yyyy} bis {bis:dd.MM.yyyy})"
            : deutsch
            ? $"E-Mail Phishing Simulation: Klicks in {BereichDe(rolle)} ({von:dd.MM.yyyy} bis {bis:dd.MM.yyyy})"
            : $"Email phishing simulation: clicks in {BereichEn(rolle)} ({von:dd.MM.yyyy} to {bis:dd.MM.yyyy})";
        if (testHinweisEmpfaenger is not null)
            betreff = "[TEST] " + betreff;
        return new Mail(betreff, sb.ToString(), leute.Count, leute.Sum(p => p.Zaehlend), mitHr);
    }

    /// <summary>Massnahme je Person nach Stufe.</summary>
    public static string Massnahme(int stufe, bool deutsch, DateOnly? regelnAb) => (stufe, deutsch) switch
    {
        (<= 0, true) => regelnAb is null ? "Phishing Training (Refresher)" : "Phishing Training (Refresher, Klick vor dem Stichtag der neuen Regeln)",
        (<= 0, false) => regelnAb is null ? "Phishing training (refresher)" : "Phishing training (refresher, click before the new rules took effect)",
        (1, true) => "1. Klick: Verpflichtendes Phishing Training",
        (1, false) => "1st click: Mandatory phishing training",
        (2, true) => "2. Klick: Gespräch mit Teamleiter (Gesprächsnotizen an P&C)",
        (2, false) => "2nd click: Conversation with team leader (notes to P&C)",
        (3, true) => "3. Klick: Gespräch mit Teamleiter und Bereichsleiter (Gesprächsnotizen an P&C): „gelbe Karte“",
        (3, false) => "3rd click: Conversation with team leader and head of department (notes to P&C): \"yellow card\"",
        (_, true) => $"{stufe}. Klick: Weitere disziplinarische Massnahmen falls nötig: „rote Karte“",
        (_, false) => $"{stufe}th click: Further disciplinary measures if necessary: \"red card\""
    };

    private static void Deutsch(StringBuilder sb, SoSafeTeam team, List<SoSafeKlickPerson> leute, DateOnly von, DateOnly bis, DateOnly? regelnAb, bool mitHr,
        SoSafeRolle? rolle, IReadOnlyList<SoSafeVorgesetzter> kopie, bool mitFrueheren)
    {
        sb.AppendLine(rolle == SoSafeRolle.PundC ? "Guten Tag" : $"Guten Tag {team.Vorgesetzter.Name}");
        sb.AppendLine();
        if (rolle == SoSafeRolle.PundC)
            sb.AppendLine("Log für P&C zur Kontrolle (Kaderinformation IT-Sicherheit vom 02.12.2026): alle Mitarbeitenden mit Klick im Zeitraum, mit Vorgesetztem und Massnahme.");
        else
            // Begruendung (Vorgabe IT-Leitung 01.12.2026: im Mail erklaeren, wieso das gemacht wird)
            sb.AppendLine(BegruendungDe);
        if (kopie.Count > 0 && rolle == SoSafeRolle.Teamleiter)
        {
            sb.AppendLine();
            sb.AppendLine($"Diese Mail geht in Kopie an {string.Join(", ", kopie.Select(k => k.Name))} (Bereichsleiter).");
        }
        sb.AppendLine();
        sb.AppendLine($"Im Zeitraum {von:dd.MM.yyyy} bis {bis:dd.MM.yyyy} haben folgende Mitarbeitende aus {BereichDe(rolle)} in der E-Mail Phishing Simulation (SoSafe) auf den Link einer simulierten Phishing-Mail geklickt:");
        sb.AppendLine();
        foreach (var p in leute)
        {
            var zusatz = rolle == SoSafeRolle.PundC
                ? $", {p.Nutzergruppe}, Vorgesetzter: {p.Vorgesetzter?.Name ?? "keiner hinterlegt"}"
                : rolle == SoSafeRolle.Bereichsleiter && p.Vorgesetzter is { } tl ? $", Teamleiter: {tl.Name}" : "";
            sb.AppendLine($"- {p.Name} ({p.Zaehlend} {(p.Zaehlend == 1 ? "Klick" : "Klicks")} im Zeitraum{zusatz})");
            foreach (var k in p.Klicks.Where(k => k.Zaehlt))
                sb.AppendLine($"    {k.Geklickt:dd.MM.yyyy HH:mm}  „{k.Betreff}“");
            if (mitFrueheren && p.FruehereKlicks.Count > 0)
            {
                sb.AppendLine($"    frühere Klicks seit {regelnAb:dd.MM.yyyy} (zählen für die Massnahme):");
                foreach (var k in p.FruehereKlicks)
                    sb.AppendLine($"    {k.Geklickt:dd.MM.yyyy HH:mm}  „{k.Betreff}“");
            }
            if (mitFrueheren && p.VorStichtag.Count > 0)
            {
                sb.AppendLine(regelnAb is { } ab0
                    ? $"    frühere Klicks vor dem {ab0:dd.MM.yyyy} (nur zur Information, zählen nicht für die Massnahme):"
                    : "    frühere Klicks (nur zur Information):");
                foreach (var k in p.VorStichtag)
                    sb.AppendLine($"    {k.Geklickt:dd.MM.yyyy HH:mm}  „{k.Betreff}“");
            }
            sb.AppendLine($"    Massnahme: {Massnahme(p.Stufe, true, regelnAb)}");
        }
        sb.AppendLine();
        if (regelnAb is { } ab)
        {
            sb.AppendLine($"Seit dem {ab:dd.MM.yyyy} gelten folgende Regeln (gezählt werden Klicks ab diesem Datum):");
            RegelnDe(sb);
        }
        else
            sb.AppendLine("Die genannten Mitarbeitenden werden zum Phishing Training (Refresher) aufgeboten.");
        if (mitHr)
        {
            sb.AppendLine();
            sb.AppendLine("Hinweis für P&C (in Kopie):");
            foreach (var p in leute.Where(p => p.Stufe >= HrAbStufe))
                sb.AppendLine(p.Stufe switch
                {
                    2 => $"- {p.Name}: 2. Klick, Gesprächsnotiz folgt vom Teamleiter",
                    3 => $"- {p.Name}: 3. Klick, Achtung: gelbe Karte für diesen Mitarbeitenden",
                    _ => $"- {p.Name}: {p.Stufe}. Klick, Achtung: rote Karte für diesen Mitarbeitenden"
                });
        }
        sb.AppendLine();
        // ohne Satz „Bei Fragen wenden Sie sich an …“ (Vorgabe IT-Leitung 01.12.)
        sb.AppendLine(AuftragDe(rolle));
        sb.AppendLine();
        sb.AppendLine("Freundliche Grüsse");
        sb.AppendLine("Trafag ICT");
    }

    private static void Englisch(StringBuilder sb, SoSafeTeam team, List<SoSafeKlickPerson> leute, DateOnly von, DateOnly bis, DateOnly? regelnAb, bool mitHr,
        SoSafeRolle? rolle, IReadOnlyList<SoSafeVorgesetzter> kopie, bool mitFrueheren)
    {
        sb.AppendLine($"Dear {team.Vorgesetzter.Name}");
        sb.AppendLine();
        sb.AppendLine(BegruendungEn);
        if (kopie.Count > 0 && rolle == SoSafeRolle.Teamleiter)
        {
            sb.AppendLine();
            sb.AppendLine($"A copy of this email goes to {string.Join(", ", kopie.Select(k => k.Name))} (head of department).");
        }
        sb.AppendLine();
        sb.AppendLine($"Between {von:dd.MM.yyyy} and {bis:dd.MM.yyyy}, the following members of {BereichEn(rolle)} clicked the link in a simulated phishing email (SoSafe email phishing simulation):");
        sb.AppendLine();
        foreach (var p in leute)
        {
            sb.AppendLine($"- {p.Name} ({p.Zaehlend} {(p.Zaehlend == 1 ? "click" : "clicks")} in this period{(rolle == SoSafeRolle.Bereichsleiter && p.Vorgesetzter is { } tl ? $", team leader: {tl.Name}" : "")})");
            foreach (var k in p.Klicks.Where(k => k.Zaehlt))
                sb.AppendLine($"    {k.Geklickt:dd.MM.yyyy HH:mm}  \"{k.Betreff}\"");
            if (mitFrueheren && p.FruehereKlicks.Count > 0)
            {
                sb.AppendLine($"    earlier clicks since {regelnAb:dd.MM.yyyy} (counted for the action):");
                foreach (var k in p.FruehereKlicks)
                    sb.AppendLine($"    {k.Geklickt:dd.MM.yyyy HH:mm}  \"{k.Betreff}\"");
            }
            if (mitFrueheren && p.VorStichtag.Count > 0)
            {
                sb.AppendLine(regelnAb is { } ab0
                    ? $"    earlier clicks before {ab0:dd.MM.yyyy} (for information only, not counted for the action):"
                    : "    earlier clicks (for information only):");
                foreach (var k in p.VorStichtag)
                    sb.AppendLine($"    {k.Geklickt:dd.MM.yyyy HH:mm}  \"{k.Betreff}\"");
            }
            sb.AppendLine($"    Action: {Massnahme(p.Stufe, false, regelnAb)}");
        }
        sb.AppendLine();
        if (regelnAb is { } ab)
        {
            sb.AppendLine($"Since {ab:dd.MM.yyyy} the following rules apply (clicks are counted from this date):");
            RegelnEn(sb);
        }
        else
            sb.AppendLine("These employees will be enrolled in the phishing training (refresher).");
        if (mitHr)
        {
            sb.AppendLine();
            sb.AppendLine("Note for P&C (in copy):");
            foreach (var p in leute.Where(p => p.Stufe >= HrAbStufe))
                sb.AppendLine(p.Stufe switch
                {
                    2 => $"- {p.Name}: 2nd click, the team leader will send a written note",
                    3 => $"- {p.Name}: 3rd click, attention: yellow card for this employee",
                    _ => $"- {p.Name}: {p.Stufe}th click, attention: red card for this employee"
                });
        }
        sb.AppendLine();
        sb.AppendLine(AuftragEn(rolle));
        sb.AppendLine();
        sb.AppendLine("Kind regards");
        sb.AppendLine("Trafag ICT");
    }
}
