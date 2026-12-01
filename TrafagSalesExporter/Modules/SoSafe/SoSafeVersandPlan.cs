using System.Text;
using System.Text.RegularExpressions;

namespace TrafagSalesExporter.Modules.SoSafe;

/// <summary>Empfaengerrolle nach der Grafik „Naechste Schritte (Mgr Meeting 17.11.2026)“, bestaetigt von Ingo 01.12.2026.</summary>
public enum SoSafeRolle { Mitarbeitende, Teamleiter, Bereichsleiter, Laenderverantwortlicher }

/// <summary>Eine geplante Mail: an wen, in welcher Rolle, ueber welche Personen.</summary>
public sealed record SoSafeGeplanteMail(SoSafeRolle Rolle, string Name, string Mail, List<SoSafeKlickPerson> Personen, List<string> Hinweise)
{
    public string RolleText => SoSafeVersandPlan.RolleText(Rolle);
}

public sealed record SoSafePlan(List<SoSafeGeplanteMail> Mails, List<string> Hinweise)
{
    public int Anzahl(SoSafeRolle r) => Mails.Count(m => m.Rolle == r);
}

/// <summary>
/// Wer bekommt welche Mail (Entscheid Ingo 01.12.2026 nach der Grafik der IT-Leitung):
/// <list type="bullet">
/// <item>1 Klick (und Refresher fuer Klicks vor dem Stichtag): Mail direkt an die Person, Vorgesetzte bekommen nichts.</item>
/// <item>Hauptsitz (Nutzergruppe CH), 2 Klicks: an den Teamleiter (Vorgesetzter laut AD oder von Hand).</item>
/// <item>Hauptsitz, ab 3 Klicks: an den Bereichsleiter (Vorgesetzter des Teamleiters im AD), ohne Teamleiter; fehlt er, an den Teamleiter.</item>
/// <item>Tochtergesellschaften, ab 2 Klicks: an den Laenderverantwortlichen (Gruppenregel bzw. Vorgesetzter der Person).</item>
/// <item>Ab 2 Klicks HR in Kopie, sobald <c>SoSafe:Mail:HrKopie</c> eingetragen ist.</item>
/// </list>
/// </summary>
public static class SoSafeVersandPlan
{
    /// <summary>Hauptsitz = Nutzergruppe der Schweiz (z. B. ACL-SoSafe-CH-Mitarbeiter).</summary>
    public static bool IstHauptsitz(string? nutzergruppe) => Regex.IsMatch(nutzergruppe ?? string.Empty, @"(^|-)CH(-|$)", RegexOptions.IgnoreCase);

    public static string RolleText(SoSafeRolle r) => r switch
    {
        SoSafeRolle.Mitarbeitende => "Mitarbeitende",
        SoSafeRolle.Teamleiter => "Teamleiter",
        SoSafeRolle.Bereichsleiter => "Bereichsleiter",
        _ => "Laenderverantwortlicher"
    };

    /// <param name="bereichsleiterVon">Vorgesetzter des Teamleiters (AD), null = nicht gefunden.</param>
    public static SoSafePlan Erstelle(SoSafeBericht b, DateOnly? regelnAb, Func<string, SoSafeVorgesetzter?> bereichsleiterVon)
    {
        var mails = new List<SoSafeGeplanteMail>();
        var hinweise = new List<string>();
        var chefs = new Dictionary<string, SoSafeGeplanteMail>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in b.AllePersonen.Where(p => p.Zaehlend > 0).OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase))
        {
            var stufe = regelnAb is null ? 0 : p.Stufe;
            if (stufe <= 1)
            {
                if (p.AdDeaktiviert)
                {
                    hinweise.Add($"{p.Name}: AD-Konto deaktiviert, keine Mail an die Person");
                    continue;
                }
                mails.Add(new SoSafeGeplanteMail(SoSafeRolle.Mitarbeitende, p.Name, p.Mail, [p], []));
                continue;
            }
            if (p.Vorgesetzter is not { } v)
            {
                hinweise.Add($"{p.Name}: {stufe}. Klick, kein Vorgesetzter hinterlegt, keine Mail");
                continue;
            }
            var rolle = SoSafeRolle.Laenderverantwortlicher;
            string name = v.Name, mail = v.Mail;
            string? hinweis = null;
            if (IstHauptsitz(p.Nutzergruppe))
            {
                rolle = SoSafeRolle.Teamleiter;
                if (stufe >= 3)
                {
                    if (bereichsleiterVon(v.Mail) is { } bl && !string.IsNullOrWhiteSpace(bl.Mail))
                    {
                        rolle = SoSafeRolle.Bereichsleiter;
                        name = bl.Name;
                        mail = bl.Mail;
                    }
                    else
                        hinweis = $"{p.Name}: Bereichsleiter von {v.Name} nicht im AD, Mail an den Teamleiter";
                }
            }
            if (!chefs.TryGetValue(mail, out var m))
                chefs[mail] = m = new SoSafeGeplanteMail(rolle, name, mail.ToLowerInvariant(), [], []);
            else if (rolle > m.Rolle)
                chefs[mail] = m = m with { Rolle = rolle };
            m.Personen.Add(p);
            if (hinweis is not null)
            {
                m.Hinweise.Add(hinweis);
                hinweise.Add(hinweis);
            }
        }
        mails.InsertRange(0, chefs.Values.OrderBy(c => c.Rolle).ThenBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase));
        return new SoSafePlan(mails, hinweise);
    }
}
