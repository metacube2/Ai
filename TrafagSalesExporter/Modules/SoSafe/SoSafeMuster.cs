namespace TrafagSalesExporter.Modules.SoSafe;

/// <summary>
/// Musterfaelle fuer die Outbox (Wunsch Ingo 02.12.2026: „Mails fuer verschiedene Faelle in die Box legen, 1 Falschklick, 2 und mehr,
/// dann sehe ich wer was bekommt“). Erfundene Personen und Adressen (@muster.invalid) fuer jede Stufe und Rolle nach der Kaderinformation:
/// Schweiz 1.–4. Klick (Teamleiter mit Bereichsleiter in Kopie, 1. Klick zusaetzlich an die Person), Tochtergesellschaft 1. und 2. Klick
/// (Person bzw. Laenderverantwortlicher, englisch) und das P&amp;C-Log. Zeitraum <see cref="Schluessel"/>: nur Testversand, echter Versand
/// wird abgewiesen.
/// </summary>
public static class SoSafeMuster
{
    public const string Schluessel = "MUSTER";
    public const string Domaene = "muster.invalid";
    public const string PncAdresse = "p-und-c@" + Domaene;

    private const string Schweiz = "ACL-SoSafe-CH-Mitarbeiter";
    private const string Tochter = "ACL-SoSafe-US-Mitarbeiter";

    public static readonly SoSafeVorgesetzter Teamleiter = new("Muster Teamleiter", "teamleiter@" + Domaene, SoSafeQuelle.AD);
    public static readonly SoSafeVorgesetzter BereichsleiterMuster = new("Muster Bereichsleiter", "bereichsleiter@" + Domaene, SoSafeQuelle.AD);
    public static readonly SoSafeVorgesetzter Land = new("Muster Länderverantwortlicher", "land@" + Domaene, SoSafeQuelle.Gruppe);

    public static bool IstMuster(string? zeitraum) => string.Equals(zeitraum, Schluessel, StringComparison.Ordinal);

    /// <summary>Bereichsleiter der Musterfaelle (statt AD).</summary>
    public static SoSafeVorgesetzter? Bereichsleiter(string teamleiterMail)
        => string.Equals(teamleiterMail, Teamleiter.Mail, StringComparison.OrdinalIgnoreCase) ? BereichsleiterMuster : null;

    /// <summary>Bericht der ersten vollen Woche nach dem Stichtag mit sechs erfundenen Personen.</summary>
    public static SoSafeBericht Bericht(DateOnly stichtag)
    {
        var montag = stichtag.AddDays(1);
        while (montag.DayOfWeek != DayOfWeek.Monday)
            montag = montag.AddDays(1);
        var bis = montag.AddDays(6);
        var id = 900000L;
        SoSafeKlick K(DateOnly tag, string betreff)
        {
            var t = tag.ToDateTime(new TimeOnly(9, 30));
            return new SoSafeKlick(id++, t.AddMinutes(-40), t, t.AddMinutes(-5), betreff, false, false, null);
        }
        List<SoSafeKlick> Frueher(int n) => Enumerable.Range(0, n).Select(i => K(stichtag.AddDays(i), $"Musterklick seit Stichtag {i + 1}")).ToList();
        SoSafeKlickPerson P(string name, string gruppe, int stufe, SoSafeVorgesetzter v, int frueher, bool vorStichtag = false)
            => new SoSafeKlickPerson(name.Split(' ')[1].ToLowerInvariant() + "@" + Domaene, name, gruppe,
                true, false, v, [K(montag.AddDays(1), "Muster: Paket wartet auf Zustellung")])
            {
                Stufe = stufe,
                FruehereKlicks = Frueher(frueher),
                VorStichtag = vorStichtag ? [K(stichtag.AddDays(-60), "Muster: älterer Klick vor dem Stichtag")] : []
            };
        var schweiz = new SoSafeTeam(Teamleiter,
        [
            P("Muster Anna (1. Klick)", Schweiz, 1, Teamleiter, 0, vorStichtag: true),
            P("Muster Beat (2. Klick)", Schweiz, 2, Teamleiter, 1),
            P("Muster Carla (3. Klick)", Schweiz, 3, Teamleiter, 2),
            P("Muster Daniel (4. Klick)", Schweiz, 4, Teamleiter, 3)
        ]);
        var usa = new SoSafeTeam(Land,
        [
            P("Muster Emma (USA, 1. Klick)", Tochter, 1, Land, 0),
            P("Muster Frank (USA, 2. Klick)", Tochter, 2, Land, 1)
        ]);
        return new SoSafeBericht(montag, bis, Schluessel, "Musterfälle (erfunden, nur Test)", [schweiz, usa], []);
    }
}
