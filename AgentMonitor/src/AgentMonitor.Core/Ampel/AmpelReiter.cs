namespace AgentMonitor.Core.Ampel;

// Reiter im Fenster „Ampel“ (seit 1.4.2, 03.12.2026): einer je Gruppe der Datei und einer „Alle“.
// Fenster, Kopieren (HTML, Bild, Unicode-Tabelle) und Markdown bauen alle auf demselben Reiter auf.

/// <summary>Ein Reiter: Name, Summen und die anzuzeigenden Abschnitte (bei „Alle“ einer je Gruppe mit Ueberschrift).</summary>
public sealed class AmpelReiter
{
    /// <summary>Anzeigename von „Alle“.</summary>
    public const string AlleName = "Alle";

    /// <summary>Schluessel fuer die Auswahl: Gruppenname, bei „Alle“ null (eine Gruppe namens „Alle“ kollidiert so nicht).</summary>
    public string? Schluessel { get; init; }

    public bool IstAlle => Schluessel is null;

    public string Name { get; init; } = "";

    public AmpelSummen Summen { get; init; }

    public IReadOnlyList<AmpelAbschnitt> Abschnitte { get; init; } = Array.Empty<AmpelAbschnitt>();

    public IEnumerable<AmpelPunkt> AllePunkte => Abschnitte.SelectMany(a => a.Punkte);
}

/// <summary>Punkte einer Gruppe in Anzeigereihenfolge; Ueberschrift nur im Reiter „Alle“.</summary>
public sealed class AmpelAbschnitt
{
    /// <summary>Gruppenname als Ueberschrift, null im Reiter der Gruppe selbst.</summary>
    public string? Ueberschrift { get; init; }

    public AmpelSummen Summen { get; init; }

    public IReadOnlyList<AmpelPunkt> Punkte { get; init; } = Array.Empty<AmpelPunkt>();
}

public static class AmpelReiterBau
{
    /// <summary>Anzeigename einer Gruppe (leerer Name: „(ohne Gruppe)“).</summary>
    public static string GruppenName(string? name) => string.IsNullOrWhiteSpace(name) ? "(ohne Gruppe)" : name.Trim();

    /// <summary>
    /// Reiter in dieser Reihenfolge: „Alle“, dann je Gruppe mit Punkten einer in Dateireihenfolge. Gruppen mit gleichem
    /// Namen werden zusammengelegt. Ohne Datei oder ohne Punkte gibt es nur „Alle“.
    /// </summary>
    public static IReadOnlyList<AmpelReiter> Aufbauen(AmpelDatei? datei)
    {
        var gruppen = new List<(string Name, AmpelGruppe Gruppe)>();
        foreach (var g in datei?.Gruppen ?? new List<AmpelGruppe>())
        {
            if (g.Punkte.Count == 0) continue;
            var name = GruppenName(g.Name);
            var i = gruppen.FindIndex(x => x.Name == name);
            if (i < 0) gruppen.Add((name, new AmpelGruppe { Name = name, Punkte = new List<AmpelPunkt>(g.Punkte) }));
            else gruppen[i].Gruppe.Punkte.AddRange(g.Punkte);
        }

        var abschnitte = gruppen.Select(x => new AmpelAbschnitt
        {
            Ueberschrift = x.Name,
            Summen = SummenVon(x.Gruppe.Punkte),
            Punkte = AmpelAnsicht.Sortiert(x.Gruppe),
        }).ToList();

        var reiter = new List<AmpelReiter>
        {
            new()
            {
                Schluessel = null,
                Name = AmpelReiter.AlleName,
                Summen = SummenVon(abschnitte.SelectMany(a => a.Punkte)),
                Abschnitte = abschnitte,
            },
        };
        foreach (var a in abschnitte)
        {
            reiter.Add(new AmpelReiter
            {
                Schluessel = a.Ueberschrift,
                Name = a.Ueberschrift!,
                Summen = a.Summen,
                Abschnitte = new[] { new AmpelAbschnitt { Ueberschrift = null, Summen = a.Summen, Punkte = a.Punkte } },
            });
        }
        return reiter;
    }

    /// <summary>
    /// Reiter, der nach dem Neuladen gewaehlt ist: der bisherige, solange es seine Gruppe noch gibt, sonst „Alle“.
    /// </summary>
    public static AmpelReiter Waehlen(IReadOnlyList<AmpelReiter> reiter, string? bisher) =>
        (bisher is null ? null : reiter.FirstOrDefault(r => r.Schluessel == bisher)) ?? reiter[0];

    public static AmpelSummen SummenVon(IEnumerable<AmpelPunkt> punkte) =>
        AmpelSummen.Aus(new AmpelDatei { Gruppen = { new AmpelGruppe { Punkte = punkte.ToList() } } });
}
