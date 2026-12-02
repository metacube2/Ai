using System.Text.RegularExpressions;

namespace TrafagSalesExporter.Modules.SoSafe;

/// <summary>
/// Empfaengerrolle. Grafik „Naechste Schritte (Mgr Meeting 17.11.2026)“, bestaetigt von Ingo 01.12.2026; seit 02.12.2026 nach der
/// Kaderinformation von Oscar Schwark (CIO): Teamleiter mit Bereichsleiter in Kopie, P&amp;C erhaelt ein Log.
/// <see cref="Bereichsleiter"/> bleibt fuer bestehende Outbox-/Protokollzeilen, der Plan erzeugt diese Rolle nicht mehr.
/// </summary>
public enum SoSafeRolle { Mitarbeitende, Teamleiter, Bereichsleiter, Laenderverantwortlicher, PundC }

/// <summary>Eine geplante Mail: an wen, in welcher Rolle, ueber welche Personen; <see cref="Kopie"/> = Cc (Bereichsleiter, weitere P&amp;C-Adressen).</summary>
public sealed record SoSafeGeplanteMail(SoSafeRolle Rolle, string Name, string Mail, List<SoSafeKlickPerson> Personen, List<string> Hinweise)
{
    public string RolleText => SoSafeVersandPlan.RolleText(Rolle);
    public List<SoSafeVorgesetzter> Kopie { get; init; } = [];
}

public sealed record SoSafePlan(List<SoSafeGeplanteMail> Mails, List<string> Hinweise)
{
    public int Anzahl(SoSafeRolle r) => Mails.Count(m => m.Rolle == r);
}

/// <summary>
/// Wer bekommt welche Mail. Stand 02.12.2026 nach der Kaderinformation „IT-Sicherheit: Gemeinsam besser gegen Cyberangriffe
/// geschuetzt“ (Oscar Schwark, 02.12. 09:52; Auftrag Ingo „passe das an wie im Mail beschrieben“):
/// <list type="bullet">
/// <item>Hauptsitz (Nutzergruppe CH): jede Woche ein Auszug an den Teamleiter (Vorgesetzter laut AD, Gruppenregel oder von Hand) mit allen
/// seinen Mitarbeitenden, die geklickt haben, egal welche Stufe; der Bereichsleiter (Vorgesetzter des Teamleiters im AD) in Kopie.</item>
/// <item>1. Klick (und Refresher fuer Klicks vor dem Stichtag): zusaetzlich Mail an die Person selbst (Auftrag Phishing Training).</item>
/// <item>Tochtergesellschaften (nicht Teil der Kaderinformation, unveraendert seit 01.12.): ab 2 Klicks an den Laenderverantwortlichen.</item>
/// <item>P&amp;C: ein Log mit allen Personen, Klicks und Massnahmen, sobald <c>SoSafe:Mail:PncLog</c> eingetragen ist.</item>
/// </list>
/// Ueberholt: 01.12. „Schweiz 2 Klicks an Teamleiter, ab 3 an den Bereichsleiter ohne Teamleiter“ (Rolle Bereichsleiter).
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
        SoSafeRolle.PundC => "P&C (Log)",
        _ => "Länderverantwortlicher"
    };

    /// <param name="bereichsleiterVon">Vorgesetzter des Teamleiters (AD), null = nicht gefunden.</param>
    /// <param name="pncAdressen">Empfaenger des P&amp;C-Logs (erste = An, weitere = Cc); leer = kein Log.</param>
    public static SoSafePlan Erstelle(SoSafeBericht b, DateOnly? regelnAb, Func<string, SoSafeVorgesetzter?> bereichsleiterVon,
        IReadOnlyList<string>? pncAdressen = null)
    {
        var mails = new List<SoSafeGeplanteMail>();
        var hinweise = new List<string>();
        var chefs = new Dictionary<string, SoSafeGeplanteMail>(StringComparer.OrdinalIgnoreCase);
        var alle = b.AllePersonen.Where(p => p.Zaehlend > 0).OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        foreach (var p in alle)
        {
            var stufe = regelnAb is null ? 0 : p.Stufe;
            if (stufe <= 1)
            {
                if (p.AdDeaktiviert)
                    hinweise.Add($"{p.Name}: AD-Konto deaktiviert, keine Mail an die Person");
                else
                    mails.Add(new SoSafeGeplanteMail(SoSafeRolle.Mitarbeitende, p.Name, p.Mail, [p], []));
            }
            var hauptsitz = IstHauptsitz(p.Nutzergruppe);
            if (!hauptsitz && stufe <= 1)
                continue;
            if (p.Vorgesetzter is not { } v)
            {
                hinweise.Add(hauptsitz
                    ? $"{p.Name}: kein Teamleiter hinterlegt, keine Mail an Vorgesetzte"
                    : $"{p.Name}: {stufe}. Klick, kein Vorgesetzter hinterlegt, keine Mail");
                continue;
            }
            var rolle = hauptsitz ? SoSafeRolle.Teamleiter : SoSafeRolle.Laenderverantwortlicher;
            if (!chefs.TryGetValue(v.Mail, out var m))
            {
                var kopie = new List<SoSafeVorgesetzter>();
                if (rolle == SoSafeRolle.Teamleiter)
                {
                    if (bereichsleiterVon(v.Mail) is { } bl && !string.IsNullOrWhiteSpace(bl.Mail)
                        && !string.Equals(bl.Mail.Trim(), v.Mail.Trim(), StringComparison.OrdinalIgnoreCase))
                        kopie.Add(bl with { Mail = bl.Mail.Trim().ToLowerInvariant() });
                    else
                        hinweise.Add($"{v.Name}: Bereichsleiter nicht im AD, Mail ohne Kopie an den Bereichsleiter");
                }
                chefs[v.Mail] = m = new SoSafeGeplanteMail(rolle, v.Name, v.Mail.ToLowerInvariant(), [], []) { Kopie = kopie };
            }
            m.Personen.Add(p);
        }
        mails.InsertRange(0, chefs.Values.OrderBy(c => c.Rolle).ThenBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase));
        if (alle.Count > 0)
        {
            var pnc = (pncAdressen ?? []).Where(a => !string.IsNullOrWhiteSpace(a)).Select(a => a.Trim().ToLowerInvariant()).Distinct().ToList();
            if (pnc.Count > 0)
                mails.Add(new SoSafeGeplanteMail(SoSafeRolle.PundC, "P&C", pnc[0], alle, [])
                {
                    Kopie = pnc.Skip(1).Select(a => new SoSafeVorgesetzter("P&C", a, SoSafeQuelle.Gruppe)).ToList()
                });
            else
                hinweise.Add("P&C-Log nicht geplant: keine Adresse eingetragen (SoSafe:Mail:PncLog)");
        }
        return new SoSafePlan(mails, hinweise);
    }
}
